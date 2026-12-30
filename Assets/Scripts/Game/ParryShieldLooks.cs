using System.Collections.Generic;
using Arena;
using UnityEngine;

namespace Arena
{
    /// The class parry shields' looks (ParryShields.cs), solid in the 3D view: Breach Shield (Soldier), Prism Wall (Elementalist), Spirit Maw
    /// (Summoner), Oathshield (Knight), Paper Seals (Ninja), Blood Veil (Hemomancer), Hex Ward (Engineer), Rune Circle (Arcanist). Each follows the parry's own arc and
    /// reach, and is drawn up, wearing away, sending shots back, lowered and broken.
    public partial class ArenaApp
    {
        static readonly Rgba CshSteel = new Rgba(0.42f, 0.47f, 0.5f), CshAmber = new Rgba(1f, 0.72f, 0.24f), CshFire = new Rgba(1f, 0.46f, 0.16f), CshFrost = new Rgba(0.5f, 0.88f, 1f),
            CshStorm = new Rgba(0.7f, 0.46f, 1f), CshSpirit = new Rgba(0.4f, 1f, 0.72f), CshGold = new Rgba(1f, 0.8f, 0.36f), CshRoyal = new Rgba(0.16f, 0.27f, 0.62f),
            CshBlood = new Rgba(0.82f, 0.06f, 0.12f), CshRune = new Rgba(0.72f, 0.5f, 1f), CshJaw = new Rgba(0.04f, 0.32f, 0.3f), CshClot = new Rgba(0.3f, 0f, 0.05f),
            CshSealRed = new Rgba(0.95f, 0.18f, 0.16f), CshPaper = new Rgba(0.98f, 0.94f, 0.82f), CshEmber = new Rgba(1f, 0.56f, 0.18f);

        // --- Soldier: Breach Shield -----------------------------------------------------------------------------------------------
        // Steel plates that jack up from the floor, with a glass slit to look through. The lamps along the top go out as it wears; a perfect parry rams the plates forward.

        void DrawBreachShield(in CshAt s)
        {
            int n = Mathf.Max(3, Mathf.RoundToInt(s.Half * 2f / 0.4f));
            float w = s.Half * 2f / n;
            Rgba dark = new Rgba(0.2f, 0.23f, 0.25f), lamp = CshWorn(s, CshAmber);
            if (s.Broke < 90f)
            {
                float g = s.Broke / 0.62f;
                for (int i = 0; i < n; i++)
                {
                    float a = s.Aim - s.Half + w * (i + 0.5f);
                    CshPiece(s, a, 13f, 5.8f, 10f, CshSteel, CshAmber, i * 5, g);
                    CshPiece(s, a, 32f, 5.4f, 3.6f, dark.Mix(CshSteel, 0.4f), CshSteel, i * 5 + 60, g);
                }
                CshRail(s, CshAmber);
                return;
            }
            float punch = CshPunch(s, 0.24f);
            for (int i = 0; i < n; i++)
            {
                float a = s.Aim - s.Half + w * (i + 0.5f), k = CshGrow(s, 0.03f * Mathf.Abs(i - (n - 1) * 0.5f)), hot = CshHeat(s, a, w * 0.7f);
                if (k <= 0.03f)
                    continue;
                float r = s.R + 9f * punch, hw = Mathf.Tan(w * 0.5f) * r - 0.5f;
                V2 o = V2.FromAngle(a), m = s.C + o * r, side = o.Orthogonal(), l = m - side * hw, q = m + side * hw;
                Rgba face = CshSteel.Mix(Rgba.White, 0.8f * hot), rim = CshSteel.Mix(Rgba.White, 0.35f + 0.6f * hot), paint = CshAmber.Mix(Rgba.White, hot).WithAlpha(0.9f);
                EfSlab(l, q, 2.8f, 1f, 21f * k, face, rim);
                EfSlab(l, q, 2.2f, 21f * k, 28.5f * k, CshAmber.Mix(CshHot, 0.55f).WithAlpha(0.26f + 0.5f * hot), CshAmber.WithAlpha(0.3f));
                EfSlab(l, q, 2.8f, 28.5f * k, 37f * k, face, rim);
                for (int j = 0; j < 6; j++)  // hazard stripes, on both faces
                {
                    V2 b = m + o * (j < 3 ? 1.55f : -1.55f) + side * ((-0.62f + 0.62f * (j % 3)) * hw);
                    EfStick(new Vector3(b.X - side.X * 1.8f, b.Y - side.Y * 1.8f, 4f * k), new Vector3(b.X + side.X * 1.8f, b.Y + side.Y * 1.8f, 11f * k), 2.6f, 2.6f, paint, paint);
                }
                for (int j = 0; j < 3; j++)  // the lamps: what's left of it
                {
                    bool on = CshWhole(i * 3 + j, n * 3, s.Hp);
                    V2 b = m + side * ((j - 1) * hw * 0.62f), half = side * (hw * 0.24f);
                    Rgba c = on ? lamp.Mix(Rgba.White, 0.25f + 0.6f * hot) : dark;
                    EfStick(new Vector3(b.X - half.X, b.Y - half.Y, 38.6f * k), new Vector3(b.X + half.X, b.Y + half.Y, 38.6f * k), on ? 3.4f : 2.2f, on ? 3.4f : 2.2f, c, c);
                }
            }
            CshRing(s, 58f, 26f, CshAmber);
            CshRing(s, 40f, 16f, Rgba.White, 0.24f);
        }

        // --- Elementalist: Prism Wall ---------------------------------------------------------------------------------------------
        // Crystals shot up out of the floor: fire at one end, frost in the middle, storm at the other. Spent ones are stumps; a perfect parry sends each part's element out.

        static Rgba CshElement(float u) => u < 0.5f ? CshFire.Mix(CshFrost, GlSmooth(Mathf.Clamp01((u - 0.2f) / 0.22f))) : CshFrost.Mix(CshStorm, GlSmooth(Mathf.Clamp01((u - 0.58f) / 0.22f)));

        void DrawPrismWall(in CshAt s)
        {
            int n = Mathf.Max(5, Mathf.RoundToInt(s.Half * 2f / 0.2f)) | 1;
            float w = s.Half * 2f / n;
            if (s.Broke < 90f)
            {
                float g = s.Broke / 0.6f, t = s.Broke;
                for (int i = 0; i < n * 3 && g < 1f; i++)
                {
                    float u = (i / 3 + 0.5f) / n, a = s.Aim - s.Half + 2f * s.Half * u + 0.2f * (CshHash(i) - 0.5f);
                    EfShard(CshOn(s.C, a, s.R + 50f * CshHash(i + 9) * CshOut(g), 8f + 9f * (i % 3) + 60f * CshHash(i + 4) * t - 190f * t * t), 7f * (1f - g), i + t * 9f, CshElement(u).Mix(Rgba.White, 0.2f), 0.34f);
                }
                CshRail(s, CshFrost);
                return;
            }
            float burst = CshPunch(s, 0.36f);
            var night = new Rgba(0.05f, 0.06f, 0.16f);
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n, a = s.Aim - s.Half + 2f * s.Half * u, k = CshGrow(s, 0.014f * Mathf.Abs(i - (n - 1) * 0.5f), 0.14f), hot = CshHeat(s, a, w * 1.1f);
                if (k <= 0.03f)
                    continue;
                bool on = CshWhole(i, n, s.Hp), big = i % 2 == 0;
                float tall = (on ? big ? 40f : 30f : 8f + 3f * CshHash(i)) * k * (0.92f + 0.12f * CshHash(i + 3)), r = s.R + (big ? 1f : -3f), wide = Mathf.Min(6.4f, w * s.R * 0.62f);
                Rgba c = CshElement(u), top = c.Mix(Rgba.White, 0.22f + 0.7f * hot), low = c.Mix(night, 0.22f).Mix(Rgba.White, 0.6f * hot);
                if (!on)
                {
                    low = low.Mix(CshDeep, 0.4f);
                    top = c.Mix(new Rgba(0.1f, 0.12f, 0.2f), 0.55f).Mix(Rgba.White, hot);
                }
                EfCrystal(CshOn(s.C, a, r - 2f, 0.6f), CshOn(s.C, a + 0.05f * (CshHash(i + 6) - 0.5f), r + 4f + 24f * burst, tall * (1f - 0.12f * burst)), on ? wide : wide * 0.8f,
                    CshBright(low, 1.35f).WithAlpha(0.94f), CshBright(top, 1.35f).WithAlpha(0.94f), 0.62f, 0.8f, 0.8f, 6);
                if (!on)
                    continue;
                EfStick(CshOn(s.C, a, r + wide * 0.75f, tall * 0.14f), CshOn(s.C, a, r + 3f + wide * 0.8f + 15f * burst, tall * 0.6f), 0.4f, 1.2f, top.WithAlpha(0.1f), Rgba.White.WithAlpha(0.45f));  // a light in it
                if (k > 0.9f)
                    EfShard(CshOn(s.C, a, r + 3f, tall + 6f + 1.6f * Mathf.Sin(s.Now * 3f + i * 1.7f)), 2.3f, s.Now * 1.6f + i, c.Mix(Rgba.White, 0.5f), 0.4f);
            }
            if (s.Perfect < 0.42f)
                CshElements(s, s.Perfect / 0.42f);
        }

        /// Fire, frost and storm going out after the shots, `g` 0 to 1.
        void CshElements(in CshAt s, float g)
        {
            float f = 1f - g, r = s.R + 10f + 54f * CshOut(g);
            for (int i = 0; i < 9; i++)
            {
                float u = (i + 0.5f) / 9f, a = s.Aim - s.Half + 2f * s.Half * u;
                Vector3 m = CshOn(s.C, a, r * (0.94f + 0.12f * CshHash(i)), 14f + 14f * CshHash(i + 2));
                if (u < 0.36f)
                    EfFlame(CshXY(m), 4f, 9f * f + 2f, 26f * f + 4f, new Rgba(1f, 0.86f, 0.4f, f), CshFire.WithAlpha(f), s.Now, i);
                else if (u < 0.66f)
                {
                    EfShard(m, 11f * f + 1f, a + i, CshFrost.Mix(Rgba.White, 0.35f).WithAlpha(f), 0.22f);
                    EfShard(CshOn(s.C, a + 0.07f, r * 0.86f, 22f), 7f * f, a * 2f + i, CshFrost.WithAlpha(f), 0.25f);
                }
                else
                    EfBolt(CshOn(s.C, a, s.R + 6f, 24f), m, 1.5f * f + 0.3f, 4f, CshStorm.WithAlpha(f), Rgba.White.WithAlpha(f), i * 7 + (int)(s.Now * 30f));
            }
            for (int i = 0; i < 3; i++)
                EfWave(s.C, r, 15f * f, CshElement(i * 0.5f).WithAlpha(0.6f * f), 12, s.Aim - s.Half + 2f * s.Half * i / 3f, 2f * s.Half / 3f);
        }

        // --- Summoner: Spirit Maw -------------------------------------------------------------------------------------------------
        // A ghost beast's jaws snapped shut in front of you, its eyes above them. It loses teeth as it wears; a perfect parry makes it bite and roar.

        void DrawSpiritMaw(in CshAt s)
        {
            int n = Mathf.Max(5, Mathf.RoundToInt(s.Half * 2f / 0.24f)) | 1, teeth = n * 2 - 1;
            Rgba bone = new Rgba(0.88f, 1f, 0.93f), ghost = CshWorn(s, CshSpirit);
            if (s.Broke < 90f)
            {
                float g = s.Broke / 0.62f, t = s.Broke;
                for (int i = 0; i < teeth && g < 1f; i++)
                {
                    float a = s.Aim - s.Half + s.Half * (i + 1f) / n, z = (i % 2 == 0 ? 11f : 32f) + 40f * CshHash(i) * t - 200f * t * t, turn = t * 9f * (CshHash(i + 2) - 0.5f);
                    Vector3 m = CshOn(s.C, a, s.R + 34f * CshHash(i + 5) * CshOut(g), z), d = CshSide(a) * Mathf.Sin(turn) + CshUp * ((i % 2 == 0 ? 1f : -1f) * Mathf.Cos(turn));
                    EfCrystal(m - d * 7f, m + d * 9f, 3f * (1f - g), bone.WithAlpha(1f - g), bone.WithAlpha(1f - g), 0.2f, 0.9f, 0.4f);
                }
                if (g < 1f)
                    CshEyes(s, 43f + 14f * g, 1f - g, CshWarn);
                CshRail(s, CshSpirit);
                return;
            }
            float shut = s.Down < 90f ? CshLeave(s) : CshBackIn((s.Up - 0.05f) / 0.12f), seen = s.Down < 90f ? shut : Mathf.Clamp01(s.Up / 0.06f);
            if (seen <= 0.02f)
                return;
            float gape = 15f * (1f - Mathf.Min(1.1f, shut)) + (s.Perfect < 0.12f ? 9f * Mathf.Sin(s.Perfect / 0.12f * MathX.Pi) : 0f), r = s.R + 13f * CshPunch(s, 0.3f), top = 34f + gape, foot = 3f - 0.12f * gape;
            EfShield(s.C, r - 3f, s.Aim - s.Half, s.Half * 2f, 3f, top, ghost.Mix(CshJaw, 0.3f).WithAlpha((0.13f + 0.35f * s.White) * seen), ghost.WithAlpha(0f), 0.4f, 16);
            Vector3 lastUp = Vector3.zero, lastLow = lastUp, gum = CshUp * 2.6f;
            const int K = 22;
            for (int i = 0; i <= K; i++)  // the jaws
            {
                float u = i / (float)K, a = s.Aim - s.Half + 2f * s.Half * u, arch = CshArch(u);
                Vector3 up = CshOn(s.C, a, r + 5f * arch, top + 3f * arch), low = CshOn(s.C, a, r + 3f * arch, foot);
                if (i > 0)
                {
                    Rgba c = ghost.Mix(CshJaw, 0.35f).Mix(Rgba.White, 0.8f * CshHeat(s, a, 0.2f)).WithAlpha(0.92f * seen), lit = ghost.Mix(Rgba.White, 0.5f).WithAlpha(seen);
                    EfStick(lastUp, up, 7f, 7f, c, c);
                    EfStick(lastUp + gum, up + gum, 1.8f, 1.8f, lit, lit);
                    EfStick(lastLow, low, 5f, 5f, c, c);
                }
                lastUp = up; lastLow = low;
            }
            for (int i = 0; i < teeth; i++)  // the lower teeth stand between the upper
            {
                if (!CshWhole(i, teeth, s.Hp))
                    continue;
                bool upper = i % 2 != 0;
                float u = (i + 1f) / (n * 2f), a = s.Aim - s.Half + 2f * s.Half * u, arch = CshArch(u), hot = CshHeat(s, a, 0.16f);
                bool fang = Mathf.Abs(Mathf.Abs(2f * u - 1f) - 0.4f) < 0.9f / n;
                float len = fang ? 23f : 17f;
                EfCrystal(CshOn(s.C, a, r + 4f * arch, upper ? top + 1f : foot), CshOn(s.C, a, r + 4f * arch - 2f, upper ? top - len : foot + len), fang ? 4.3f : 3.5f,
                    bone.Mix(ghost, 0.55f).Mix(Rgba.White, hot).WithAlpha(0.96f * seen), bone.Mix(Rgba.White, hot).WithAlpha(0.96f * seen), 0.22f, 0.85f, 0.5f, 5);
            }
            CshEyes(s, top + 12f, seen, ghost.Mix(Rgba.White, 0.3f + 0.7f * s.White));
            for (int i = 0; i < 3; i++)  // the roar
            {
                float g = (s.Perfect - 0.05f - 0.06f * i) / 0.32f;
                if (g > 0f && g < 1f)
                    EfWave(s.C, s.R + 8f + 62f * CshOut(g), 24f * (1f - g), CshSpirit.WithAlpha(0.6f * (1f - g)), 30, s.Aim - s.Half * 0.9f, s.Half * 1.8f, 0.35f, 6f);
            }
        }

        static float CshArch(float u) => 1f - (2f * u - 1f) * (2f * u - 1f);

        /// Two slanted eyes, burning.
        void CshEyes(in CshAt s, float z, float al, Rgba col)
        {
            Rgba lit = col.WithAlpha(al), hot = Rgba.White.WithAlpha(al), dim = CshJaw.WithAlpha(0.9f * al), edge = lit.Mix(CshSpirit, 0.3f).WithAlpha(al);
            for (int e = 0; e < 2; e++)
            {
                float f = e == 0 ? -1f : 1f, a = s.Aim + f * 0.3f;
                Vector3 d = CshSide(a) * f, o = CshAhead(a), m = CshOn(s.C, a, s.R + 4f, z);
                EfSolidAt(CshXY(m));
                for (int face = 0; face < 2; face++)  // seen from both sides
                {
                    float by = face == 0 ? -0.8f : 0.8f;
                    CshAlmond(m + o * by, d, 1.45f, dim, dim);
                    CshAlmond(m + o * (by * 1.6f), d, 1f, lit, edge);
                    CshAlmond(m + o * (by * 2.2f), d, 0.5f, hot, hot);
                }
                EfSolidDone();
                for (int i = 0; i < 3; i++)
                {
                    float t = MathX.Fmod(s.Now * 1.1f + i / 3f, 1f);
                    EfStick(m + d * (7f + 9f * t) + CshUp * (4f + 10f * t), m + d * (4f + 7f * t) + CshUp * (2f + 7f * t), 3.4f * (1f - t), 0.5f, col.WithAlpha(0.6f * al * (1f - t)), col.WithAlpha(0f));
                }
            }
        }

        void CshAlmond(Vector3 m, Vector3 d, float k, Rgba inner, Rgba outer)
        {
            Vector3 low = m + d * (1.5f * k) - CshUp * (2.6f * k), high = m - d * (0.5f * k) + CshUp * (2.4f * k);
            CshTri(m - d * (8f * k) - CshUp * (2.6f * k), low, high, inner, inner, inner);
            CshTri(low, m + d * (8.5f * k) + CshUp * (4.6f * k), high, inner, outer, inner);
        }

        // --- Knight: Oathshield ---------------------------------------------------------------------------------------------------
        // One great curved heater shield, quartered blue and silver, with a gold cross and rim. The gold leaves the rim as it wears; a perfect parry throws the cross out as light.

        const float CshBar = 22f;  // where the cross's arm is

        /// The shield's top and bottom edge, `u` -1 to 1 across it.
        static float CshHeaterTop(float u) => 34f + 4f * Mathf.Max(0f, 1f - Mathf.Abs(u) * 3f) + 3f * u * u;
        static float CshHeaterLow(float u) => 1.5f + 22f * Mathf.Pow(Mathf.Abs(u), 2.6f);

        /// A place on it: `sweep` rad to each side of the aim, `r` out, `drop` up in the air, `o` out of its face.
        static Vector3 CshHeater(in CshAt s, float sweep, float r, float drop, float u, float z, float o) => CshOn(s.C, s.Aim + sweep * u, r + o - 5f * u * u, z + drop);

        void DrawOathshield(in CshAt s)
        {
            Rgba silver = new Rgba(0.78f, 0.83f, 0.9f), iron = new Rgba(0.24f, 0.24f, 0.29f), gold = CshWorn(s, CshGold);
            if (s.Broke < 90f)
            {
                for (int i = 0; i < 12; i++)
                {
                    float u = -0.9f + 1.8f * (i % 6 + 0.5f) / 6f;
                    CshPiece(s, s.Aim + s.Half * u, i < 6 ? 34f : 16f, 8f, 7f, u < 0f == i < 6 ? CshRoyal.Mix(Rgba.White, 0.1f) : silver, CshGold, i * 7, s.Broke / 0.66f);
                }
                CshRail(s, CshGold);
                return;
            }
            float k = CshGrow(s, 0f, 0.15f), k1 = Mathf.Min(1f, k);
            if (k <= 0.03f)
                return;
            float r = s.R + 10f * CshPunch(s, 0.28f) - 3f, drop = 26f * (1f - k1), sweep = s.Half * Mathf.Lerp(0.55f, 1f, k1), al = Mathf.Clamp01(k * 1.6f);
            const int K = 24;
            for (int i = 0; i < K; i++)
            {
                float u0 = -1f + 2f * i / K, u1 = -1f + 2f * (i + 1) / K, um = (u0 + u1) * 0.5f, a = s.Aim + s.Half * um, hot = CshHeat(s, a, 0.2f), lit = 0.82f + 0.18f * Mathf.Cos(a - 2.2f);
                float l0 = CshHeaterLow(u0), l1 = CshHeaterLow(u1), t0 = CshHeaterTop(u0), t1 = CshHeaterTop(u1), b0 = Mathf.Max(CshBar, l0), b1 = Mathf.Max(CshBar, l1);
                Rgba upper = um < 0f ? CshRoyal : silver, lower = um < 0f ? silver : CshRoyal;
                EfSolidAt(CshXY(CshHeater(s, sweep, r, drop, um, 20f, 0f)));
                CshQuad(CshHeater(s, sweep, r, drop, u0, b0, 0f), CshHeater(s, sweep, r, drop, u1, b1, 0f), CshHeater(s, sweep, r, drop, u1, t1, 0f), CshHeater(s, sweep, r, drop, u0, t0, 0f),
                    CshEnamel(upper, lit * 0.88f, hot, al), CshEnamel(upper, lit * 1.08f, hot, al));
                if (l0 < CshBar || l1 < CshBar)
                    CshQuad(CshHeater(s, sweep, r, drop, u0, l0, 0f), CshHeater(s, sweep, r, drop, u1, l1, 0f), CshHeater(s, sweep, r, drop, u1, b1, 0f), CshHeater(s, sweep, r, drop, u0, b0, 0f),
                        CshEnamel(lower, lit * 0.72f, hot, al), CshEnamel(lower, lit * 0.95f, hot, al));
                bool post = Mathf.Abs(um) < 1.9f / K;
                if (post || l0 < CshBar - 4f && l1 < CshBar - 4f)  // the cross, on both faces
                {
                    Rgba g0 = CshEnamel(CshGold, lit * 0.78f, hot, al), g1 = CshEnamel(CshGold.Mix(Rgba.White, 0.35f), lit * 1.1f, hot, al);
                    float z0 = post ? l0 : CshBar - 4f, z1 = post ? l1 : CshBar - 4f, y0 = post ? t0 : CshBar + 3f, y1 = post ? t1 : CshBar + 3f;
                    for (int face = 0; face < 2; face++)
                    {
                        float o = face == 0 ? -0.7f : 0.7f;
                        CshQuad(CshHeater(s, sweep, r, drop, u0, z0, o), CshHeater(s, sweep, r, drop, u1, z1, o), CshHeater(s, sweep, r, drop, u1, y1, o), CshHeater(s, sweep, r, drop, u0, y0, o), g0, g1);
                    }
                }
                EfSolidDone();
            }
            EfBall(CshXY(CshHeater(s, sweep, r, drop, 0f, CshBar, 1f)), CshBar + drop, 6f, CshGold.Mix(Rgba.White, 0.3f).WithAlpha(al), 12);
            for (int i = 0; i < K; i++)  // the rim: what's left of it
            {
                float u0 = -1f + 2f * i / K, u1 = -1f + 2f * (i + 1) / K;
                bool on = CshWhole(i, K, s.Hp);
                Rgba c = (on ? gold : iron).Mix(Rgba.White, 0.7f * s.White).WithAlpha(al);
                float w = on ? 4.2f : 3f;
                CshRod(CshHeater(s, sweep, r, drop, u0, CshHeaterTop(u0), 0f), CshHeater(s, sweep, r, drop, u1, CshHeaterTop(u1), 0f), w, c);
                CshRod(CshHeater(s, sweep, r, drop, u0, CshHeaterLow(u0), 0f), CshHeater(s, sweep, r, drop, u1, CshHeaterLow(u1), 0f), w * 0.9f, c);
                if (i == 0 || i == K - 1)
                {
                    float u = i == 0 ? -1f : 1f;
                    CshRod(CshHeater(s, sweep, r, drop, u, CshHeaterLow(u), 0f), CshHeater(s, sweep, r, drop, u, CshHeaterTop(u), 0f), w, c);
                }
            }
            if (s.Perfect < 0.45f)  // the cross goes out as light
            {
                float g = s.Perfect / 0.45f, f = 1f - g, z = 0.8f + 0.7f * CshOut(g);
                Vector3 m = CshOn(s.C, s.Aim, s.R + 8f + 66f * CshOut(g), 27f), x = CshSide(s.Aim);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 d = (i == 0 ? x * 20f : i == 1 ? x * -20f : i == 2 ? CshUp * 15f : CshUp * -22f) * z;
                    EfStick(m, m + d, 9f * f + 0.5f, 5f * f, CshGold.WithAlpha(0.9f * f), CshGold.WithAlpha(0.3f * f));
                    EfStick(m, m + d * 0.92f, 3.6f * f + 0.3f, 1.4f * f, Rgba.White.WithAlpha(f), Rgba.White.WithAlpha(0.6f * f));
                }
                CshRing(s, 50f, 24f, CshGold);
            }
        }

        static Rgba CshEnamel(Rgba c, float lit, float hot, float al) => CshBright(c, lit).Mix(Rgba.White, 0.75f * hot).WithAlpha(0.95f * al);

        /// A metal bar with a light along its top.
        void CshRod(Vector3 a, Vector3 b, float w, Rgba c)
        {
            Vector3 up = CshUp * (w * 0.2f);
            Rgba lit = c.Mix(Rgba.White, 0.6f);
            EfStick(a, b, w, w, c, c);
            EfStick(a + up, b + up, w * 0.3f, w * 0.3f, lit, lit);
        }

        // --- Ninja: Paper Seals ---------------------------------------------------------------------------------------------------
        // Talismans hung on a red thread with a thin ward between them. They burn to ash from the ends in as it wears; a perfect parry flares them all and sends a seal out.

        void DrawPaperSeals(in CshAt s)
        {
            int n = Mathf.Max(5, Mathf.RoundToInt(s.Half * 2f / 0.27f)) | 1;
            Vector3 up = new Vector3(0f, 0f, 1f);
            if (s.Broke < 90f)
            {
                CshSealsTorn(s, n * 2, s.Broke / 0.7f);
                CshRail(s, CshSealRed);
                return;
            }
            float k = s.Down < 90f ? 1f - CshOut(s.Down / 0.14f) : CshOut(s.Up / 0.16f), punch = CshPunch(s, 0.3f), half = s.Half * k;
            if (k <= 0.03f)
                return;
            Rgba ward = CshWorn(s, CshSealRed), thread = ward.Mix(Rgba.White, 0.2f + 0.7f * s.White), low = thread.WithAlpha(0.8f);
            EfShield(s.C, s.R - 1f, s.Aim - half, half * 2f, 3f, 40f, ward.WithAlpha((0.14f + 0.35f * s.White) * k), ward.WithAlpha(0.04f), 0.4f, 20);
            // the thread they hang on, sagging between them, and the one along their feet
            Vector3 top0 = Vector3.zero, low0 = Vector3.zero;
            for (int i = 0; i <= 24; i++)
            {
                float u = -1f + i / 12f, a = s.Aim + half * u;
                Vector3 top1 = CshOn(s.C, a, s.R, 38.5f + CshSway(s, u) - 2.4f * Mathf.Abs(Mathf.Sin(u * n * MathX.Pi / 2f))), low1 = CshOn(s.C, a, s.R, 6f + CshSway(s, u + 0.4f));
                if (i > 0)
                {
                    EfStick(top0, top1, 2f, 2f, thread, thread);
                    EfStick(low0, low1, 1.6f, 1.6f, low, low);
                }
                top0 = top1;
                low0 = low1;
            }
            float spin = s.Down > 90f ? (1f - CshOut(s.Up / 0.24f)) * 5f : 0f;  // they whirl into place
            for (int i = 0; i < n; i++)
            {
                float u = -1f + 2f * (i + 0.5f) / n, a = s.Aim + half * u;
                bool whole = CshWhole(i, n, s.Hp);
                Vector3 x = CshSide(a) * Mathf.Cos(spin) + CshAhead(a) * Mathf.Sin(spin), m = CshOn(s.C, a, s.R + 1.5f + 10f * punch, 23f + CshSway(s, u) + (i % 2 == 0 ? 1.5f : -1.5f));
                CshTalisman(s, m, x, up, Vector3.Cross(up, x), 4.3f, 13f, i, Mathf.Max(CshHeat(s, a, 0.18f), s.White), Mathf.Clamp01(k * 1.5f), whole ? 0f : 1f);
                if (!whole)
                {
                    float t = MathX.Fmod(s.Now * 0.9f + CshHash(i), 1f);  // an ember off its burnt edge
                    EfBall(CshXY(m), m.z + 10f + 14f * t, 1.6f * (1f - t), CshEmber.WithAlpha(1f - t), 6);
                }
            }
            if (s.Perfect < 0.44f)
                CshSealOut(s, n, s.Perfect / 0.44f);
        }

        /// The thread and the talismans on it, stirring.
        static float CshSway(in CshAt s, float u) => 1.6f * Mathf.Sin(s.Now * 2.4f + u * 6f);

        /// One talisman, `w` and `h` its half sizes, bent as it hangs, written on both faces: whole (`burnt` 0) to a charred stub with a glowing edge (1).
        void CshTalisman(in CshAt s, Vector3 m, Vector3 x, Vector3 y, Vector3 n, float w, float h, int seed, float hot, float al, float burnt)
        {
            Rgba paper = CshPaper.Mix(new Rgba(0.16f, 0.1f, 0.08f), burnt).Mix(Rgba.White, 0.6f * hot).WithAlpha(al), foot = CshPaper.Mix(CshEmber, 0.18f).Mix(new Rgba(0.1f, 0.06f, 0.05f), burnt).Mix(Rgba.White, 0.6f * hot).WithAlpha(al);
            Rgba red = CshSealRed.Mix(CshEmber, 0.5f * hot).Mix(new Rgba(0.05f, 0.04f, 0.1f), 0.7f * burnt).WithAlpha(al);
            h *= 1f - 0.45f * burnt;
            Vector3 bend = n * (1.6f + 0.6f * Mathf.Sin(s.Now * 4f + seed)), a = m - x * w - y * h + bend, b = m + x * w - y * h + bend, c = m + x * w, d = m - x * w;
            EfSolidAt(CshXY(m));
            CshQuad(a, b, c, d, foot, paper);
            CshQuad(d, c, c + y * h, d + y * h, paper, paper);
            EfSolidDone();
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 q = m + n * (0.5f * side), hi = q + y * (h * 0.82f), lo = q - y * (h * 0.8f) + bend * 0.8f;
                EfStick(hi - x * (w * 0.6f), hi + x * (w * 0.6f), 1.2f, 1.2f, red, red);
                CshGlyph(q + y * (h * 0.38f), x, y, seed * 3 + 1, 0f, h * 0.55f, 1.5f, red);
                CshGlyph(q - y * (h * 0.28f) + bend * 0.3f, x, y, seed * 5 + 2, 0f, h * 0.55f, 1.5f, red);
                EfStick(lo - x * (w * 0.5f), lo + x * (w * 0.5f), 1f, 1f, red, red);
            }
            if (burnt > 0f)
                EfStick(a, b, 1.6f, 1.6f, CshEmber.WithAlpha(0.8f * al), CshEmber.WithAlpha(0.8f * al));
        }

        /// Broken: the thread is gone and the talismans flutter down burning, `g` from 0 to 1.
        void CshSealsTorn(in CshAt s, int n, float g)
        {
            if (g >= 1f)
                return;
            float t = s.Broke, f = 1f - g;
            for (int i = 0; i < n; i++)
            {
                float a = s.Aim - s.Half + 2f * s.Half * (i + 0.5f) / n, turn = t * 7f * (CshHash(i + 2) - 0.5f) + i;
                Vector3 o = CshAhead(a), up = new Vector3(0f, 0f, 1f), x = CshSide(a) * Mathf.Cos(turn) + o * Mathf.Sin(turn);
                Vector3 m = CshOn(s.C, a, s.R + 40f * CshHash(i + 5) * CshOut(g), 24f + 34f * CshHash(i) * t - 90f * t * t);
                CshTalisman(s, m, x, (up + o * Mathf.Sin(turn * 1.7f)).normalized, Vector3.Cross(x, up), 3.6f * f, 8f * f, i, 0f, 1f - g * g, Mathf.Clamp01(g * 2f));
                if (i % 2 == 0)
                    EfFlame(CshXY(m), m.z - 4f, 4f * f, 12f * f, new Rgba(1f, 0.86f, 0.4f, f), CshSealRed.WithAlpha(f), s.Now, i);
            }
        }

        /// A perfect parry: a great red seal flies out with a flame off every talisman, `g` from 0 to 1.
        void CshSealOut(in CshAt s, int n, float g)
        {
            float f = 1f - g, r = 18f + 8f * CshOut(g), w = 3f * f + 0.3f;
            Vector3 face = CshAhead(s.Aim, 0.12f).normalized, m = CshOn(s.C, s.Aim, s.R + 8f + 60f * CshOut(g), 27f);
            Rgba c = CshSealRed.Mix(Rgba.White, 0.4f * f).WithAlpha(f);
            CshAxes(face, out var x, out var y);
            CshHoop(m, face, r, 5f * f + 0.4f, c, 0f, 1f, 28);
            Vector3 p = m + (x + y) * (r * 0.65f);
            for (int i = 1; i <= 4; i++)  // a square inside the ring
            {
                float a = (i + 0.5f) * MathX.Pi / 2f;
                Vector3 q = m + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * (r * 0.92f);
                EfStick(p, q, w, w, c, c);
                p = q;
            }
            CshGlyph(m, x, y, 1, 0f, r * 1.1f, 4f * f + 0.3f, c);
            CshGlyph(m + x * 3f, y, x, 4, 0f, r, 3.4f * f + 0.3f, c);
            for (int i = 0; i < n; i++)
            {
                float a = s.Aim + s.Half * (-1f + 2f * (i + 0.5f) / n);
                EfFlame(s.C + V2.FromAngle(a) * (s.R + 12f + 26f * CshOut(g)), 6f, 7f * f + 1f, 24f * f + 2f, new Rgba(1f, 0.86f, 0.4f, f), CshSealRed.WithAlpha(f), s.Now, i);
            }
        }

        // --- Hemomancer: Blood Veil -----------------------------------------------------------------------------------------------
        // A sheet of blood pouring from a rope in the air, dripping. It runs dry from the bottom up; a perfect parry makes it stand out in spikes.

        /// A place on the veil: `u` -1 to 1 across it, `f` 0 (the rope) to 1 (its hem). `sweep`: rad to each side; `full`: how far it hangs.
        static Vector3 CshVeil(in CshAt s, float sweep, float full, float burst, float u, float f)
        {
            float t = s.Now, top = 37f + 1.6f * Mathf.Sin(u * 9f + t * 2.6f) + 2f * (1f - u * u);
            float hang = full * (0.9f + 0.1f * Mathf.Sin(u * 17f + t * 3.7f) + 0.07f * Mathf.Sin(u * 31f - t * 5f)) * (1f - 0.22f * u * u * (1f - 0.6f * s.Hp));
            return CshOn(s.C, s.Aim + sweep * u, s.R - 1f + 2.4f * Mathf.Sin(u * 11f + f * 2.4f - t * 3.4f) * f + 5f * burst * f, top - hang * f);
        }

        static Rgba CshVeilInk(in CshAt s, float u, float f, float hot)
        {
            float run = 0.5f + 0.5f * Mathf.Sin(u * 23f + 3f * Mathf.Sin(u * 7f) + f * 3f - s.Now * 7f);
            return CshBlood.Mix(CshClot, 0.62f * f).Mix(new Rgba(0.87f, 0.12f, 0.17f), 0.45f * run * run).Mix(new Rgba(1f, 0.55f, 0.5f), 0.85f * hot).WithAlpha(0.86f - 0.16f * f);
        }

        void DrawBloodVeil(in CshAt s)
        {
            var fresh = new Rgba(0.87f, 0.12f, 0.17f);
            if (s.Broke < 90f)
            {
                float g = s.Broke / 0.6f, t = s.Broke;
                for (int i = 0; i < 34 && g < 1f; i++)
                {
                    float z = 6f + 32f * CshHash(i + 40) + 30f * CshHash(i + 7) * t - 260f * t * t;
                    if (z <= 1f)
                        continue;
                    Vector3 m = CshOn(s.C, s.Aim - s.Half + 2f * s.Half * CshHash(i), s.R + 26f * (CshHash(i + 9) - 0.2f) * CshOut(g), z);
                    EfStick(m, m + CshUp * (5f + 6f * g), 4.4f * (1f - 0.4f * g), 0.8f, fresh, CshBlood.WithAlpha(0.5f));
                }
                EfZone(s.C);
                EfDown();
                float wet = Mathf.Clamp01((t - 0.1f) / 0.15f) * (1f - Mathf.Clamp01((t - 0.8f) / 1.2f));
                for (int i = 0; i < 9 && wet > 0f; i++)  // splashed on the floor, drying
                    Circle(s.C + V2.FromAngle(s.Aim - s.Half + 2f * s.Half * (i + 0.5f) / 9f) * (s.R + 7f * (CshHash(i) - 0.3f)), 4f + 5f * CshHash(i + 3), CshClot.Mix(CshBlood, 0.4f).WithAlpha(0.75f * wet), 14);
                EfEnd();
                CshRail(s, CshBlood.Mix(Rgba.White, 0.2f));
                return;
            }
            bool leaving = s.Down < 90f;
            float sweep = s.Half * (leaving ? 0.6f + 0.4f * CshLeave(s) : CshOut(s.Up / 0.11f)), pour = leaving ? CshLeave(s) : CshOut((s.Up - 0.05f) / 0.16f), burst = CshPunch(s, 0.34f), full = 33f * (0.2f + 0.8f * s.Hp) * pour;
            const int K = 30, M = 4;
            for (int i = 0; i < K; i++)
            {
                float u0 = -1f + 2f * i / K, u1 = -1f + 2f * (i + 1) / K, h0 = CshHeat(s, s.Aim + s.Half * u0, 0.17f), h1 = CshHeat(s, s.Aim + s.Half * u1, 0.17f);
                Vector3 a = CshVeil(s, sweep, full, burst, u0, 0f), b = CshVeil(s, sweep, full, burst, u1, 0f);
                Rgba ca = CshVeilInk(s, u0, 0f, h0), cb = CshVeilInk(s, u1, 0f, h1);
                Rgba rope = CshBlood.Mix(CshClot, 0.2f).Mix(Rgba.White, 0.7f * h1), shine = new Rgba(1f, 0.62f, 0.6f, 0.9f);
                float w = 5.4f + 1.4f * Mathf.Sin(u1 * 13f - s.Now * 5f);
                Vector3 rope0 = a, rope1 = b, lit = CshUp * 1.5f;
                EfSolidAt(CshXY(CshVeil(s, sweep, full, burst, (u0 + u1) * 0.5f, 0.5f)));
                for (int j = 1; j <= M; j++)
                {
                    float f = j / (float)M;
                    Vector3 d = CshVeil(s, sweep, full, burst, u1, f), e = CshVeil(s, sweep, full, burst, u0, f);
                    Rgba cd = CshVeilInk(s, u1, f, h1), ce = CshVeilInk(s, u0, f, h0);
                    CshTri(a, b, d, ca, cb, cd);
                    CshTri(a, d, e, ca, cd, ce);
                    a = e; b = d; ca = ce; cb = cd;
                }
                EfSolidDone();
                EfStick(rope0, rope1, w, w, rope, rope);
                EfStick(rope0 + lit, rope1 + lit, 1.4f, 1.4f, shine, shine);
                if (i % 2 == 0)  // a drip off its hem, and the drop that fell from it
                {
                    float len = 3f + 6f * CshHash(i), t = MathX.Fmod(s.Now * (0.9f + 0.5f * CshHash(i + 2)) + CshHash(i + 5), 1f), z = a.z - len - 34f * t * t;
                    EfStick(a, new Vector3(a.x, a.y, Mathf.Max(0.8f, a.z - len)), 2.8f, 0.7f, CshBlood, fresh);
                    if (z > 1.4f && pour > 0.9f)
                        EfStick(new Vector3(a.x, a.y, z), new Vector3(a.x, a.y, z + 3.4f), 2.3f, 0.5f, fresh, CshBlood);
                }
            }
            for (int i = 0; i < 11 && burst > 0f; i++)  // the spikes
            {
                float a = s.Aim + s.Half * (-0.92f + 1.84f * i / 10f), len = (26f + 20f * CshHash(i)) * burst, z = 15f + 14f * CshHash(i + 3);
                if (len > 1f)
                    EfCrystal(CshOn(s.C, a, s.R, z), CshOn(s.C, a, s.R + 4f + len, z + 3f), 4f, CshBlood.Mix(CshClot, 0.3f), fresh.Mix(Rgba.White, 0.25f), 0.25f, 1f, 0.9f, 5);
            }
            CshRing(s, 46f, 18f, fresh);
        }

        // --- Engineer: Hex Ward ---------------------------------------------------------------------------------------------------
        // Cells of light projected from a rail on the floor, clicking together from the middle out. A shot sends a ripple of light through them; the spent ones go out,
        // from the edges in. A perfect parry throws the whole wall out after the shot.

        struct CshCell
        {
            public float Off, Z, Far;  // Off: rad from the aim; Far: how far from the middle, for the order they come and go in
        }
        readonly Dictionary<int, List<CshCell>> cshWards = new Dictionary<int, List<CshCell>>();  // by the arc and reach they fill
        const float CshCellSize = 6.3f;

        List<CshCell> CshCells(float half, float r)
        {
            int key = Mathf.RoundToInt(half * 100f) * 1000 + Mathf.RoundToInt(r);
            if (cshWards.TryGetValue(key, out var cells))
                return cells;
            cshWards[key] = cells = new List<CshCell>();
            float step = 1.5f * CshCellSize / r;
            int cols = Mathf.Max(1, (int)((half + 0.06f) / step));
            for (int k = -cols; k <= cols; k++)
            {
                bool odd = (k & 1) != 0, end = Mathf.Abs(k) >= cols;
                int rows = end ? 2 : odd ? 3 : 4;
                float z0 = end ? odd ? 18.9f : 13.4f : odd ? 13.4f : 8f;
                for (int j = 0; j < rows; j++)
                {
                    float z = z0 + j * 10.9f;
                    cells.Add(new CshCell { Off = k * step, Z = z, Far = Mathf.Abs(k) + Mathf.Abs(z - 24f) / 11f + 0.3f * CshHash(k * 9 + j) });
                }
            }
            cells.Sort((x, y) => x.Far.CompareTo(y.Far));
            return cells;
        }

        void CshCellAt(Vector3 m, float ang, float size, float turn, float w, Rgba fill, Rgba rim)
        {
            Vector3 side = CshSide(ang), was = m + side * (Mathf.Cos(turn) * size) + CshUp * (Mathf.Sin(turn) * size), p = was;
            EfSolidAt(CshXY(m));
            for (int i = 1; i <= 6; i++)
            {
                float a = turn + i * MathX.Tau / 6f;
                Vector3 q = m + side * (Mathf.Cos(a) * size) + CshUp * (Mathf.Sin(a) * size);
                CshTri(m, p, q, fill.WithAlpha(fill.A * 0.35f), fill, fill);
                p = q;
            }
            EfSolidDone();
            p = was;
            for (int i = 1; i <= 6; i++)
            {
                float a = turn + i * MathX.Tau / 6f;
                Vector3 q = m + side * (Mathf.Cos(a) * size) + CshUp * (Mathf.Sin(a) * size);
                EfStick(p, q, w, w, rim, rim);
                p = q;
            }
        }

        void DrawHexWard(in CshAt s)
        {
            float r = s.R - 3f;
            var cells = CshCells(s.Half, r);
            if (s.Broke < 90f)
            {
                float g = s.Broke / 0.6f, t = s.Broke, red = Mathf.Clamp01(t / 0.12f);
                for (int n = 0; n < cells.Count && g < 1f; n++)
                {
                    var q = cells[n];
                    float a = s.Aim + q.Off * (1f + 0.5f * g), z = q.Z + (50f * CshHash(n + 7) - 10f) * t - 190f * t * t;
                    CshCellAt(CshOn(s.C, a, r + (26f + 60f * CshHash(n)) * CshOut(g), z), a + 15f * t * (CshHash(n + 3) - 0.5f), CshCellSize * 0.9f * (1f - 0.75f * g), t * 7f * (CshHash(n + 2) - 0.5f), 1.4f,
                        CshHot.Mix(CshWarn, red).WithAlpha(0.5f * (1f - g)), Rgba.White.Mix(CshWarn, red).WithAlpha(1f - g));
                }
                CshRail(s, CshIce);
                return;
            }
            float blink = Mathf.Sin(s.Now * 26f);
            Rgba tone = s.Hp > 0.35f ? CshIce : CshIce.Mix(CshWarn, 0.45f + 0.45f * blink * blink);
            int lit = Mathf.CeilToInt(s.Hp * cells.Count), was = Mathf.CeilToInt(s.HpWas * cells.Count);
            float block = 9f;
            foreach (var h in s.Hits)
                if (!h.Perfect)
                    block = Mathf.Min(block, s.Now - h.At);
            for (int n = 0; n < cells.Count; n++)
            {
                var q = cells[n];
                float a = s.Aim + q.Off, late = 0.022f * q.Far, grow = s.Down < 90f ? 1f - Mathf.Clamp01((s.Down - 0.012f * (6f - q.Far)) / 0.09f) : CshBackIn((s.Up - late) / 0.12f);
                if (grow <= 0.02f)
                    continue;
                Vector3 m = CshOn(s.C, a, r + 5f * s.White, q.Z);
                float hot = Mathf.Max(CshRipple(s, m, r), s.White);
                if (s.Up < 0.3f)
                    hot = Mathf.Max(hot, 0.7f * Mathf.Clamp01(1f - (s.Up - late - 0.05f) / 0.12f));
                if (n < lit)
                {
                    float shine = 0.07f * Mathf.Sin(s.Now * 2.4f - q.Off * 3f + q.Z * 0.09f);
                    CshCellAt(m, a, CshCellSize * 0.93f * grow, 0f, 1.5f + 1.1f * hot, tone.Mix(Rgba.White, hot).WithAlpha(0.42f + shine + 0.5f * hot), tone.Mix(Rgba.White, 0.35f + 0.65f * hot));
                    continue;
                }
                CshCellAt(m, a, CshCellSize * 0.86f * grow, 0f, 0.8f, CshDeep.WithAlpha(0.05f + 0.5f * s.White), CshDeep.Mix(CshIce, 0.3f).WithAlpha(0.32f + 0.6f * s.White));
                if (n < was && block < 0.22f)  // just spent: splinters
                {
                    float g = block / 0.22f;
                    for (int j = 0; j < 3; j++)
                    {
                        float b = j * 2.1f + n;
                        EfShard(CshOn(s.C, a + 0.12f * Mathf.Cos(b) * g, r + 14f * g, q.Z + 9f * Mathf.Sin(b) * g - 20f * g * g), 3.4f * (1f - g), b + 9f * g, CshHot);
                    }
                }
            }
            if (s.Perfect < 0.36f)
                foreach (var q in cells)
                {
                    float g = CshOut(s.Perfect / 0.36f), a = s.Aim + q.Off * (1f + 0.12f * g);
                    CshCellAt(CshOn(s.C, a, r + 5f + 44f * g, q.Z + (q.Z - 24f) * 0.45f * g), a, CshCellSize * (0.95f + 0.5f * g), 0f, 2.2f * (1f - g) + 0.3f,
                        CshHot.WithAlpha(0.35f * (1f - g)), Rgba.White.Mix(CshIce, g).WithAlpha(1f - g));
                }
            float on = s.Down < 90f ? CshLeave(s) : CshOut(s.Up / 0.1f);  // the rail and its projectors
            IndBand(s.C, s.R + 2f, 3.4f, s.Aim - s.Half * on, s.Half * 2f * on, 0.5f, 3f, new Rgba(0.16f, 0.22f, 0.3f), tone.Mix(Rgba.White, 0.3f));
            for (int i = 0; i < 5; i++)
            {
                V2 o = V2.FromAngle(s.Aim + s.Half * on * (-1f + i * 0.5f)), side = o.Orthogonal(), m = s.C + o * (s.R + 2f);
                EfSlab(m - side * 3f, m + side * 3f, 5f, 0.5f, 5f, new Rgba(0.95f, 0.72f, 0.2f), new Rgba(1f, 0.9f, 0.55f));
                EfSheet(m - side * 2.4f, m + side * 2.4f, 5f, 17f, tone.WithAlpha(0.55f * on), tone.WithAlpha(0f));
            }
        }

        /// The light a shot sends through the cells: bright where it landed, and a ring running out from there.
        static float CshRipple(in CshAt s, Vector3 m, float r)
        {
            float hot = 0f;
            foreach (var h in s.Hits)
            {
                float g = s.Now - h.At;
                if (h.Perfect || g < 0f || g > 0.5f)
                    continue;
                float d = (CshOn(s.C, h.Ang, r, 24f) - m).magnitude, w = d - g * 190f;
                hot = Mathf.Max(hot, Mathf.Exp(-w * w / 60f) * (1f - g / 0.5f));
                if (d < 11f)
                    hot = Mathf.Max(hot, 1f - g / 0.16f);
            }
            return hot;
        }

        // --- Arcanist: Rune Circle ------------------------------------------------------------------------------------------------
        // A great circle written in the air and a smaller one on each side, turning. Their runes go out one by one, the great circle's last; a perfect parry sends it out.

        void DrawRuneCircle(in CshAt s)
        {
            int sides = Mathf.Max(1, Mathf.RoundToInt(s.Half / Game.ParryHalfArc)), runes = 14 + sides * 2 * 8, lit = Mathf.CeilToInt(s.Hp * runes), at = 0;
            if (s.Broke < 90f)
            {
                float g = s.Broke / 0.62f, t = s.Broke;
                for (int i = 0; i < 18 && g < 1f; i++)
                {
                    float b = i * MathX.Tau / 18f, a = s.Aim + 0.55f * Mathf.Cos(b) * (1f + 0.7f * CshOut(g));
                    Vector3 m = CshOn(s.C, a, s.R + 40f * CshHash(i + 4) * CshOut(g), 25f + 18f * Mathf.Sin(b) + 40f * CshHash(i) * t - 170f * t * t), d = CshSide(a) * -Mathf.Sin(b) + CshUp * Mathf.Cos(b);
                    CshGlyph(m, CshSide(a), CshUp, i, t * 7f * (CshHash(i + 2) - 0.5f), 4.6f * (1f - 0.4f * g), 1.8f * (1f - g), CshGold.Mix(CshWarn, 0.4f).WithAlpha(1f - g));
                    EfStick(m - d * 5f, m + d * 5f, 2.4f * (1f - g), 1f, Rgba.White.Mix(CshWarn, g).WithAlpha(1f - g), CshRune.WithAlpha(1f - g));
                }
                CshRail(s, CshRune);
                return;
            }
            Rgba tone = CshWorn(s, CshRune);
            CshCircle(s, 0f, 20f, 24.5f, 14, 0f, 1f, tone, ref at, lit);
            for (int k = 1; k <= sides; k++)
                for (int e = 0; e < 2; e++)
                {
                    float f = e == 0 ? -1f : 1f;
                    CshCircle(s, f * s.Half * (0.3f + 0.42f * k / sides), 12.5f, 20f, 8, 0.05f * k, -f, tone, ref at, lit);
                }
            for (int e = 0; e < 3; e++)  // out after the shots
            {
                float g = (s.Perfect - 0.05f * e) / 0.36f;
                if (g <= 0f || g >= 1f)
                    continue;
                Vector3 n = CshAhead(s.Aim, 0.12f).normalized, m = CshOn(s.C, s.Aim, s.R + 10f + (68f - 12f * e) * CshOut(g), 26f);
                float r = 20f + 5f * CshOut(g) - 3f * e, w = 2.2f * (1f - g) + 0.2f;
                Rgba c = (e == 0 ? CshGold : CshRune).Mix(Rgba.White, 0.5f * (1f - g)).WithAlpha(1f - g);
                CshHoop(m, n, r, 4f * (1f - g) + 0.3f, c, 0f, 1f, 28);
                CshStar(m, n, r * 0.94f, 1.5f + 5f * g, w, c);
            }
        }

        /// One circle, `off` rad from the aim: its disc, rings, star and runes. `at` counts the runes, and the first `lit` of them are.
        void CshCircle(in CshAt s, float off, float r, float z, int runes, float late, float way, Rgba tone, ref int at, int lit)
        {
            float drawn = s.Down < 90f ? CshLeave(s) : CshOut((s.Up - late) / 0.17f);
            int first = at;
            at += runes;
            if (drawn <= 0.02f)
                return;
            float a = s.Aim + off, hot = CshHeat(s, a, r / s.R * 0.8f), size = r * (0.75f + 0.25f * drawn) * (1f + 0.12f * CshPunch(s, 0.3f)), turn = way * (s.Now * 0.8f + 2.4f * (1f - drawn));
            Vector3 n = CshAhead(a, 0.16f).normalized, m = CshOn(s.C, a, s.R - (off == 0f ? 0f : 2f), z);
            CshAxes(n, out var x, out var y);
            Rgba line = tone.Mix(Rgba.White, 0.25f + 0.7f * hot), dim = new Rgba(0.26f, 0.2f, 0.42f), mid = tone.WithAlpha((0.1f + 0.5f * hot) * drawn), edge = tone.Mix(CshDeep, 0.3f).WithAlpha((0.36f + 0.4f * hot) * drawn);
            EfSolidAt(CshXY(m));
            const int K = 24;
            Vector3 p = m + x * size;
            for (int i = 1; i <= K; i++)
            {
                float b = i * MathX.Tau / K;
                Vector3 q = m + x * (Mathf.Cos(b) * size) + y * (Mathf.Sin(b) * size);
                CshTri(m, p, q, mid, edge, edge);
                p = q;
            }
            EfSolidDone();
            CshHoop(m, n, size, 2.6f + 1.4f * hot, line, turn, drawn, 34);
            CshHoop(m, n, size * 0.7f, 1.5f + hot, line, -turn, drawn, 26);
            if (drawn > 0.6f)
            {
                CshStar(m, n, size * 0.68f, turn * 1.4f, 1.5f + 0.8f * hot, line);
                CshHoop(m, n, size * 0.2f, 1.5f, CshGold, 0f, 1f, 12);
            }
            for (int i = 0; i < runes && (float)i / runes <= drawn; i++)
            {
                bool on = first + i < lit;
                float b = turn * 0.6f + i * MathX.Tau / runes;
                CshGlyph(m + (x * Mathf.Cos(b) + y * Mathf.Sin(b)) * (size * 0.85f), x, y, i * 3 + (int)(off * 10f) + 50, b - MathX.Pi / 2f, size * 0.24f, on ? 1.5f + 0.6f * hot : 1f,
                    on ? CshGold.Mix(Rgba.White, 0.25f + 0.7f * hot) : dim);
            }
        }

        static void CshAxes(Vector3 n, out Vector3 x, out Vector3 y)
        {
            x = Vector3.Cross(CshUp, n).normalized;
            y = Vector3.Cross(n, x);
        }

        /// A ring standing across `n`, `share` of the way round.
        void CshHoop(Vector3 m, Vector3 n, float r, float w, Rgba c, float from, float share, int segs)
        {
            CshAxes(n, out var x, out var y);
            Vector3 p = m + x * (Mathf.Cos(from) * r) + y * (Mathf.Sin(from) * r);
            segs = Mathf.Max(2, (int)(segs * share));
            for (int i = 1; i <= segs; i++)
            {
                float a = from + MathX.Tau * share * i / segs;
                Vector3 q = m + x * (Mathf.Cos(a) * r) + y * (Mathf.Sin(a) * r);
                if (p.z > 0.5f && q.z > 0.5f)
                    EfStick(p, q, w, w, c, c);
                p = q;
            }
        }

        /// Two triangles, one turned on the other.
        void CshStar(Vector3 m, Vector3 n, float r, float turn, float w, Rgba c)
        {
            CshAxes(n, out var x, out var y);
            for (int i = 0; i < 6; i++)
            {
                float a = turn + (i % 3) * MathX.Tau / 3f + (i < 3 ? 0f : MathX.Pi), b = a + MathX.Tau / 3f;
                EfStick(m + x * (Mathf.Cos(a) * r) + y * (Mathf.Sin(a) * r), m + x * (Mathf.Cos(b) * r) + y * (Mathf.Sin(b) * r), w, w, c, c);
            }
        }

        /// A rune: a staff and one or two strokes off it, one of four by its seed.
        void CshGlyph(Vector3 m, Vector3 x, Vector3 y, int seed, float turn, float size, float w, Rgba c)
        {
            Vector3 u = (x * Mathf.Cos(turn) + y * Mathf.Sin(turn)) * size, v = (y * Mathf.Cos(turn) - x * Mathf.Sin(turn)) * size;
            EfStick(m - v * 0.5f, m + v * 0.5f, w, w, c, c);
            switch ((int)(CshHash(seed) * 4f))
            {
                case 0:
                    EfStick(m + v * 0.5f, m + u * 0.42f, w, w, c, c);
                    EfStick(m + u * 0.42f, m, w, w, c, c);
                    break;
                case 1:
                    EfStick(m + v * 0.4f, m + u * 0.4f + v * 0.1f, w, w, c, c);
                    EfStick(m, m + u * 0.4f - v * 0.3f, w, w, c, c);
                    break;
                case 2:
                    EfStick(m - u * 0.36f, m + u * 0.36f, w, w, c, c);
                    break;
                default:
                    EfStick(m + v * 0.5f, m + u * 0.36f + v * 0.15f, w, w, c, c);
                    EfStick(m + v * 0.5f, m - u * 0.36f + v * 0.15f, w, w, c, c);
                    break;
            }
        }
    }
}
