using UnityEngine;

namespace Arena
{
    /// MOCKUP (Tools/Preview only, LITTANKSHEET=1 or LITTANK=<0-2>, ShotTank.cs): three concepts for a nicer A Literal Tank body,
    /// drawn in place of DrawTankBody (LiteralTankLook.cs) with the same size, turret, recoil and low-time blink.
    ///   0 Heavy Steel: the olive tank refined: a chamfered hull with a bevel, track cleats and sprockets, an engine grille,
    ///     exhausts and headlights, an angular turret with a mantlet, cupola, fume extractor, slotted muzzle brake and a star.
    ///   1 Desert Raider: the same build in sand with brown camo, sandbags on the glacis, jerrycans and a tarp roll.
    ///   2 Neon Steel: dark gunmetal with glowing amber trim lines, lit track cleats and a coil-wrapped barrel (the CRT look).
    public partial class ArenaApp
    {
        internal static int litTankMock = -1;  // Tools/Preview only

        struct LtPal { public Rgba Rim, Hull, Top, Deck, Tread, Cleat, Turret, TurretTop, Barrel, Dark, Mark, Light; }

        static readonly LtPal[] LtPals =
        {
            new LtPal { Rim = Hx(0x2c3317), Hull = Hx(0x58662f), Top = Hx(0x6b7a3a), Deck = Hx(0x3d4722), Tread = Hx(0x23261e),
                Cleat = Hx(0x4a4f42), Turret = Hx(0x4f5c2a), TurretTop = Hx(0x758541), Barrel = Hx(0x3a4320), Dark = Hx(0x1b1f10),
                Mark = Hx(0xf1ecd6), Light = Hx(0xfff1c2) },
            new LtPal { Rim = Hx(0x6e5a36), Hull = Hx(0xb8995e), Top = Hx(0xcdb074), Deck = Hx(0x8f7546), Tread = Hx(0x2e2a22),
                Cleat = Hx(0x57503f), Turret = Hx(0xa88b53), TurretTop = Hx(0xd8bd82), Barrel = Hx(0x7d6640), Dark = Hx(0x3e3220),
                Mark = Hx(0x6b4a2a), Light = Hx(0xfff1c2) },
            new LtPal { Rim = Hx(0x0c0f13), Hull = Hx(0x1f252d), Top = Hx(0x2a323c), Deck = Hx(0x171b21), Tread = Hx(0x0e1014),
                Cleat = Hx(0xffb347), Turret = Hx(0x252c35), TurretTop = Hx(0x323b47), Barrel = Hx(0x1a1f26), Dark = Hx(0x0a0c0f),
                Mark = Hx(0xffb347), Light = Hx(0xffd27a) },
        };

        V2 ltAt, ltFw, ltSide;  // the frame the mock draws in: x along ltFw, y along ltSide

        float ltAlpha;
        bool ltWarn;

        Rgba A(Rgba c) => TankA(ltAlpha, ltWarn ? c.Mix(TankWarn, 0.55f) : c);

        V2 Lt(float x, float y) => ltAt + ltFw * x + ltSide * y;

        void LtBox(float x, float y, float hl, float hw, Rgba c) => TankBox(Lt(x, y), ltFw, ltSide, hl, hw, c);

        void LtPoly(float[] xy, float inset, float dx, float dy, Rgba c)
        {
            SetColor(c);
            V2 mid = Lt(dx, dy);
            int n = xy.Length / 2;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                float sa = 1f - inset / Mathf.Max(1f, Mathf.Sqrt(xy[i * 2] * xy[i * 2] + xy[i * 2 + 1] * xy[i * 2 + 1]));
                float sb = 1f - inset / Mathf.Max(1f, Mathf.Sqrt(xy[j * 2] * xy[j * 2] + xy[j * 2 + 1] * xy[j * 2 + 1]));
                Tri(mid, Lt(xy[i * 2] * sa + dx, xy[i * 2 + 1] * sa + dy), Lt(xy[j * 2] * sb + dx, xy[j * 2 + 1] * sb + dy));
            }
        }

        void LtOutline(float[] xy, float w, Rgba c)
        {
            int n = xy.Length / 2;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Line(Lt(xy[i * 2], xy[i * 2 + 1]), Lt(xy[j * 2], xy[j * 2 + 1]), w, c);
            }
        }

        void LtStar(float x, float y, float r, Rgba c)
        {
            SetColor(c);
            V2 mid = Lt(x, y);
            for (int i = 0; i < 10; i++)
            {
                float a0 = i / 10f * MathX.Tau - MathX.Pi / 2f, a1 = (i + 1) / 10f * MathX.Tau - MathX.Pi / 2f;
                float r0 = i % 2 == 0 ? r : r * 0.42f, r1 = i % 2 == 0 ? r * 0.42f : r;
                Tri(mid, Lt(x + Mathf.Cos(a0) * r0, y + Mathf.Sin(a0) * r0), Lt(x + Mathf.Cos(a1) * r1, y + Mathf.Sin(a1) * r1));
            }
        }

        static readonly float[] LtHullXY = { -47f, -27f, 37f, -27f, 47f, -17f, 47f, 17f, 37f, 27f, -47f, 27f };
        static readonly float[] LtTurretXY = { 21f, -11f, 21f, 11f, 9f, 21f, -14f, 21f, -23f, 12f, -23f, -12f, -14f, -21f, 9f, -21f };

        void DrawTankBodyMock(Player p, TankVis v, V2 at, float sc, float alpha, float kick, bool warn, float t)
        {
            int s = Mathf.Clamp(litTankMock, 0, 2);
            LtPal K = LtPals[s];
            bool neon = s == 2;
            ltAlpha = alpha;
            ltWarn = warn && !neon;
            Rgba glow = warn ? TankWarn : K.Mark;
            V2.Axes(v.Hull, out ltFw, out ltSide);
            ltFw *= sc;
            ltSide *= sc;
            ltAt = at;
            // a soft ground shadow
            if (fxOn)
                GlowDisc(at + new V2(5f, 8f), 66f * sc, new Rgba(0f, 0f, 0f), 0.45f * alpha);
            LtBox(4f, 6f, 54f, 42f, new Rgba(0f, 0f, 0f, 0.22f * alpha));
            // exhaust puffs off the back as it drives
            if (fxOn && v.Rev > 0.05f)
                for (int i = 0; i < 4; i++)
                {
                    float k = Mathf.Repeat(t * 1.6f + i * 0.25f, 1f);
                    foreach (float y in new[] { -14f, 14f })
                        GlowDisc(Lt(-52f - 30f * k, y + 6f * Mathf.Sin(i * 2.3f + y)), (6f + 12f * k) * sc,
                            neon ? new Rgba(0.4f, 0.42f, 0.48f) : new Rgba(0.55f, 0.53f, 0.5f), 0.35f * (1f - k) * v.Rev * alpha);
                }
            // treads: base, edge, rolling cleats, sprockets at both ends
            float roll = Mathf.Repeat((p.Disp.X * ltFw.X + p.Disp.Y * ltFw.Y) / (sc * sc), 8f);
            foreach (float y in new[] { -31f, 31f })
            {
                LtBox(0f, y, 53f, 11f, A(K.Rim));
                LtBox(0f, y, 51f, 9f, A(K.Tread));
                for (float x = -48f + roll; x < 49f; x += 8f)
                    LtBox(x, y, 1.6f, 8f, neon ? TankA(alpha * (0.35f + 0.5f * Mathf.Clamp01(1f - Mathf.Abs(x) / 50f)), glow) : A(K.Cleat));
                foreach (float x in new[] { -46f, 46f })
                {
                    Circle(Lt(x, y), 7.5f * sc, A(K.Rim), 14);
                    Circle(Lt(x, y), 4.5f * sc, A(neon ? K.Turret : K.Cleat), 12);
                    Circle(Lt(x, y), 1.8f * sc, A(K.Dark), 8);
                }
            }
            // hull: rim, lit top plate (bevel), engine deck with grille, glacis weld, fenders
            LtPoly(LtHullXY, 0f, 0f, 0f, A(K.Rim));
            LtPoly(LtHullXY, 2.5f, 0f, 0f, A(K.Hull));
            LtPoly(LtHullXY, 7f, -1f, -1.5f, A(K.Top));
            LtBox(-36f, 0f, 9f, 18f, A(K.Deck));
            for (int i = 0; i < 5; i++)
                LtBox(-43f + i * 3.6f, 0f, 0.7f, 15f, A(K.Dark));
            Line(Lt(36f, -22f), Lt(36f, 22f), 1.2f * sc, A(K.Rim));
            Line(Lt(39f, -19f), Lt(39f, 19f), 0.8f * sc, A(K.Rim));
            if (neon)
            {
                LtOutline(LtHullXY, 1.6f * sc, TankA(alpha, glow));
                if (fxOn)
                    foreach (float y in new[] { -27f, 27f })
                        GlowDisc(Lt(-5f, y), 26f * sc, glow, 0.18f * alpha);
            }
            // rear exhausts, front headlights
            foreach (float y in new[] { -15f, 15f })
            {
                Circle(Lt(-46f, y), 3.6f * sc, A(K.Dark), 10);
                Circle(Lt(-46f, y), 2f * sc, TankA(alpha, new Rgba(0.08f, 0.07f, 0.06f)), 8);
                Circle(Lt(44f, y + Mathf.Sign(y) * 5f), 3f * sc, A(K.Rim), 10);
                Circle(Lt(44f, y + Mathf.Sign(y) * 5f), 2f * sc, TankA(alpha, K.Light), 8);
                if (fxOn)
                    GlowDisc(Lt(50f, y + Mathf.Sign(y) * 5f), 9f * sc, K.Light, 0.35f * alpha);
            }
            // style stowage
            if (s == 0)
            {
                LtBox(-14f, -23.5f, 10f, 3f, A(K.Deck));  // toolboxes on the fenders
                LtBox(10f, 23.5f, 12f, 3f, A(K.Deck));
                Line(Lt(-24f, 23.5f), Lt(-6f, 23.5f), 1.6f * sc, A(K.Dark));  // a tow cable
            }
            else if (s == 1)
            {
                Rgba camo = K.Mark, camo2 = K.Deck;
                Circle(Lt(18f, -16f), 7f * sc, A(camo), 14);
                Circle(Lt(25f, -12f), 5f * sc, A(camo), 12);
                Circle(Lt(-18f, 17f), 8f * sc, A(camo), 14);
                Circle(Lt(-10f, 20f), 5f * sc, A(camo2), 12);
                Circle(Lt(4f, -20f), 4.5f * sc, A(camo2), 12);
                for (int i = 0; i < 4; i++)  // sandbags on the glacis
                {
                    LtBox(41f, -15f + i * 10f, 3.2f, 4.6f, A(K.Rim));
                    LtBox(41f, -15f + i * 10f, 2.6f, 4f, A(new Rgba(0.83f, 0.76f, 0.58f)));
                }
                foreach (float y in new[] { -22f, -15f })  // jerrycans at the back
                {
                    LtBox(-48.5f, y, 2.5f, 3f, A(K.Rim));
                    LtBox(-48.5f, y, 2f, 2.5f, A(new Rgba(0.42f, 0.46f, 0.25f)));
                }
            }
            // the turret on your aim, kicked back by the shot
            V2.Axes(p.Aim, out ltFw, out ltSide);
            ltFw *= sc;
            ltSide *= sc;
            ltAt = at - ltFw * (kick * 2f);
            float back = kick * 9f;
            // barrel: tube, fume extractor, slotted muzzle brake
            LtBox(44f - back, 0f, 22f, 4.8f, A(K.Rim));
            LtBox(44f - back, -0.5f, 21.5f, 3.6f, A(K.Barrel));
            LtBox(44f - back, -1.6f, 21.5f, 1f, A(K.TurretTop));
            LtBox(47f - back, 0f, 5f, 6.2f, A(K.Rim));
            LtBox(47f - back, -0.4f, 4.4f, 5.2f, A(K.Barrel));
            LtBox(68f - back, 0f, 5f, 7.5f, A(K.Rim));
            LtBox(68f - back, -0.4f, 4.4f, 6.6f, A(K.Barrel));
            LtBox(68f - back, 0f, 0.9f, 6.8f, A(K.Dark));
            if (neon)
                for (int i = 0; i < 4; i++)  // coils glowing up the barrel
                {
                    LtBox(30f + i * 6f - back, 0f, 0.9f, 4.6f, TankA(alpha * (0.5f + 0.5f * kick), glow));
                    if (fxOn)
                        GlowDisc(Lt(30f + i * 6f - back, 0f), 7f * sc, glow, 0.2f * alpha);
                }
            // mantlet, angular turret with bevel
            LtBox(22f, 0f, 5f, 10f, A(K.Rim));
            LtBox(22f, -0.5f, 4f, 8.5f, A(K.Barrel));
            LtPoly(LtTurretXY, 0f, 0f, 0f, A(K.Rim));
            LtPoly(LtTurretXY, 2.2f, 0f, 0f, A(K.Turret));
            LtPoly(LtTurretXY, 6f, -1.5f, -1.5f, A(K.TurretTop));
            if (s == 1)
            {
                Circle(Lt(-6f, 13f), 5f * sc, A(K.Mark), 12);
                Circle(Lt(8f, -14f), 4f * sc, A(K.Mark), 10);
                LtBox(-25f, 0f, 3.5f, 12f, A(new Rgba(0.45f, 0.4f, 0.3f)));  // the tarp roll
                for (int i = 0; i < 3; i++)
                    LtBox(-25f, -8f + i * 8f, 3.6f, 0.6f, A(K.Dark));
            }
            if (neon)
            {
                LtOutline(LtTurretXY, 1.4f * sc, TankA(alpha, glow));
                LtBox(16f, 0f, 1.2f, 8f, TankA(alpha, glow));  // the sight slit
                if (fxOn)
                    GlowDisc(Lt(16f, 0f), 12f * sc, glow, 0.35f * alpha);
            }
            // cupola with its hatch, loader's hatch, periscope, antenna
            Circle(Lt(-7f, 9f), 8.5f * sc, A(K.Rim), 18);
            Circle(Lt(-7f, 9f), 7f * sc, A(K.Turret), 18);
            Circle(Lt(-8f, 8f), 4.6f * sc, A(K.Hull), 14);
            Line(Lt(-11f, 8f), Lt(-5f, 8f), 1f * sc, A(K.Rim));
            LtBox(-8f, -9f, 4.5f, 4.5f, A(K.Rim));
            LtBox(-8f, -9f, 3.6f, 3.6f, A(K.Hull));
            LtBox(6f, 9f, 1.5f, 3f, A(K.Dark));
            float sway = Mathf.Sin(t * 3f) * 2.5f * (0.3f + v.Rev);
            Circle(Lt(-18f, -15f), 1.8f * sc, A(K.Dark), 8);
            Line(Lt(-18f, -15f), Lt(-46f, -17f + sway), 0.8f * sc, A(neon ? glow.WithAlpha(0.7f) : K.Dark));
            if (s == 0)
                LtStar(6f, -10f, 4.6f * sc, A(K.Mark));
            else if (s == 2)
                LtStar(6f, -10f, 4f * sc, TankA(alpha, glow));
            // muzzle flash
            if (kick > 0.5f && fxOn)
            {
                float f = (kick - 0.5f) * 2f;
                V2 m = Lt(76f - back, 0f);
                GlowDisc(m, 30f * f + 8f, TankFlash, 0.9f * f * alpha);
                SetColor(TankFlash.WithAlpha(f * alpha));
                Tri(m + ltSide * 6f * f, m - ltSide * 6f * f, m + ltFw * 22f * f);
                Tri(m, m + ltSide * 14f * f + ltFw * 4f, m + ltSide * 4f * f);
                Tri(m, m - ltSide * 14f * f + ltFw * 4f, m - ltSide * 4f * f);
                Circle(m, 9f * f, Rgba.White.WithAlpha(f * alpha), 12);
            }
        }
    }
}
