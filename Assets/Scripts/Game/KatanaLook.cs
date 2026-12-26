using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Katana (Core/Katana.cs, Docs/KatanaCombo.md): moon steel for the quick slashes and the dash, rose for the big moves. In the 3D
    /// view the body, the blade and its trail are Views/Models/KatanaMoves.cs; from above it is drawn here:
    ///   - The katana itself, in both hands: a curved blade with a white edge and a temper line, a gold habaki and tsuba, a
    ///     dark wrapped grip, held low and trailing, following each step (the dash's line, a sweep's head) and stabbed into
    ///     the ground for the Momentum Burst.
    ///   - The dash (FxKind.KatanaDash): a spear of light from where it began, afterimages along it.
    ///   - Each quick slash and Engetsu's spin (KatanaSweep): a crescent thick at the blade, eaten from its tail, with a white edge.
    /// In both views:
    ///   - Every enemy cut (KatanaCut): a white line across it, sparks; if it died, its two halves slide apart in its own colour
    ///     and shape.
    ///   - The Momentum Burst (KatanaBurst): rings out to its reach, a flash of light, the ground glitching round the blade (GroundGlitchLook.cs).
    ///   - Caltrops (Defs.Caltrop): small three-spiked stars with a rose glint, arcing out when thrown.
    ///   - The combo pips over the swordsman: five ticks, a ring for Engetsu and a diamond for the Burst; the next step white.
    /// Lights go in the additive pass (DrawKatanaGlow, from Juice.cs); solid things in the world pass.
    public partial class ArenaApp
    {
        static readonly Rgba KatanaBladeSteel = new Rgba(0.87f, 0.91f, 0.96f), KatanaBack = new Rgba(0.55f, 0.6f, 0.68f), KatanaGoldC = new Rgba(0.91f, 0.76f, 0.48f);
        static readonly Rgba KatanaWrap = new Rgba(0.13f, 0.1f, 0.14f), KatanaWrapTie = new Rgba(1f, 0.44f, 0.57f);
        readonly Dictionary<int, float> katanaBladeAng = new Dictionary<int, float>();

        static V2 Vector2Lerp(V2 a, V2 b, float t) => a + (b - a) * t;  // (JuggernautLook.cs uses it too)

        // --- The katana, in hand ---------------------------------------------------------------------------------------

        /// Where this swordsman's blade points now: along a dash, at a sweep's head, planted for the Burst, or
        /// easing back to its guard. `len` is how far it reaches.
        bool KatanaBladeNow(Player p, out float ang, out float len, out bool lit, out bool planted)
        {
            planted = false;
            lit = false;
            len = 40f;
            float rest = p.Aim + 2.35f, target = rest, ease = 14f;
            foreach (var fx in game.Effects)
            {
                switch (fx.Kind)
                {
                    case FxKind.KatanaDash:
                        if ((int)fx.Radius == p.Id && fx.T < Game.KatanaDashTime + 0.06f && fx.Pos.DistanceTo(fx.Pos2) > 1f)
                        {
                            target = (fx.Pos2 - fx.Pos).Angle;
                            ease = 60f; lit = true; len = 46f;
                        }
                        break;
                    case FxKind.KatanaSweep:
                        if ((int)(fx.Radius / 1000f) == p.Id && fx.T < fx.Dur + 0.05f)
                        {
                            float k = EaseOut3(Mathf.Clamp01(fx.T / fx.Dur));
                            target = fx.Pos2.X + fx.Pos2.Y * k;
                            ease = 80f; lit = true; len = 46f;
                        }
                        break;
                    case FxKind.KatanaBurst:
                        if ((int)fx.Pos2.X == p.Id && fx.T < Game.KatanaPlant + 0.1f)
                            planted = true;
                        break;
                }
            }
            float cur;
            if (!katanaBladeAng.TryGetValue(p.Id, out cur))
                cur = rest;
            cur += (MathX.WrapPi(target - cur)) * Mathf.Min(1f, Time.deltaTime * ease);
            katanaBladeAng[p.Id] = cur;
            ang = cur;
            return true;
        }

        /// The Katana in hand, in place of the model's own blade (CharacterModels.cs leaves its arms out).
        void DrawKatanaIdle(Player p, float t)
        {
            if (p.Weapon.Id != WeaponId.Katana || !fxOn || p.Downed)
                return;
            float ang, len;
            bool lit, planted;
            var col = Game.KatanaStepCol(p.KatanaStep);
            if (KtSword(p, col))
                return;  // (the 3D view: Views/Models/KatanaMoves.cs)
            KatanaBladeNow(p, out ang, out len, out lit, out planted);
            if (planted)
            {
                // Stabbed into the ground in front of you: the blade seen from above, short, and a crack at its point.
                V2 at = p.Disp + V2.FromAngle(p.Aim) * 8f;
                DrawKatanaArms(p, at - V2.FromAngle(p.Aim) * 2f, p.Aim);
                DrawKatanaModel(at - V2.FromAngle(p.Aim) * 10f, p.Aim, 18f, col, true, 0f);
                Circle(at + V2.FromAngle(p.Aim) * 12f, 3f, Rgba.White, 10);
                return;
            }
            V2 dir = V2.FromAngle(ang);
            V2 grip = p.Disp + dir * 4f;
            DrawKatanaArms(p, grip + dir * 8f, ang);
            DrawKatanaModel(grip, ang, len, col, lit, 0.4f);
        }

        /// Both arms from the shoulders to the grip, the lead hand ahead of the rear one.
        V2 katanaFrom;  // whose arms were drawn last: where the player is

        void DrawKatanaArms(Player p, V2 hand, float ang)
        {
            V2 o = p.Disp, side = V2.FromAngle(p.Aim).Orthogonal();
            V2 dir = V2.FromAngle(ang);
            Rgba arm = ArmColor(p.Id);
            katanaFrom = o;
            if (WpPose(o, 1f, "Katana", p))
            {
                WpArms(hand, hand - dir * 7f, dir);
                WpDone();
                return;
            }
            DrawMeleeArms(o, side, hand, hand - dir * 7f, arm, 1f);
            DrawMeleeGloves(hand, hand - dir * 7f, new Rgba(0.04f, 0.04f, 0.06f), new Rgba(0.16f, 0.17f, 0.22f));
        }

        /// The katana: kashira, a wrapped grip with its rose ties, the tsuba, a gold habaki, and a curved blade (sori) with its
        /// back in shadow, a white cutting edge, a soft temper line and a sharp kissaki. `bend` curves it toward one side; `lit`
        /// lays the move's light along the edge.
        void DrawKatanaModel(V2 o, float ang, float len, Rgba col, bool lit, float bend)
        {
            V2.Axes(ang, out V2 dir, out V2 side);
            if (WpPose(katanaFrom, 1f, "Katana"))  // (the 3D view: Views/Models/WeaponBlender.cs)
            {
                float blade = Mathf.Max(13f, len + 1f);
                WpAdd("Katana", o, dir);
                wpHot = lit ? col.Mix(Rgba.White, 0.3f).WithAlpha(1f) : default(Rgba);
                WpAdd("KatanaBlade", o + dir * 12.5f, dir, 1f, blade / 100f);
                WpDone();
                if (lit)
                    SoftLine(o + dir * 12.5f, o + dir * (12.5f + blade), 8f, col.WithAlpha(0.3f));
                return;
            }
            // Grip: 14 px, dark, with diamond ties.
            V2 g0 = o - dir * 6f, g1 = o + dir * 8f;
            Line(g0, g1, 5f, KatanaWrap);
            for (int i = 0; i < 4; i++)
            {
                V2 c = Vector2Lerp(g0, g1, (i + 0.5f) / 4f);
                SetColor(KatanaWrapTie);
                Quad(c + dir * 1.6f, c + side * 1.6f, c - dir * 1.6f, c - side * 1.6f);
            }
            Circle(g0 - dir * 1f, 2.4f, KatanaGoldC, 8);
            // Tsuba: a dark guard with a gold rim; habaki: a gold collar.
            Line(g1 - side * 5.5f, g1 + side * 5.5f, 3.6f, KatanaGoldC);
            Line(g1 - side * 4.2f, g1 + side * 4.2f, 1.8f, new Rgba(0.12f, 0.1f, 0.08f));
            SetColor(KatanaGoldC);
            Quad(g1 + dir * 1.5f + side * 1.8f, g1 + dir * 4.5f + side * 1.6f, g1 + dir * 4.5f - side * 1.6f, g1 + dir * 1.5f - side * 1.8f);
            // Blade: from the habaki to the point, curved by `bend`.
            const int n = 9;
            float bl = Mathf.Max(8f, len - 4f);
            V2 b0 = g1 + dir * 4.5f;
            var spine = new V2[n + 1];
            var edgeP = new V2[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float u = (float)i / n, sori = bend * 4.5f * u * u, w = Mathf.Lerp(3.3f, 2.2f, u);
                V2 c = b0 + dir * (bl * u) + side * sori;
                if (i == n)
                    w = 0f;
                spine[i] = c - side * (w * 0.5f);
                edgeP[i] = c + side * (w * 0.5f);
            }
            V2 tip = b0 + dir * (bl + 5f) + side * (bend * 4.5f);
            for (int i = 0; i < n; i++)
            {
                SetColor(KatanaBladeSteel);
                Quad(spine[i], spine[i + 1], edgeP[i + 1], edgeP[i]);
                Line(spine[i], spine[i + 1], 1.1f, KatanaBack);  // the back in shadow
            }
            SetColor(KatanaBladeSteel);
            Tri(spine[n], edgeP[n], tip);  // kissaki
            for (int i = 0; i < n; i++)
                Line(edgeP[i], edgeP[i + 1], 1.1f, Rgba.White);  // the cutting edge
            Line(edgeP[n], tip, 1.1f, Rgba.White);
            for (int i = 1; i < n - 1; i++)  // the temper line, a soft wave just inside the edge
            {
                V2 a = Vector2Lerp(spine[i], edgeP[i], 0.62f + 0.12f * Mathf.Sin(i * 2.1f)), b = Vector2Lerp(spine[i + 1], edgeP[i + 1], 0.62f + 0.12f * Mathf.Sin((i + 1) * 2.1f));
                Line(a, b, 0.7f, new Rgba(0.75f, 0.86f, 1f, 0.8f));
            }
            if (lit)
                SoftLine(edgeP[0], tip, 8f, col.WithAlpha(0.45f));
        }

        // --- The combo pips --------------------------------------------------------------------------------------------

        /// Over the swordsman: five ticks, a ring (Engetsu) and a diamond (the Momentum Burst); the next step white, the ones done in their
        /// colour. At the ring, a parry starts the ticks again.
        void DrawKatanaHud(Player p, float t)
        {
            if (p.Downed)
                return;
            for (int i = 0; i < Game.KatanaSteps; i++)
            {
                bool big = i >= Game.KatanaSlashes;
                var m = new V2(p.Disp.X - 27f + i * 7f + (big ? 5f + 5f * (i - Game.KatanaMoon) : 0f), p.Disp.Y - p.Def.BodyR - 24f);
                Rgba fill = i == p.KatanaNext ? Rgba.White : i < p.KatanaNext ? Game.KatanaStepCol(i) : new Rgba(0.51f, 0.55f, 0.65f, 0.4f);
                SetColor(fill);
                if (!big)
                    Quad(m + new V2(-1.2f, -4f), m + new V2(1.2f, -4f), m + new V2(1.2f, 4f), m + new V2(-1.2f, 4f));
                else if (i == Game.KatanaMoon)
                    Arc(m, 3.6f, 1.8f, fill, 14);
                else
                    Quad(m + new V2(0f, -5f), m + new V2(5f, 0f), m + new V2(0f, 5f), m + new V2(-5f, 0f));
            }
        }

        // --- The world pass ------------------------------------------------------------------------------------------------

        /// The dash's afterimages (the world pass, from above): rings fading behind the head.
        void DrawKatanaDashFx(Effect fx)
        {
            float dur = Game.KatanaDashTime, age = fx.T, head = EaseOut3(Mathf.Clamp01(age / dur));
            if (age > 0.3f || Ef3D)
                return;
            for (int i = 1; i <= 4; i++)
            {
                float u = head - i * 0.2f;
                if (u < 0f)
                    continue;
                float a = 0.45f * (1f - age / 0.3f) * (1f - i * 0.18f);
                V2 c = Vector2Lerp(fx.Pos, fx.Pos2, u);
                Circle(c, 13f, fx.Color.WithAlpha(a * 0.25f), 16);
                Arc(c, 13f, 1.4f, fx.Color.WithAlpha(a), 18);
            }
        }

        /// One enemy cut (the world pass): if it died, its two halves sliding apart in its own colour and shape.
        void DrawKatanaCutFx(Effect fx)
        {
            if (fx.Color.A < 0.75f)
                return;
            float age = fx.T, q = Mathf.Clamp01(age / fx.Dur);
            int sides = Mathf.Max(3, Mathf.RoundToInt(fx.Pos2.Length));
            V2 dir = fx.Pos2.Normalized(), n = dir.Orthogonal();
            float off = 80f * (1f - Mathf.Pow(0.05f, age)) / 3f, alpha = Mathf.Clamp01((1f - q) * 1.6f);
            var col = fx.Color.WithAlpha(1f);
            for (int s = -1; s <= 1; s += 2)
            {
                float spin = s * (1.2f + 1.4f * Hash01(fx.Pos.X * 0.13f + s)) * (1f - Mathf.Pow(0.05f, age)) / 3f;
                V2 c = fx.Pos + n * (off * s) + dir * (14f * age);
                bool card = EfCard(c, 20f + 10f * q * s);  // (3D: facing you, one up, one down)
                KatanaHalfPoly(c, fx.Radius, sides, dir.Angle + spin, s, col, alpha);
                EfCardEnd(card);
            }
        }

        /// Half an enemy polygon (the game's Polygon: darkened fill, a 2.5 px outline), cut along `cutAng` through its middle,
        /// the side `s` keeps, with the cut edge white.
        readonly List<V2> katanaPolyPts = new List<V2>();  // (KatanaHalfPoly's scratch)

        void KatanaHalfPoly(V2 c, float r, int sides, float cutAng, int s, Rgba col, float alpha)
        {
            V2 d = V2.FromAngle(cutAng), nrm = d.Orthogonal() * s;
            var pts = katanaPolyPts;
            pts.Clear();
            var poly = new V2[sides];
            for (int i = 0; i < sides; i++)
                poly[i] = c + V2.FromAngle(cutAng * 0.5f + MathX.Tau * i / sides) * r;
            for (int i = 0; i < sides; i++)
            {
                V2 a = poly[i], b = poly[(i + 1) % sides];
                float da = Vector2DotK(a - c, nrm), db = Vector2DotK(b - c, nrm);
                if (da >= 0f)
                    pts.Add(a);
                if (da >= 0f != db >= 0f)
                    pts.Add(a + (b - a) * (da / (da - db)));
            }
            if (pts.Count < 3)
                return;
            SetColor(col.Darkened(0.45f).WithAlpha(alpha));
            for (int i = 1; i < pts.Count - 1; i++)
                Tri(pts[0], pts[i], pts[i + 1]);
            for (int i = 0; i < pts.Count; i++)
                Line(pts[i], pts[(i + 1) % pts.Count], 2.5f, col.WithAlpha(alpha));
            Line(c - d * r, c + d * r, 2f, Rgba.White.WithAlpha(0.9f * alpha));
        }

        static float Vector2DotK(V2 a, V2 b) => a.X * b.X + a.Y * b.Y;

        /// A caltrop: three spikes and a rose glint; a thrown one arcs up and down on the way out.
        void DrawCaltrop(Bullet b, float t)
        {
            bool thrown = !b.Vel.IsZero;
            float h = thrown ? Mathf.Sin(Mathf.Clamp01((b.Life0 - b.Life) / Game.KatanaToss) * MathX.Pi) * 16f : 0f, rot = thrown ? t * 14f + b.Id : b.Id * 1.7f;
            V2 at = b.Pos + new V2(0f, -h);
            if (h > 0.5f)
                Circle(b.Pos, 3.5f, new Rgba(0f, 0f, 0f, 0.3f), 8);
            if (ShotFlies("Caltrop", b, ThrownFile))  // (the 3D view: Views/Models/ShotModels.cs; it lies on three of its spikes)
            {
                shotZ = 2f + h;
                ShotPart("Caltrop", b, b.Pos, rot, 1.1f, 0f, thrown ? rot * 0.7f : 0f);
                return;
            }
            for (int k = 0; k < 3; k++)
                Line(at, at + V2.FromAngle(rot + k * MathX.Tau / 3f) * 4.5f, 1.8f, new Rgba(0.81f, 0.84f, 0.9f));
            Circle(at, 1.6f, Game.KatanaRose.WithAlpha(0.9f), 8);
        }

        // --- The light pass (additive) -------------------------------------------------------------------------------------

        /// The lights: the dash's spear and the sweeps' crescents (from above), the cuts' lines and sparks, the Burst's rings and flash.
        void DrawKatanaGlow()
        {
            KtTrails(true);
            foreach (var fx in game.Effects)
            {
                if (Ef3D && (fx.Kind == FxKind.KatanaDash || fx.Kind == FxKind.KatanaSweep))
                    continue;  // (the blade's own path instead: KatanaMoves.cs)
                switch (fx.Kind)
                {
                    case FxKind.KatanaDash:
                        KatanaSpearGlow(fx.Pos, fx.Pos2, fx.T, Game.KatanaDashTime, fx.Dur, fx.Color, 11f);
                        break;
                    case FxKind.KatanaSweep:
                    {
                        int owner = (int)(fx.Radius / 1000f);
                        float reach = fx.Radius - owner * 1000f;
                        Player p;
                        V2 c = game.Players.TryGetValue(owner, out p) ? p.Disp : fx.Pos;
                        float life = fx.Dur + 0.2f, T = fx.T;
                        if (T > life)
                            break;
                        float hf = EaseOut3(Mathf.Clamp01(T / fx.Dur)), tf = EaseOut3(Mathf.Clamp01((T - fx.Dur * 0.45f) / (life - fx.Dur * 0.45f)));
                        float al = 1f - Mathf.Clamp01((T - fx.Dur) / (life - fx.Dur)) * 0.5f, arc = fx.Pos2.Y, a0 = fx.Pos2.X;
                        float w = reach * (Mathf.Abs(arc) > 6f ? 0.23f : 0.2f);
                        KatanaArcFill(c, reach, a0 + arc * tf, a0 + arc * hf, w * (1f - tf * 0.6f), al, fx.Color.WithAlpha(1f));
                        break;
                    }
                    case FxKind.KatanaCut:
                    {
                        float age = fx.T, life = fx.Color.A > 0.75f ? 0.3f : 0.22f;
                        if (age > 0.32f)
                            break;
                        V2 dir = fx.Pos2.Normalized();
                        bool died = fx.Color.A > 0.75f;
                        float a = Mathf.Clamp01(1f - age / life), L = fx.Radius * (died ? 6.5f : 2.8f) * (0.6f + 0.4f * EaseOut3(Mathf.Clamp01(age / 0.05f)));
                        if (a > 0f)
                        {
                            SoftLine(fx.Pos - dir * (L / 2f), fx.Pos + dir * (L / 2f), 10f * a + 2f, Game.KatanaRose.WithAlpha(0.6f * a));
                            Line(fx.Pos - dir * (L / 2f), fx.Pos + dir * (L / 2f), (died ? 3f : 2.4f) * a + 0.5f, Rgba.White.WithAlpha(a));
                        }
                        float sk = Mathf.Clamp01(1f - age / 0.3f);
                        for (int i = 0; i < (died ? 10 : 6); i++)  // sparks thrown along the cut
                        {
                            float side = (i & 1) == 0 ? 1f : -1f, an = dir.Angle + (side < 0f ? MathX.Pi : 0f) + (Hash01(fx.Pos.X + i * 3.7f) - 0.5f) * 1.1f;
                            float d = (140f + 280f * Hash01(fx.Pos.Y + i * 1.9f)) * (1f - Mathf.Pow(0.02f, age)) / 3.9f;
                            V2 at = fx.Pos + V2.FromAngle(an) * d;
                            if (sk > 0f)
                                Line(at, at - V2.FromAngle(an) * (10f * sk), 1.6f, ((i % 2) == 0 ? Rgba.White : Game.KatanaRose).WithAlpha(sk));
                        }
                        if (died && age < 0.3f)
                        {
                            float k = age / 0.3f;
                            Arc(fx.Pos, fx.Radius * (1f + 2f * EaseOut3(k)), 2f * (1f - k) + 0.5f, fx.Color.WithAlpha(1f - k), 20);
                            GlowDisc(fx.Pos, 46f, fx.Color.WithAlpha(1f), 0.7f * (1f - age / 0.25f));
                        }
                        break;
                    }
                    case FxKind.KatanaBurst:
                    {
                        float age = fx.T, R = fx.Radius;
                        if (age < 0.42f)
                        {
                            float k = EaseOut3(age / 0.42f);
                            Arc(fx.Pos, 16f + (R - 16f) * k, 5f * (1f - age / 0.42f) + 0.5f, fx.Color.WithAlpha(0.9f * (1f - age / 0.42f)), 48);
                        }
                        if (age < 0.3f)
                        {
                            float k = EaseOut3(age / 0.3f);
                            Arc(fx.Pos, 10f + (R * 0.6f - 10f) * k, 2.5f * (1f - age / 0.3f) + 0.5f, Rgba.White.WithAlpha(0.9f * (1f - age / 0.3f)), 40);
                            GlowDisc(fx.Pos, 90f, fx.Color.WithAlpha(1f), 0.7f * (1f - age / 0.3f));
                        }
                        break;
                    }
                }
            }
        }

        /// A spear of light from `a` toward `b`: its head runs out over `grow`, a soft glow, a tapered body and a
        /// white core, fading out by `life`.
        void KatanaSpearGlow(V2 a, V2 b, float T, float grow, float life, Rgba col, float w)
        {
            if (T > life)
                return;
            float hf = EaseOut3(Mathf.Clamp01(T / grow)), al = 1f - Mathf.Clamp01((T - grow) / Mathf.Max(0.01f, life - grow));
            V2 head = Vector2Lerp(a, b, hf), d = head - a;
            float L = d.Length;
            if (L < 1f || al <= 0f)
                return;
            V2 u = d / L, n = u.Orthogonal();
            col = col.WithAlpha(1f);
            SoftLine(a, head, w * 2.2f, col.WithAlpha(0.45f * al));
            SetColor(col.WithAlpha(0.5f * al));
            Tri(a, head + n * (w * 0.5f), head - n * (w * 0.5f));
            Tri(head + n * (w * 0.5f), head + u * 6f, head - n * (w * 0.5f));
            Line(a, head, 1.5f, Rgba.White.WithAlpha(0.95f * al));
        }

        /// A crescent from `tail` to `head` at radius `r`: thick (`w`) at the head, nothing at the tail, its outer edge white
        /// over the leading three quarters.
        void KatanaArcFill(V2 c, float r, float tail, float head, float w, float a, Rgba col)
        {
            float span = head - tail;
            if (Mathf.Abs(span) < 0.01f || a <= 0f)
                return;
            int n = Mathf.Max(10, Mathf.CeilToInt(Mathf.Abs(span) * 14f));
            SetColor(col.WithAlpha(0.55f * a));
            for (int i = 0; i < n; i++)
            {
                float t0 = (float)i / n, t1 = (float)(i + 1) / n;
                float q0 = tail + span * t0, q1 = tail + span * t1;
                float w0 = w * Mathf.Pow(t0, 1.4f), w1 = w * Mathf.Pow(t1, 1.4f);
                V2 o0 = c + V2.FromAngle(q0) * r, o1 = c + V2.FromAngle(q1) * r, i0 = c + V2.FromAngle(q0) * (r - w0), i1 = c + V2.FromAngle(q1) * (r - w1);
                Quad(o0, o1, i1, i0);
            }
            for (int i = n / 4; i < n; i++)
            {
                float q0 = tail + span * i / n, q1 = tail + span * (i + 1) / n;
                Line(c + V2.FromAngle(q0) * r, c + V2.FromAngle(q1) * r, 2f, Rgba.White.WithAlpha(0.95f * a));
            }
        }
    }
}
