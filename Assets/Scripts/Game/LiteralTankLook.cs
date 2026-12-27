using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// A Literal Tank (Core/LiteralTank.cs), the "Heavy Steel" look (from Docs/Mockups/a-literal-tank.html's "Olive steel"): an olive tank drawn in
    /// place of the player. It falls onto you over Game.TankDrop s (its shadow grows under you, a dust ring as it lands); the hull
    /// turns toward where it drives (eased here, from how it moves: it reverses rather than spinning round) and leaves tread
    /// marks; the turret follows your aim and kicks back as each shell leaves (Defs.TankShell, drawn as a fat glowing round with
    /// a smoke trail). The last 3 s the hull blinks red; when it ends a charred wreck is left a moment where it blew up.
    /// A steel armour bar with the time as a hairline under it sits over the health bar. Replicated state is Player.TankT,
    /// TankArmor and TankMax; the hull's heading, the marks, the recoil and the wreck are local. Visual effects off: no glow,
    /// sparks, smoke or marks.
    public partial class ArenaApp
    {
        class TankVis
        {
            public bool Up;
            public float OnAt = -9f, OffAt = -9f;
            public float Hull;                         // the hull's heading (radians), eased toward where it drives
            public V2 Last, WreckAt;
            public float WreckHull;
            public float MarkT;                        // until the next pair of tread marks
            public bool Landed;                        // the landing's crash played
            public float WarnAt;                       // the next low-time beep (your own tank)
            public float Rev;                          // the engine's revs (0 idle, 1 driving), eased
            public int ShotId = -1;                    // the newest shell seen leaving the barrel (TankFired)
            public float DustT;                        // until the next puff of dust off the treads
            public readonly List<TankMark> Marks = new List<TankMark>();
        }

        struct TankMark { public V2 At; public float Ang, Born; }

        readonly Dictionary<int, TankVis> tankVis = new Dictionary<int, TankVis>();
        const float TankHullTurn = 5f, TankMarkLife = 3.5f, TankMarkGap = 0.05f, TankWreckLife = 1.6f, TankFallPx = 420f, TankRecoil = 0.18f;
        static readonly Rgba TankWarn = new Rgba(0.82f, 0.29f, 0.23f), TankFlash = new Rgba(1f, 0.9f, 0.63f), TankBarFill = new Rgba(0.62f, 0.71f, 0.78f);

        static float TankWrap(float r) => Mathf.Repeat(r + MathX.Pi, MathX.Tau) - MathX.Pi;

        static float TankEase(float k) { k = Mathf.Clamp01(k); return 1f - (1f - k) * (1f - k); }

        TankVis TankState(Player p, float t)
        {
            bool on = Game.TankOn(p);
            if (!tankVis.TryGetValue(p.Id, out var v))
            {
                if (!on)
                    return null;
                tankVis[p.Id] = v = new TankVis { Up = true, OnAt = t - Game.TankSince(p), Hull = p.Aim, Last = p.Disp, Landed = Game.TankSince(p) >= Game.TankDrop };  // a late joiner sees it already down
            }
            if (on && !v.Up)
            {
                v.OnAt = t - Mathf.Clamp(Game.TankSince(p), 0f, 0.2f);
                v.Hull = p.Aim;
                v.Last = p.Disp;
                v.Landed = false;
                v.Rev = 0f;
            }
            else if (!on && v.Up)
            {
                v.OffAt = t;
                v.WreckAt = p.Disp;
                v.WreckHull = v.Hull;
                if (Juicy)
                    Sparks(p.Disp, Game.TankFire, 18, 260f, 0.5f, 2.6f);
                sounds?.Play(Sfx.LitTankHatch, p == game.Me ? 0.6f : 0.3f, Time.unscaledTime);  // you pop out (the wreck's boom is sent)
            }
            v.Up = on;
            float dt = Mathf.Max(0f, Time.deltaTime);
            if (on && dt > 0f)
            {
                V2 moved = p.Disp - v.Last;
                if (moved.Length > 18f * dt)  // driving: the hull turns toward it, or backs up if that's nearer
                {
                    float want = Mathf.Atan2(moved.Y, moved.X);
                    float d = TankWrap(want - v.Hull);
                    if (Mathf.Abs(d) > MathX.Pi * 0.6f)
                        d = TankWrap(want + MathX.Pi - v.Hull);
                    v.Hull += Mathf.Clamp(d, -TankHullTurn * dt, TankHullTurn * dt);
                    if (fxOn && (v.DustT -= dt) <= 0f)  // dust kicked up off the back of the treads
                    {
                        v.DustT = 0.07f;
                        V2.Axes(v.Hull, out V2 hf, out V2 hs);
                        V2 back = moved.Dot(hf) >= 0f ? -hf : hf;
                        for (int e = -1; e <= 1; e += 2)
                        {
                            float life = Rnd(0.5f, 0.9f);
                            AddPart(new Part { Kind = PDust, Pos = p.Disp + back * 50f + hs * (31f * e), Vel = back * Rnd(20f, 50f) + hs * (e * Rnd(5f, 25f)),
                                Life = life, Max = life, Size = Rnd(5f, 9f), Col = new Rgba(0.6f, 0.56f, 0.46f) });
                        }
                    }
                    if (fxOn && (v.MarkT -= dt) <= 0f)
                    {
                        v.MarkT = TankMarkGap;
                        v.Marks.Add(new TankMark { At = p.Disp, Ang = v.Hull, Born = t });
                    }
                }
            }
            if (on)
            {
                TankSounds(p, v, t, dt);
                TankShotFeel(p, v);
            }
            v.Last = p.Disp;
            v.Marks.RemoveAll(m => t - m.Born > TankMarkLife || m.Born > t);  // (a mark from another clock never stays)
            return v;
        }

        float tankEngineLevel, tankEnginePitch = 1f, tankEngineAt = -9f;  // the loudest tank's engine this frame (TickLitTankSound)
        const float TankRevSpeed = 150f;  // px/s: driving this fast is full revs

        /// The landing's crash, your own tank's low-time beeps, and the engine's level and pitch (LitTankSoundBank.cs).
        void TankSounds(Player p, TankVis v, float t, float dt)
        {
            bool mine = p == game.Me;
            float since = t - v.OnAt;
            if (!v.Landed && since >= Game.TankDrop)
            {
                v.Landed = true;
                sounds?.Play(Sfx.LitTankLand, mine ? 0.9f : 0.5f, Time.unscaledTime);
                TankLanded(p, v);
            }
            if (mine && p.TankT < 3f && t >= v.WarnAt)
            {
                v.WarnAt = t + 0.5f;
                sounds?.Play(Sfx.LitTankWarn, 0.45f, Time.unscaledTime);
            }
            if (!v.Landed)
                return;
            float speed = dt > 0f ? (p.Disp - v.Last).Length / dt : 0f;
            v.Rev = Mathf.MoveTowards(v.Rev, Mathf.Clamp01(speed / TankRevSpeed), dt * 2.5f);
            float level = (mine ? 1f : 0.5f) * (0.4f + 0.6f * v.Rev);
            if (Time.unscaledTime - tankEngineAt > 0.05f || level >= tankEngineLevel)
            {
                tankEngineLevel = level;
                tankEnginePitch = 0.82f + 0.35f * v.Rev;
                tankEngineAt = Time.unscaledTime;
            }
        }

        void TickLitTankSound()
        {
            if (sounds != null)
                sounds.SetLitTankEngine(Time.unscaledTime - tankEngineAt < 0.25f ? tankEngineLevel * 0.5f : 0f, tankEnginePitch);
        }

        /// From DrawPlayer, before the model: the tank (true: it is drawn in place of the model), or while it falls, the tank
        /// coming down over you (false: you are still drawn), or after, its wreck (false).
        bool DrawLiteralTank(Player p, float t, float alpha)
        {
            if (p.TankT <= 0f && !tankVis.ContainsKey(p.Id))
                return false;
            var v = TankState(p, t);
            if (v == null)
                return false;
            int was = FormFloor();
            foreach (var m in v.Marks)  // the tread marks, fading
            {
                float a = 0.32f * (1f - (t - m.Born) / TankMarkLife) * alpha;
                V2.Axes(m.Ang, out V2 fw, out V2 side);
                TankBox(m.At + side * 30f, fw, side, 3f, 6f, new Rgba(0f, 0f, 0f, a));
                TankBox(m.At - side * 30f, fw, side, 3f, 6f, new Rgba(0f, 0f, 0f, a));
            }
            FormDone(p.Disp, was);
            if (!v.Up)
            {
                float k = (t - v.OffAt) / TankWreckLife;
                if (k < 1f)  // the charred wreck, smoking, then gone
                {
                    V2.Axes(v.WreckHull, out V2 fw, out V2 side);
                    float a = alpha * (1f - k * k);
                    if (Ef3D)  // (its hulk: Views/Models/SculptedForms.cs)
                    {
                        LtkWarn = false;
                        MsTankForm(p, v.WreckAt, v.WreckHull, 1f, a, 0f, 0f, 0f, true);
                        int mode = pvMode;
                        EfBegin(v.WreckAt);
                        for (int i = 0; i < 6 && fxOn; i++)
                        {
                            float q = Mathf.Repeat(t * 0.6f + i / 6f, 1f);
                            EfPuff(v.WreckAt + new V2(Mathf.Sin(i * 2.4f + q * 3f) * 10f, 0f), 40f + 90f * q, 12f + 18f * q, new Rgba(0.35f, 0.33f, 0.3f, 0.4f * (1f - q) * (1f - k)));
                        }
                        EfEnd();
                        FormDone(v.WreckAt, mode);
                        return false;
                    }
                    TankBox(v.WreckAt, fw, side, 50f, 30f, new Rgba(0.09f, 0.09f, 0.08f, 0.9f * a));
                    Circle(v.WreckAt, 18f, new Rgba(0.13f, 0.12f, 0.11f, a), 18);
                    if (fxOn)
                        GlowDisc(v.WreckAt + new V2(0f, -10f - 30f * k), 26f + 20f * k, new Rgba(0.35f, 0.33f, 0.3f), 0.35f * (1f - k));
                }
                else if (v.Marks.Count == 0)
                    tankVis.Remove(p.Id);
                return false;
            }
            float since = t - v.OnAt;
            if (since < Game.TankDrop)  // falling onto you: a growing shadow, the tank dropping out of the sky
            {
                float k = since / Game.TankDrop;
                was = FormFloor();
                GlowDisc(p.Disp, 30f + 34f * k, new Rgba(0f, 0f, 0f), 0.25f + 0.35f * k);
                float rr = 90f - 40f * TankEase(k), spin = k * 1.6f;  // a target reticle closing in where it lands
                Rgba rc = TankWarn.WithAlpha((0.35f + 0.5f * k) * alpha);
                for (int i = 0; i < 4; i++)
                    Arc(p.Disp, rr, 2.5f, rc, 10, spin + i * MathX.Pi / 2f + 0.25f, MathX.Pi / 2f - 0.5f);
                for (int i = 0; i < 4; i++)
                {
                    V2 d = V2.FromAngle(spin + i * MathX.Pi / 2f);
                    Line(p.Disp + d * (rr - 12f), p.Disp + d * (rr + 10f), 2.5f, rc);
                }
                FormDone(p.Disp, was);
                DrawTankBody(p, v, p.Disp + new V2(0f, Ef3D ? 0f : -TankFallPx * (1f - k) * (1f - k)), Ef3D ? 1f : 1f + 0.35f * (1f - k), alpha, 0f, false, TankFallPx * (1f - k) * (1f - k));
                return false;
            }
            if (since < Game.TankDrop + 0.35f && fxOn)  // the dust as it lands
            {
                float k = (since - Game.TankDrop) / 0.35f;
                Rgba dust = new Rgba(0.75f, 0.7f, 0.58f, 0.6f * (1f - k) * alpha);
                if (Ef3D)
                {
                    EfBegin(p.Disp);
                    EfWave(p.Disp, 50f + 80f * TankEase(k), 26f * (1f - k), dust, 36);
                    for (int i = 0; i < 10; i++)
                        EfPuff(p.Disp + V2.FromAngle(i * MathX.Tau / 10f) * (52f + 74f * TankEase(k)), 8f + 22f * k, 13f + 8f * k, dust.WithAlpha(dust.A * 0.7f));
                    EfEnd();
                    FormDone(p.Disp, was);
                }
                else
                    Arc(p.Disp, 50f + 80f * TankEase(k), 6f * (1f - k) + 1f, dust, 36);
            }
            bool warn = p.TankT < 3f && Mathf.Repeat(t * 6f, 1f) < 0.5f;
            DrawTankBody(p, v, p.Disp, 1f, alpha, TankKick(p), warn);
            return true;
        }

        /// How far the barrel is kicked back (0-1): from the newest shell this player fired.
        float TankKick(Player p)
        {
            float best = 0f;
            foreach (var b in game.Bullets.Values)
            {
                if (b.Kind != Defs.TankShell || b.Owner != p.Id)
                    continue;
                float age = b.Life0 - b.Life;
                if (age < TankRecoil)
                    best = Mathf.Max(best, 1f - age / TankRecoil);
            }
            return best;
        }

        /// A box of half-length hl along fw and half-width hw along side.
        void TankBox(V2 c, V2 fw, V2 side, float hl, float hw, Rgba col) =>
            Quad(c - fw * hl - side * hw, c + fw * hl - side * hw, c + fw * hl + side * hw, c - fw * hl + side * hw, col);

        static Rgba TankA(float alpha, Rgba c) => c.WithAlpha(c.A * alpha);

        static readonly Rgba LTkRim = Hx(0x2c3317), LTkHull = Hx(0x58662f), LTkTop = Hx(0x6b7a3a), LTkDeck = Hx(0x3d4722), LTkTread = Hx(0x23261e),
            LTkCleat = Hx(0x4a4f42), LTkTurret = Hx(0x4f5c2a), LTkTurretTop = Hx(0x758541), LTkBarrel = Hx(0x3a4320), LTkDark = Hx(0x1b1f10),
            LTkStar = Hx(0xf1ecd6), LTkLight = Hx(0xfff1c2);
        static readonly float[] LTkHullXY = { -47f, -27f, 37f, -27f, 47f, -17f, 47f, 17f, 37f, 27f, -47f, 27f };
        static readonly float[] LTkTurretXY = { 21f, -11f, 21f, 11f, 9f, 21f, -14f, 21f, -23f, 12f, -23f, -12f, -14f, -21f, 9f, -21f };

        V2 LtkAt, LtkFw, LtkSide;  // the frame DrawTankBody draws in: x along LtkFw, y along LtkSide
        float LtkAlpha;
        bool LtkWarn;

        V2 LTk(float x, float y) => LtkAt + LtkFw * x + LtkSide * y;

        Rgba LTkCol(Rgba c) => TankA(LtkAlpha, LtkWarn ? c.Mix(TankWarn, 0.55f) : c);

        void LTkBox(float x, float y, float hl, float hw, Rgba c) => TankBox(LTk(x, y), LtkFw, LtkSide, hl, hw, c);

        /// A convex outline (x, y pairs) as a fan, shrunk by inset and shifted by (dx, dy): a bevel is the same shape twice.
        void LTkPoly(float[] xy, float inset, float dx, float dy, Rgba c)
        {
            SetColor(c);
            V2 mid = LTk(dx, dy);
            int n = xy.Length / 2;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                float sa = 1f - inset / Mathf.Max(1f, Mathf.Sqrt(xy[i * 2] * xy[i * 2] + xy[i * 2 + 1] * xy[i * 2 + 1]));
                float sb = 1f - inset / Mathf.Max(1f, Mathf.Sqrt(xy[j * 2] * xy[j * 2] + xy[j * 2 + 1] * xy[j * 2 + 1]));
                Tri(mid, LTk(xy[i * 2] * sa + dx, xy[i * 2 + 1] * sa + dy), LTk(xy[j * 2] * sb + dx, xy[j * 2 + 1] * sb + dy));
            }
        }

        void LTkStarAt(float x, float y, float r, Rgba c)
        {
            SetColor(c);
            V2 mid = LTk(x, y);
            for (int i = 0; i < 10; i++)
            {
                float a0 = i / 10f * MathX.Tau - MathX.Pi / 2f, a1 = (i + 1) / 10f * MathX.Tau - MathX.Pi / 2f;
                float r0 = i % 2 == 0 ? r : r * 0.42f, r1 = i % 2 == 0 ? r * 0.42f : r;
                Tri(mid, LTk(x + Mathf.Cos(a0) * r0, y + Mathf.Sin(a0) * r0), LTk(x + Mathf.Cos(a1) * r1, y + Mathf.Sin(a1) * r1));
            }
        }

        /// The "Heavy Steel" tank: treads with rolling cleats and sprockets, a chamfered bevelled hull with an engine grille,
        /// exhausts (puffing as it drives), headlights, toolboxes and a tow cable; the angular turret on your aim with its
        /// mantlet, fume extractor, slotted muzzle brake, cupola, hatch, periscope, antenna and star; recoil and muzzle flash.
        void DrawTankBody(Player p, TankVis v, V2 at, float sc, float alpha, float kick, bool warn, float up = 0f)
        {
            float t = game.AnimT;
            LtkAlpha = alpha;
            LtkWarn = warn;
            V2.Axes(v.Hull, out LtkFw, out LtkSide);
            LtkFw *= sc;
            LtkSide *= sc;
            LtkAt = at;
            if (fxOn)  // a soft ground shadow
                GlowDisc(at + new V2(5f, 8f), 66f * sc, new Rgba(0f, 0f, 0f), 0.45f * alpha);
            LTkBox(4f, 6f, 54f, 42f, new Rgba(0f, 0f, 0f, 0.22f * alpha));
            if (fxOn && v.Rev > 0.05f)  // exhaust puffs off the back as it drives
                for (int i = 0; i < 4; i++)
                {
                    float k = Mathf.Repeat(t * 1.6f + i * 0.25f, 1f);
                    for (int e = -1; e <= 1; e += 2)
                        GlowDisc(LTk(-52f - 30f * k, e * 14f + 6f * Mathf.Sin(i * 2.3f + e * 14f)), (6f + 12f * k) * sc,
                            new Rgba(0.55f, 0.53f, 0.5f), 0.35f * (1f - k) * v.Rev * alpha);
                }
            if (Ef3D)  // (a model in the 3D view: Views/Models/SculptedForms.cs)
            {
                MsTankForm(p, at, v.Hull, sc, alpha, kick, up, Mathf.Sin(t * 3f) * 2.5f * (0.3f + v.Rev), false);
                if (kick > 0.5f && fxOn)
                {
                    float f = (kick - 0.5f) * 2f;
                    V2 fire = V2.FromAngle(p.Aim), m = at + fire * (76f * sc);
                    int mode = pvMode;
                    EfBegin(m, 36f * sc);
                    GlowDisc(m, 30f * f + 8f, TankFlash, 0.9f * f * alpha);
                    EfBar(EfV(m, 36f * sc), EfV(m + fire * (46f * f), 36f * sc), 20f * f, 2f, TankFlash.WithAlpha(f * alpha), TankFlash.WithAlpha(0f));
                    EfBar(EfV(m, 36f * sc), EfV(m + fire * (26f * f), 36f * sc), 10f * f, 2f, Rgba.White.WithAlpha(f * alpha), Rgba.White.WithAlpha(0f));
                    EfEnd();
                    FormDone(at, mode);
                }
                return;
            }
            // treads: rim, base, cleats rolling as it drives, sprockets at both ends
            float roll = Mathf.Repeat((p.Disp.X * LtkFw.X + p.Disp.Y * LtkFw.Y) / (sc * sc), 8f);
            for (int e = -1; e <= 1; e += 2)
            {
                float y = e * 31f;
                LTkBox(0f, y, 53f, 11f, LTkCol(LTkRim));
                LTkBox(0f, y, 51f, 9f, LTkCol(LTkTread));
                for (float x = -48f + roll; x < 49f; x += 8f)
                    LTkBox(x, y, 1.6f, 8f, LTkCol(LTkCleat));
                for (int f = -1; f <= 1; f += 2)
                {
                    Circle(LTk(f * 46f, y), 7.5f * sc, LTkCol(LTkRim), 14);
                    Circle(LTk(f * 46f, y), 4.5f * sc, LTkCol(LTkCleat), 12);
                    Circle(LTk(f * 46f, y), 1.8f * sc, LTkCol(LTkDark), 8);
                }
            }
            // hull: rim, plate, lit top (the bevel), engine deck and grille, glacis welds
            LTkPoly(LTkHullXY, 0f, 0f, 0f, LTkCol(LTkRim));
            LTkPoly(LTkHullXY, 2.5f, 0f, 0f, LTkCol(LTkHull));
            LTkPoly(LTkHullXY, 7f, -1f, -1.5f, LTkCol(LTkTop));
            LTkBox(-36f, 0f, 9f, 18f, LTkCol(LTkDeck));
            for (int i = 0; i < 5; i++)
                LTkBox(-43f + i * 3.6f, 0f, 0.7f, 15f, LTkCol(LTkDark));
            Line(LTk(36f, -22f), LTk(36f, 22f), 1.2f * sc, LTkCol(LTkRim));
            Line(LTk(39f, -19f), LTk(39f, 19f), 0.8f * sc, LTkCol(LTkRim));
            for (int e = -1; e <= 1; e += 2)  // rear exhausts, front headlights
            {
                Circle(LTk(-46f, e * 15f), 3.6f * sc, LTkCol(LTkDark), 10);
                Circle(LTk(-46f, e * 15f), 2f * sc, TankA(alpha, new Rgba(0.08f, 0.07f, 0.06f)), 8);
                Circle(LTk(44f, e * 20f), 3f * sc, LTkCol(LTkRim), 10);
                Circle(LTk(44f, e * 20f), 2f * sc, TankA(alpha, LTkLight), 8);
                if (fxOn)
                    GlowDisc(LTk(50f, e * 20f), 9f * sc, LTkLight, 0.35f * alpha);
            }
            LTkBox(-14f, -23.5f, 10f, 3f, LTkCol(LTkDeck));  // toolboxes on the fenders, a tow cable
            LTkBox(10f, 23.5f, 12f, 3f, LTkCol(LTkDeck));
            Line(LTk(-24f, 23.5f), LTk(-6f, 23.5f), 1.6f * sc, LTkCol(LTkDark));
            // the turret, on your aim, kicked back by the shot
            V2.Axes(p.Aim, out LtkFw, out LtkSide);
            LtkFw *= sc;
            LtkSide *= sc;
            LtkAt = at - LtkFw * (kick * 2f);
            float back = kick * 9f;
            LTkBox(44f - back, 0f, 22f, 4.8f, LTkCol(LTkRim));  // barrel, fume extractor, slotted muzzle brake
            LTkBox(44f - back, -0.5f, 21.5f, 3.6f, LTkCol(LTkBarrel));
            LTkBox(44f - back, -1.6f, 21.5f, 1f, LTkCol(LTkTurretTop));
            LTkBox(47f - back, 0f, 5f, 6.2f, LTkCol(LTkRim));
            LTkBox(47f - back, -0.4f, 4.4f, 5.2f, LTkCol(LTkBarrel));
            LTkBox(68f - back, 0f, 5f, 7.5f, LTkCol(LTkRim));
            LTkBox(68f - back, -0.4f, 4.4f, 6.6f, LTkCol(LTkBarrel));
            LTkBox(68f - back, 0f, 0.9f, 6.8f, LTkCol(LTkDark));
            LTkBox(22f, 0f, 5f, 10f, LTkCol(LTkRim));  // the mantlet
            LTkBox(22f, -0.5f, 4f, 8.5f, LTkCol(LTkBarrel));
            LTkPoly(LTkTurretXY, 0f, 0f, 0f, LTkCol(LTkRim));
            LTkPoly(LTkTurretXY, 2.2f, 0f, 0f, LTkCol(LTkTurret));
            LTkPoly(LTkTurretXY, 6f, -1.5f, -1.5f, LTkCol(LTkTurretTop));
            Circle(LTk(-7f, 9f), 8.5f * sc, LTkCol(LTkRim), 18);  // the cupola and its hatch
            Circle(LTk(-7f, 9f), 7f * sc, LTkCol(LTkTurret), 18);
            Circle(LTk(-8f, 8f), 4.6f * sc, LTkCol(LTkHull), 14);
            Line(LTk(-11f, 8f), LTk(-5f, 8f), 1f * sc, LTkCol(LTkRim));
            LTkBox(-8f, -9f, 4.5f, 4.5f, LTkCol(LTkRim));  // the loader's hatch, the periscope
            LTkBox(-8f, -9f, 3.6f, 3.6f, LTkCol(LTkHull));
            LTkBox(6f, 9f, 1.5f, 3f, LTkCol(LTkDark));
            float sway = Mathf.Sin(t * 3f) * 2.5f * (0.3f + v.Rev);  // the antenna, swaying
            Circle(LTk(-18f, -15f), 1.8f * sc, LTkCol(LTkDark), 8);
            Line(LTk(-18f, -15f), LTk(-46f, -17f + sway), 0.8f * sc, LTkCol(LTkDark));
            LTkStarAt(6f, -10f, 4.6f * sc, LTkCol(LTkStar));
            if (kick > 0.5f && fxOn)  // the muzzle flash: a glow, a forward spike and two side jets
            {
                float f = (kick - 0.5f) * 2f;
                V2 m = LTk(76f - back, 0f);
                GlowDisc(m, 30f * f + 8f, TankFlash, 0.9f * f * alpha);
                SetColor(TankFlash.WithAlpha(f * alpha));
                Tri(m + LtkSide * 6f * f, m - LtkSide * 6f * f, m + LtkFw * 22f * f);
                Tri(m, m + LtkSide * 14f * f + LtkFw * 4f, m + LtkSide * 4f * f);
                Tri(m, m - LtkSide * 14f * f + LtkFw * 4f, m - LtkSide * 4f * f);
                Circle(m, 9f * f, Rgba.White.WithAlpha(f * alpha), 12);
            }
        }

        /// A new shell just left this player's barrel: a shake (hard for your own), smoke rolling off the muzzle, sparks
        /// spraying forward and a dust ring kicked up under the hull.
        void TankShotFeel(Player p, TankVis v)
        {
            Bullet newest = null;
            foreach (var b in game.Bullets.Values)
                if (b.Kind == Defs.TankShell && b.Owner == p.Id && b.Life0 - b.Life < 0.15f && (newest == null || b.Id > newest.Id))
                    newest = b;
            if (newest == null || newest.Id == v.ShotId)
                return;
            v.ShotId = newest.Id;
            var me = game.Me;
            if (p == me)
            {
                Shake(0.5f);
                Hold(0.03f);
            }
            else if (me != null && me.Pos.DistanceTo(p.Disp) < 700f)
                Shake(0.15f);
            if (!fxOn)
                return;
            V2 aim = V2.FromAngle(p.Aim), side = new V2(-aim.Y, aim.X), m = p.Disp + aim * 76f;
            for (int i = 0; i < 10; i++)  // muzzle smoke, rolling out forward and to the sides
            {
                float life = Rnd(0.5f, 1f), sd = Rnd(-1f, 1f);
                AddPart(new Part { Kind = PDust, Pos = m + side * (sd * 8f), Vel = aim * Rnd(40f, 160f) + side * (sd * Rnd(40f, 110f)),
                    Life = life, Max = life, Size = Rnd(8f, 14f), Col = new Rgba(0.62f, 0.6f, 0.56f) });
            }
            for (int i = 0; i < 12; i++)
            {
                V2 d = V2.FromAngle(p.Aim + Rnd(-0.45f, 0.45f));
                AddPart(new Part { Kind = PSpark, Pos = m, Vel = d * Rnd(250f, 560f), Life = Rnd(0.15f, 0.3f), Max = 0.3f, Size = 2f, Col = TankFlash });
            }
            Ring(p.Disp, 70f, 0.35f, new Rgba(0.75f, 0.7f, 0.58f, 0.5f));
        }

        /// The tank hitting the ground: a big shake, a dust cloud, rubble and sparks flung out, a scorch under it.
        void TankLanded(Player p, TankVis v)
        {
            var me = game.Me;
            if (me != null && me.Pos.DistanceTo(p.Disp) < 900f)
                Shake(p == me ? 0.75f : 0.35f);
            if (!fxOn)
                return;
            for (int i = 0; i < 22; i++)
            {
                V2 d = V2.FromAngle(Rnd(0f, MathX.Tau));
                float life = Rnd(0.7f, 1.4f);
                AddPart(new Part { Kind = PDust, Pos = p.Disp + d * Rnd(30f, 55f), Vel = d * Rnd(60f, 180f), Life = life, Max = life, Size = Rnd(10f, 18f), Col = new Rgba(0.6f, 0.56f, 0.46f) });
            }
            for (int i = 0; i < 12; i++)
            {
                V2 d = V2.FromAngle(Rnd(0f, MathX.Tau));
                AddPart(new Part { Kind = PTumble, Pos = p.Disp + d * 40f, Vel = d * Rnd(120f, 260f), Rot = Rnd(0f, MathX.Tau), Spin = Rnd(-14f, 14f), Life = Rnd(0.6f, 1f), Max = 1f, Size = Rnd(2f, 3.5f), Col = new Rgba(0.35f, 0.33f, 0.28f) });
            }
            Sparks(p.Disp, TankFlash, 18, 380f, 0.35f, 2f);
            Ring(p.Disp, 160f, 0.5f, new Rgba(0.85f, 0.8f, 0.66f, 0.7f));
            Scorch(p.Disp, 70f);
        }

        /// A Literal Tank's shell bursting (or its wreck): the Boom Combat.cs and LiteralTank.cs send in Game.TankFire.
        bool IsTankBoom(Effect fx) => fxOn && fx.Kind == FxKind.Boom && SameRgb(fx.Color, Game.TankFire);

        /// The blast over its 0.7 s: a white-hot fireball that swells and cools, a hard shockwave racing past the blast's
        /// reach, a second slower orange ring, and a ring of flame licks round the edge.
        void DrawTankBlast(Effect fx, float f)
        {
            float t = f * Mathf.Max(0.01f, fx.Dur), R = fx.Radius;
            if (t < 0.25f)
            {
                float q = 1f - t / 0.25f, r = R * (0.55f + 0.45f * GlEaseOut(1f - q));
                FanGradient(fx.Pos, r, new Rgba(1f, 0.78f, 0.4f, 0.8f * q), new Rgba(1f, 0.45f, 0.15f, 0f), 32);
                FanGradient(fx.Pos, r * 0.45f, new Rgba(1f, 1f, 0.95f, q), new Rgba(1f, 0.8f, 0.45f, 0.7f * q), 20);
            }
            if (t < 0.4f)
                Arc(fx.Pos, R * 1.4f * GlEaseOut(t / 0.4f) + 1f, 6f * (1f - t / 0.4f) + 0.5f, new Rgba(1f, 0.92f, 0.75f, 1f - t / 0.4f), 48);
            if (t < 0.22f)
            {
                float q = 1f - t / 0.22f;
                for (int i = 0; i < 12; i++)  // flame licks at the edge
                {
                    float a = i / 12f * MathX.Tau + fx.Pos.X * 0.01f;
                    V2 d = V2.FromAngle(a), sd = new V2(-d.Y, d.X);
                    V2 b0 = fx.Pos + d * (R * 0.55f * GlEaseOut(1f - q));
                    SetColor(new Rgba(1f, 0.7f, 0.3f, 0.85f * q));
                    Tri(b0 + sd * 7f, b0 - sd * 7f, b0 + d * (R * 0.45f * q + 10f));
                    SetColor(new Rgba(1f, 0.95f, 0.75f, 0.9f * q));
                    Tri(b0 + sd * 3f, b0 - sd * 3f, b0 + d * (R * 0.3f * q + 6f));
                }
            }
            float q2 = 1f - f;
            Arc(fx.Pos, R * GlEaseOut(f) + 1f, 3f * q2 + 0.5f, new Rgba(1f, 0.55f, 0.2f, q2), 44);
            Circle(fx.Pos, R * 0.35f * q2, new Rgba(0.55f, 0.2f, 0.1f, 0.35f * q2), 20);
        }

        /// What the blast leaves (once, from Juice's new-effects pass): fireballs, a smoke column, sparks, debris, a
        /// scorch, and a big shake near you.
        void TankBlastParts(Effect fx)
        {
            V2 c = fx.Pos;
            float R = fx.Radius;
            for (int i = 0; i < 12; i++)
            {
                V2 d = V2.FromAngle(Rnd(0f, MathX.Tau));
                float life = Rnd(0.4f, 0.75f);
                AddPart(new Part { Kind = PGlFire, Pos = c + d * Rnd(0f, R * 0.3f), Vel = d * Rnd(20f, 110f) + new V2(0f, -15f), Life = life, Max = life, Size = Rnd(14f, 24f) * R / 90f });
            }
            for (int i = 0; i < 16; i++)
            {
                V2 d = V2.FromAngle(Rnd(0f, MathX.Tau));
                float life = Rnd(1.2f, 2.2f);
                AddPart(new Part { Kind = PDust, Pos = c + d * Rnd(0f, R * 0.4f), Vel = d * Rnd(15f, 70f) + new V2(0f, -22f), Life = life, Max = life, Size = Rnd(12f, 20f), Col = new Rgba(0.2f, 0.19f, 0.18f) });
            }
            Sparks(c, new Rgba(1f, 0.8f, 0.5f), 34, 620f, 0.45f, 2.2f);
            for (int i = 0; i < 14; i++)
            {
                V2 d = V2.FromAngle(Rnd(0f, MathX.Tau));
                AddPart(new Part { Kind = PTumble, Pos = c, Vel = d * Rnd(90f, 240f), Rot = Rnd(0f, MathX.Tau), Spin = Rnd(-14f, 14f), Life = Rnd(0.9f, 1.4f), Max = 1.4f, Size = Rnd(1.8f, 3f), Col = i % 3 == 0 ? new Rgba(0.47f, 0.42f, 0.34f) : new Rgba(0.27f, 0.26f, 0.23f) });
            }
            for (int i = 0; i < 16; i++)
            {
                V2 d = V2.FromAngle(Rnd(0f, MathX.Tau));
                float life = Rnd(0.8f, 1.6f);
                AddPart(new Part { Kind = PSpark, Pos = c, Vel = d * Rnd(30f, 140f) + new V2(0f, -30f), Life = life, Max = life, Size = Rnd(1f, 1.8f), Col = new Rgba(1f, 0.63f, 0.27f) });
            }
            Scorch(c, R * 0.7f);
            var me = game.Me;
            if (me != null && me.Pos.DistanceTo(c) < 900f)
            {
                Shake(me.Pos.DistanceTo(c) < 450f ? 0.55f : 0.3f);
                Hold(0.035f);
            }
        }

        /// The armour bar over the health bar, with the time left as a hairline under it.
        /// `lineAlpha`: the time line's own opacity, as it stays up while the bar is hidden (HealthBars.cs `HurtBarShown`).
        void DrawTankBar(Player p, float lineAlpha)
        {
            if (!Game.TankOn(p) || p.TankMax <= 0f)
                return;
            float frac = Mathf.Clamp01(p.TankArmor / p.TankMax);
            float w = 56f, h = 5f;
            V2 at = p.Disp + new V2(-w / 2f, OverheadRow(h + 3f));  // (and the time under it: OverheadStack.cs)
            FillRect(at.X - 1f, at.Y - 1f, w + 2f, h + 2f, new Rgba(0f, 0f, 0f, 0.65f));
            FillRect(at.X, at.Y, w * frac, h, TankBarFill);
            FillRect(at.X, at.Y, w * frac, 1f, new Rgba(1f, 1f, 1f, 0.5f));
            float bar = glAlpha;
            glAlpha = lineAlpha;
            float left = Mathf.Clamp01(p.TankT / Game.TankTime);
            FillRect(at.X, at.Y + h + 1f, w * left, 2f, (p.TankT < 3f ? TankWarn : Game.TankFire).WithAlpha(0.85f));
            glAlpha = bar;
        }

        /// A shell (Defs.TankShell): a fat brass round with a white-hot nose, a pulsing orange glow, a heat haze and a long
        /// grey smoke trail with a hot core.
        void DrawTankShell(Bullet b, float t)
        {
            var c = Defs.BulletColor(Defs.TankShell);
            V2 dir = b.Vel.IsZero ? V2.FromAngle(0f) : b.Vel.Normalized();
            V2 side = new V2(-dir.Y, dir.X);
            if (fxOn)
            {
                TaperTrail(b, 14, 11f, new Rgba(0.7f, 0.69f, 0.66f), 0.4f);
                TaperTrail(b, 6, 5f, c, 0.85f);
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 40f + b.Id);
                GlowDisc(b.Pos, 26f + 6f * pulse, c, 0.55f + 0.2f * pulse);
                GlowDisc(b.Pos + dir * 6f, 12f, new Rgba(1f, 0.95f, 0.8f), 0.7f);
            }
            TankBox(b.Pos, dir, side, 11f, 5.5f, new Rgba(0.55f, 0.36f, 0.14f));
            TankBox(b.Pos, dir, side, 10f, 4.5f, new Rgba(1f, 0.82f, 0.48f));
            TankBox(b.Pos - dir * 3f, dir, side, 1.2f, 5f, new Rgba(0.7f, 0.45f, 0.18f));  // the driving band
            TankBox(b.Pos - dir * 11f, dir, side, 3f, 4f, c);
            Circle(b.Pos + dir * 9f, 4.5f, new Rgba(1f, 0.97f, 0.85f), 10);
        }
    }
}
