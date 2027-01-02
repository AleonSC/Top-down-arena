using UnityEngine;

namespace Arena
{
    /// The Mender's Bow's jaws and its arrows of light (the owner's picks, Dec 29; Core/MendersBow.cs has the rules).
    ///
    /// The jaws (always: they are how you play): an arc on the floor in front of your feet, its middle on your aim. As you draw, light fills it from
    /// both ends toward the middle, green turning gold. Full, it is the Focus meter: a white bar runs in from each end and back out (Game.BowMarker),
    /// and they meet in the gold middle, which flares while letting go is a Focus shot. Let go there and the middle bursts; anywhere else and the
    /// bars go red, shake and fade. A beam past it shows the way the arrow goes, longer the fuller the draw.
    ///
    /// The arrows: a cut spear point of light with swept wings and a comet's tail: green (bigger, its tail longer, the harder it was drawn), gold and
    /// wound with wind for a Focus arrow, small and teal for Scatter's. Sized by the shot's radius, so Magnum Rounds show.
    public partial class ArenaApp
    {
        const float BowArrowR = 8f;          // the radius DrawLightArrow is drawn for (Defs.ArrowShot)
        const float BarGone = 0.4f;          // s: the jaws' last look after a release

        static readonly Rgba BowMint = new Rgba(0.5f, 1f, 0.68f), BowInk = new Rgba(0.02f, 0.035f, 0.05f), BowRed = new Rgba(0.95f, 0.3f, 0.34f), BowSpent = new Rgba(0.6f, 0.6f, 0.62f);

        // --- The jaws: flat on the floor, in both views --------------------------------------------------------------------

        struct BowJawState { public float C, M, Gone, Al, Pop, T; public bool Full, Hot, Hit, Miss; public Rgba Col; }

        void DrawBowJaws(Player me, float t)
        {
            bool drawing = me.DrawT > 0f, bar = drawing && game.BowFocusBar(me, me.DrawT);
            if (!drawing && (!Juicy || barFxT >= BarGone))
                return;
            float since = bar ? me.DrawT - game.BowFull(me) : 0f, gone = drawing ? 0f : barFxT / BarGone;
            var s = new BowJawState
            {
                C = drawing ? game.BowCharge(me, me.DrawT) : 1f, M = !drawing ? barFxM : bar ? Game.BowMarker(since) : 0f, Gone = gone, Al = 1f - gone, T = t,
                Pop = bar && Juicy ? BarEaseBack(since / BarPop) : 1f, Full = bar || !drawing, Hot = bar && game.BowInZone(me, me.DrawT), Hit = !drawing && barFxOk, Miss = !drawing && !barFxOk
            };
            s.Col = s.Miss ? BowRed : s.Full ? BowGold : BowMint.Mix(BowGold, s.C * s.C * s.C);
            BowJaws(me, s);
        }

        void BowJaws(Player me, BowJawState s)
        {
            const float half = 1.45f, w = 9f;
            float r = me.Def.BodyR + 38f, z = half * Game.BowFocusZone;
            V2 o = me.Disp + (s.Miss ? V2.FromAngle(me.Aim).Orthogonal() * (Mathf.Sin(barFxT * 90f) * 3f * s.Al) : V2.Zero), dir = V2.FromAngle(me.Aim);
            float width = w * s.Pop;
            BowSweep(o, r, width + 5f, me.Aim - half - 0.04f, me.Aim + half + 0.04f, BowInk.WithAlpha(0.7f * s.Al), BowInk.WithAlpha(0.7f * s.Al));
            Rgba soft = s.Col.WithAlpha(0.12f * s.Al), on = s.Col.WithAlpha((s.Full ? 0.7f : 0.95f) * s.Al);
            float k = s.Full ? s.M : s.C;
            for (int e = -1; e <= 1; e += 2)
                BowSweep(o, r, width, me.Aim + e * half, me.Aim + e * half * (1f - k), soft, on);
            // the way the arrow goes
            float from = r + 12f, to = r + Mathf.Lerp(70f, 230f, s.C);
            BowBand(o, dir, from, to, 5f, 1.5f, s.Col.WithAlpha((0.25f + 0.55f * s.C) * s.Al), s.Col.WithAlpha(0f));
            if (!s.Full)
            {
                BowChevron(o + dir * (r + 14f), dir, 9f, 4f, s.Col.WithAlpha(0.5f + 0.5f * s.C));
                return;
            }
            bool lit = s.Hot || s.Hit;
            float grow = (lit ? 6f : 2f) + (s.Hit ? 26f * EaseOut3(s.Gone) : s.Hot ? Mathf.Sin(s.T * 30f) * 1.5f : 0f);
            Rgba zone = lit ? BowGoldHot.Mix(Rgba.White, s.Hit ? 0.8f * s.Al : 0.25f) : s.Miss ? BowSpent : BowGold;
            if (lit)
                GlowDisc(o + dir * r, 70f, BowGold, 0.55f * s.Al);
            BowSweep(o, r, width + grow + 4f, me.Aim - z - 0.03f, me.Aim + z + 0.03f, BowInk.WithAlpha(0.8f * s.Al), BowInk.WithAlpha(0.8f * s.Al));
            BowSweep(o, r, width + grow, me.Aim - z, me.Aim + z, zone.WithAlpha((s.Miss ? 0.4f : lit ? 1f : 0.85f) * s.Al), zone.WithAlpha((s.Miss ? 0.4f : lit ? 1f : 0.85f) * s.Al));
            BowChevron(o + dir * (r + 15f + grow * 0.5f), dir, lit ? 14f : 11f, 5f, zone.WithAlpha(s.Al));
            if (s.Hit)
                return;
            for (int e = -1; e <= 1; e += 2)
            {
                float at = me.Aim + e * half * (1f - s.M);
                BowSweep(o, r, width + 13f, at - 0.075f, at + 0.075f, BowInk.WithAlpha(0.8f * s.Al), BowInk.WithAlpha(0.8f * s.Al));
                Rgba run = s.Miss ? BowRed : Rgba.White;
                BowSweep(o, r, width + 10f, at - 0.045f, at + 0.045f, run.WithAlpha(s.Al), run.WithAlpha(s.Al));
            }
        }

        /// A flat arc, from angle a0 to a1, its colour running from ca to cb (never a standing rim, as Arc's are in the 3D view).
        void BowSweep(V2 o, float r, float width, float a0, float a1, Rgba ca, Rgba cb)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(a1 - a0) / 0.12f));
            V2 u = V2.FromAngle(a0);
            float r0 = r - width * 0.5f, r1 = r + width * 0.5f;
            for (int i = 0; i < n; i++)
            {
                V2 v = V2.FromAngle(Mathf.Lerp(a0, a1, (i + 1f) / n));
                Rgba p = ca.Mix(cb, i / (float)n).WithAlpha(Mathf.Lerp(ca.A, cb.A, i / (float)n)), q = ca.Mix(cb, (i + 1f) / n).WithAlpha(Mathf.Lerp(ca.A, cb.A, (i + 1f) / n));
                VQuad(o + u * r0, p, o + v * r0, q, o + v * r1, q, o + u * r1, p);
                u = v;
            }
        }

        /// A band from `a` along `dir`, u0 to u1 px out, `h0` and `h1` px to each side, its colour running from ca to cb.
        void BowBand(V2 a, V2 dir, float u0, float u1, float h0, float h1, Rgba ca, Rgba cb)
        {
            V2 n = dir.Orthogonal(), p = a + dir * u0, q = a + dir * u1;
            VQuad(p - n * h0, ca, q - n * h1, cb, q + n * h1, cb, p + n * h0, ca);
        }

        void BowChevron(V2 at, V2 dir, float w, float width, Rgba col)
        {
            V2 n = dir.Orthogonal(), d = dir * width, tip = at + dir * (w * 0.6f);
            SetColor(col);
            Quad(at + n * w - d * 0.5f, tip - d * 0.5f, tip + d * 0.5f, at + n * w + d * 0.5f);
            Quad(at - n * w - d * 0.5f, tip - d * 0.5f, tip + d * 0.5f, at - n * w + d * 0.5f);
        }

        // --- The arrows (WorldShots.cs) ------------------------------------------------------------------------------------

        /// An arrow of the bow's in flight: a drawn one, a Focus one or one of Scatter's.
        void DrawBowShot(Bullet b, float t)
        {
            bool focus = b.Kind == Defs.FocusArrow, small = b.Kind == Defs.ScatterArrow;
            V2 dir = b.Vel.Normalized();
            float speed = b.Vel.Length, c = focus ? 1f : small ? 0.35f : Mathf.Clamp01((speed - 450f) / 500f), flown = Mathf.Max(0f, (b.Life0 - b.Life) * speed);
            float k = b.Radius / BowArrowR * (focus || small ? 1f : Mathf.Lerp(0.72f, 1f, c)), z = BowShotZ(b);
            Rgba glow = focus ? BowGold : small ? ScatterTeal : BowMint;
            BowTail(b.Pos - dir * (17f * k), dir, Mathf.Min(flown, focus ? 230f : small ? 62f : Mathf.Lerp(54f, 162f, c)), 9f * k, z, glow);
            if (focus)
                BowWinds(b, dir, dir.Orthogonal(), t, flown);
            DrawLightArrow(b.Pos, dir, k, z, glow, 1f);
        }

        /// A comet's tail behind `at`: soft at its sides, white hot at its middle; a tapering streak in the air in the 3D view.
        void BowTail(V2 at, V2 dir, float len, float w, float z, Rgba glow)
        {
            Rgba hot = glow.Mix(Rgba.White, 0.55f);
            const int n = 8;
            for (int i = n - 1; i >= 0; i--)
            {
                float u = i / (float)n, v = (i + 1f) / n, fu = (1f - u) * (1f - u), fv = (1f - v) * (1f - v);
                float wu = w * Mathf.Min(1f, 0.25f + u * 5f) * (1f - 0.75f * u), wv = w * Mathf.Min(1f, 0.25f + v * 5f) * (1f - 0.75f * v);  // (a drop: narrow at its nose, no square end)
                V2 p = at - dir * (len * u), q = at - dir * (len * v);
                BowSoft(p, q, z, wu * 1.7f, wv * 1.7f, glow.WithAlpha(0.7f * fu), glow.WithAlpha(0.7f * fv));
                BowSoft(p, q, z, wu * 0.6f, wv * 0.6f, hot.WithAlpha(fu), hot.WithAlpha(fv));
            }
        }

        /// A streak from p to q, `wp` and `wq` px to each side of it, clear at its edges; `z` up and facing the camera in the 3D view.
        void BowSoft(V2 p, V2 q, float z, float wp, float wq, Rgba cp, Rgba cq)
        {
            if (!Ef3D)
            {
                Ribbon(p, q, wp, wq, cp, cq);
                return;
            }
            EfSolidAt((p + q) * 0.5f);
            Vector3 a = EfV(p, z), b = EfV(q, z), up = EfAcross(b - a), ca = EfCam(a), cb = EfCam(b);
            Color ka = EfInk(cp), kb = EfInk(cq), za = EfInk(cp.WithAlpha(0f)), zb = EfInk(cq.WithAlpha(0f));
            EfQuadCam(ca, cb, cb + up * wq, ca + up * wp, ka, kb, zb, za);
            EfQuadCam(ca, cb, cb - up * wq, ca - up * wp, ka, kb, zb, za);
            EfSolidDone();
        }

        float BowShotZ(Bullet b)
        {
            float z = GunShotZ(b);
            return z > 0f ? z : PvShotLift;
        }

        /// A Focus arrow's wind: two ribbons twisting round its path.
        void BowWinds(Bullet b, V2 dir, V2 n, float t, float flown)
        {
            for (int r = 0; r < 2; r++)
            {
                V2 prev = b.Pos;
                for (int i = 1; i < 16 && i * 12f <= flown; i++)
                {
                    V2 at = b.Pos - dir * (12f * i) + n * (Mathf.Sin(i * 0.7f - t * 40f + r * MathX.Pi) * (8f + i * 1.5f));
                    Line(prev, at, 2.4f * (1f - i / 18f), BowWind.WithAlpha(0.4f * (1f - i / 16f)));
                    prev = at;
                }
            }
        }

        /// An arrow made of light, its middle at `at`, `k` times a full draw's size, `z` up in the 3D view: a long cut spear point, and swept wings of light breaking off it.
        void DrawLightArrow(V2 at, V2 dir, float k, float z, Rgba glow, float al)
        {
            V2 n = dir.Orthogonal(), tip = at + dir * (15f * k), tail = at - dir * (27f * k);
            Rgba hot = glow.Mix(Rgba.White, 0.55f).WithAlpha(al), white = Rgba.White.WithAlpha(al);
            glow = glow.WithAlpha(al);
            V2 mid = tip - dir * (14f * k), nose = tip + dir * (5f * k);
            for (int w = 0; w < 2; w++)
                for (int e = -1; e <= 1; e += 2)
                {
                    V2 root = tip - dir * ((9f + 12f * w) * k), end = root - dir * (20f * k) + n * (e * (14f - 4f * w) * k);
                    BowSoft(root, end, z, 4.5f * k, 1f, glow.WithAlpha((0.95f - 0.3f * w) * al), glow.WithAlpha(0f));
                    BowSoft(root, end, z, 1.8f * k, 0.5f, Rgba.White.WithAlpha((0.95f - 0.3f * w) * al), glow.WithAlpha(0f));
                }
            if (!Ef3D)
            {
                SetColor(glow);
                Quad(nose, mid + n * (6f * k), tail, mid - n * (6f * k));
                SetColor(white);
                Quad(tip + dir * (1f * k), mid + n * (2.8f * k), tail + dir * (6f * k), mid - n * (2.8f * k));
                return;
            }
            EfSolidAt(at);
            Vector3 f = EfV(nose, z), r = EfV(tail, z), up = EfV(mid, z + 4.2f * k), low = EfV(mid, z - 4.2f * k), c = EfV(mid, z);
            for (int e = -1; e <= 1; e += 2)
            {
                Vector3 s = EfV(mid + n * (e * 5.4f * k), z);
                EfFacet(f, s, low, c, glow, glow, glow, 0.3f);
                EfFacet(r, s, low, c, glow, glow, glow, 0.3f);
                EfFacet(f, s, up, c, white, glow, hot, 0.8f);
                EfFacet(r, s, up, c, glow, glow, hot, 0.8f);
            }
            EfSolidDone();
        }
    }
}
