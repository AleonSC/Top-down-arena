using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Fireball, the Waterball and the Earthball (Core/BallCharge.cs), drawn as in Docs/Mockups/fireball-rework.html:
    ///   the balls   sized by their charge (Bullet.Radius): a fireball's glow, flame tongues trailing behind and a white-hot
    ///               core, a ring of fire with orbiting embers when full; a water ball that wobbles and stretches as it rolls, with a highlight,
    ///               swirling streaks and, from half charge, caustics; a lump of rock (its shape from its id) with cracks
    ///               that glow molten as it charges. A swirling ball draws its sweep round you behind it.
    ///   charging    (DrawBallCharge) the ball growing at your staff tip, the embers, droplets or pebbles spiralling into it,
    ///               a ring tightening on it; at full a white flash, a steady ring and a turning gold dashed ring; your
    ///               charge filling round your feet.
    ///   the end     (FxKind.BallBurst) a burst, a splash or a crumble of rubble, a ring and sparks; small for a ball that
    ///               only burns out.
    ///   the ring    (ZoneKind.RingOfFire) the Fireball Swirl's ring of fire, flames licking up off it, dying down.
    public partial class ArenaApp
    {
        static readonly Rgba FbCore = new Rgba(1f, 0.98f, 0.9f), FbHot = new Rgba(1f, 0.89f, 0.48f), FbMid = new Rgba(1f, 0.59f, 0.18f), FbEdge = new Rgba(1f, 0.27f, 0.08f);
        static readonly Rgba WbLight = new Rgba(0.95f, 0.99f, 1f), WbDeep = new Rgba(0.18f, 0.55f, 0.94f), WbRim = new Rgba(0.09f, 0.27f, 0.69f);
        static readonly Rgba EbLit = new Rgba(0.85f, 0.7f, 0.48f), EbMid = new Rgba(0.55f, 0.38f, 0.22f), EbDark = new Rgba(0.29f, 0.19f, 0.09f), EbLine = new Rgba(0.18f, 0.11f, 0.05f), EbSeam = new Rgba(1f, 0.6f, 0.24f);

        /// A disc shading from `inner` at `at` (inside it) to `outer` at its rim.
        void GradDisc(V2 c, float r, Rgba inner, Rgba outer, int segs = 20) => GradEllipse(c, r, r, 0f, c, inner, outer, segs);

        /// An ellipse (radii rx along `rot`, ry across) shading from `inner` at `at` to `outer` at its rim.
        void GradEllipse(V2 c, float rx, float ry, float rot, V2 at, Rgba inner, Rgba outer, int segs = 20)
        {
            if (rx <= 0.2f || ry <= 0.2f)
                return;
            bool disc = ry > rx * 0.6f && RlDiscBegin(c), ball = ry > rx * 0.6f && EfDiscBegin(c, Mathf.Max(rx, ry), inner);  // (a shot or an effect in the 3D view: it faces the camera, Views/Models/ReliefShots.cs, EffectsAir.cs)
            V2 ax = V2.FromAngle(rot), ay = ax.Orthogonal();
            V2 prev = c + ax * rx;
            for (int i = 1; i <= segs; i++)
            {
                float a = MathX.Tau * i / segs;
                V2 next = c + ax * (Mathf.Cos(a) * rx) + ay * (Mathf.Sin(a) * ry);
                VTri(at, inner, prev, outer, next, outer);
                prev = next;
            }
            if (disc)
                rlDiscOn = false;
            EfCardEnd(ball);
        }

        // --- the balls ---

        /// A ball shot in flight (WorldShots.cs): by its kind, at its charge.
        void DrawBallShot(Bullet b, float t)
        {
            V2 dir = b.Vel.IsZero ? new V2(1f, 0f) : b.Vel.Normalized();
            if (b.Swirl)
                DrawSwirlSweep(b);
            if (b.Kind == Defs.EarthballShot && ShotFlies("OrbEarth", b))  // (the 3D view: Views/Models/ShotModels.cs)
            {
                ShotRolling("OrbEarth", b, b.Pos, dir.Angle, b.Radius / 6.6f, t * 5f * (b.Swirl ? 2.5f : 1f) + b.Id, "EarthCracks",
                    new Rgba(1f, 0.66f, 0.25f).Mix(Rgba.White, 0.5f * b.Charge).WithAlpha(0.4f + 0.6f * b.Charge));
                return;
            }
            if (b.Kind == Defs.FireballShot)
                DrawFireBall(b.Pos, b.Radius, b.Charge, t, dir, true, b.Id, FireballSoftness());
            else if (b.Kind == Defs.WaterballShot)
                DrawWaterBall(b.Pos, b.Radius, b.Charge, t, dir, true, b.Id);
            else
                DrawEarthBall(b.Pos, b.Radius, b.Charge, t, t * 5f * (b.Swirl ? 2.5f : 1f) + b.Id, true, b.Id);
        }

        /// The fireball: a glow, flame tongues streaming behind it (circling it while held), the core, and a corona when full.
        void DrawFireBall(V2 c, float r, float charge, float t, V2 dir, bool moving, int seed, float soft = 1f)
        {
            float R = r * (2.3f + 0.7f * charge);
            GradDisc(c, R, FbMid.WithAlpha(0.3f * soft), FbEdge.WithAlpha(0f), 18);
            V2 side = dir.Orthogonal();
            for (int i = 0; i < 7; i++)
            {
                float k = i / 7f, fl = Mathf.Sin(t * 23f + i * 1.7f + seed);
                V2 at;
                if (moving)
                    at = c - dir * (r * (0.2f + k * 1.5f)) + side * (Mathf.Sin(t * 17f + i + seed) * r * 0.14f);
                else
                    at = c + V2.FromAngle(t * 4f + i * 0.9f) * (r * 0.38f);
                float br = r * (0.95f - k * 0.5f) * (1f + 0.14f * fl);
                GradDisc(at, br, new Rgba(1f, 0.74f, 0.27f, 0.55f * soft), FbEdge.WithAlpha(0f), 14);
            }
            if (charge >= 0.99f)
                DrawFireCorona(c, r, t, seed);  // full: behind the core, so it grows out from under it
            GradDisc(c, r * 1.08f, FbMid.WithAlpha(0.95f), FbEdge.WithAlpha(0f), 20);
            GradDisc(c, r * 0.72f, FbHot, FbMid.WithAlpha(0.6f), 18);
            GradDisc(c, r * 0.36f, FbCore, FbHot.WithAlpha(0.8f), 14);
        }

        /// A full fireball's corona: a ring of fire turning round it, broken into flames, and three embers orbiting the
        /// other way with tails.
        void DrawFireCorona(V2 c, float r, float t, int seed)
        {
            for (int k = 0; k < 2; k++)
            {
                float rr = r * (1.35f + 0.25f * k), spin = (k == 0 ? 1.6f : -1.1f) * t;
                for (int i = 0; i < 5; i++)
                {
                    float a0 = spin + i * MathX.Tau / 5f, sweep = 0.75f + 0.25f * Mathf.Sin(t * 5f + i + k);
                    for (int j = 0; j < 6; j++)
                    {
                        float f = j / 6f;
                        Arc(c, rr, (3.5f - k) * (1f - f * 0.7f), new Rgba(1f, 0.75f - 0.35f * f, 0.25f, (0.85f - 0.25f * k) * (1f - f)), 3, a0 - sweep * (f + 1f / 6f), sweep / 6f);
                    }
                }
            }
            for (int i = 0; i < 3; i++)
            {
                float a = -t * 3.2f + i * MathX.Tau / 3f;
                V2 at = c + V2.FromAngle(a) * (r * 1.5f), tang = V2.FromAngle(a + MathX.Pi / 2f);
                FlameWisp(at, tang, r * 0.9f, r * 0.22f, -0.5f, new Rgba(1f, 0.9f, 0.55f, 0.9f), FbEdge.WithAlpha(0f));
                GradDisc(at, r * 0.16f, FbCore, FbHot.WithAlpha(0.5f), 10);
            }
        }

        /// A tongue of flame from `root` along `dir`: `len` long, `width` across at its widest, curling sideways by `bend`
        /// (a share of its length), shading from `rootCol` to `tipCol` and tapering to a point.
        void FlameWisp(V2 root, V2 dir, float len, float width, float bend, Rgba rootCol, Rgba tipCol)
        {
            const int n = 7;
            V2 side = dir.Orthogonal(), prevL = root, prevR = root;
            Rgba prevC = rootCol;
            for (int i = 1; i <= n; i++)
            {
                float s = i / (float)n;
                V2 p = root + dir * (len * s) + side * (bend * len * s * s);
                V2 tan = (dir * len + side * (2f * bend * len * s)).Normalized(), nrm = tan.Orthogonal();
                float w = width * 0.5f * Mathf.Sin(MathX.Pi * (0.25f + 0.75f * s)) * (1f - s * 0.3f);
                var col = new Rgba(Mathf.Lerp(rootCol.R, tipCol.R, s), Mathf.Lerp(rootCol.G, tipCol.G, s), Mathf.Lerp(rootCol.B, tipCol.B, s), Mathf.Lerp(rootCol.A, tipCol.A, s));
                V2 l = p + nrm * w, rt = p - nrm * w;
                if (i == n)
                    l = rt = p;
                VTri(prevL, prevC, prevR, prevC, l, col);
                VTri(prevR, prevC, rt, col, l, col);
                prevL = l; prevR = rt; prevC = col;
            }
        }

        /// The water ball: a mist round it, a wobbling body lit from one side, swirling streaks, caustics from half charge.
        void DrawWaterBall(V2 c, float r, float charge, float t, V2 dir, bool moving, int seed)
        {
            GradDisc(c, r * 2.1f, new Rgba(0.27f, 0.63f, 1f, 0.3f), new Rgba(0.12f, 0.35f, 0.86f, 0f), 18);
            float rot = moving ? dir.Angle : t * 0.8f, w = 0.07f * Mathf.Sin(t * 9f + seed) + (moving ? 0.1f : 0f);
            float rx = r * (1f + w), ry = r * (1f - w);
            V2 lit = c + V2.FromAngle(rot - 2.36f) * (r * 0.42f);
            GradEllipse(c, rx, ry, rot, lit, WbLight, WbDeep, 22);
            GradEllipse(c, rx, ry, rot, c, WbDeep.WithAlpha(0f), WbRim.WithAlpha(0.85f), 22);  // the deep rim
            var streak = new Rgba(1f, 1f, 1f, 0.35f);
            for (int i = 0; i < 3; i++)
                Arc(c, r * (0.35f + 0.18f * i), Mathf.Max(1f, r * 0.07f), streak, 12, t * (3f + i) + i * 2f, 1.6f);
            if (charge > 0.5f)
                for (int i = 0; i < 5; i++)  // caustics
                {
                    float a = i * 1.3f + t * 1.5f;
                    Arc(c + V2.FromAngle(a) * (r * 0.3f), r * 0.28f, 1f, new Rgba(0.86f, 0.98f, 1f, 0.25f + 0.25f * Mathf.Sin(t * 6f)), 10, a, 2.2f);
                }
            if (!rlOn)  // (raised in the 3D view, the rim is a plate round the ball)
                Arc(c, r, 1.5f, new Rgba(0.78f, 0.94f, 1f, 0.65f), 24);
            V2 hl = c + V2.FromAngle(rot - 2.3f) * (r * 0.56f);
            GradEllipse(hl, r * 0.22f, r * 0.12f, rot - 0.6f, hl, new Rgba(1f, 1f, 1f, 0.85f), new Rgba(1f, 1f, 1f, 0.5f), 12);
        }

        /// The rock: its shadow, a lumpy outline (the same every frame, from `seed`), lit from the top left, cracks, and molten
        /// seams in them as it charges.
        void DrawEarthBall(V2 c, float r, float charge, float t, float spin, bool moving, int seed)
        {
            GradEllipse(c + new V2(r * 0.15f, r * 0.25f), r * 1.02f, r * 0.95f, 0f, c + new V2(r * 0.15f, r * 0.25f), new Rgba(0f, 0f, 0f, 0.35f), new Rgba(0f, 0f, 0f, 0.1f), 16);
            const int n = 9;
            var pts = rockPts;
            for (int i = 0; i < n; i++)
            {
                float rr = r * (0.8f + 0.28f * Hash01(seed * 31 + i * 7));
                pts[i] = c + V2.FromAngle(spin + i * MathX.Tau / n) * rr;
            }
            V2 lit = c + new V2(-r * 0.35f, -r * 0.35f);
            for (int i = 0; i < n; i++)
            {
                V2 a = pts[i], b = pts[(i + 1) % n];
                VTri(lit, EbLit, a, EbDark, b, EbDark);
                VTri(lit, EbLit, a, EbMid.WithAlpha(0f), b, EbMid.WithAlpha(0f));
            }
            for (int i = 0; i < n; i++)
                Line(pts[i], pts[(i + 1) % n], 2f, EbLine);
            float seam = Mathf.Clamp01((charge - 0.25f) / 0.75f);
            for (int k = 0; k < 4; k++)
            {
                float a = spin + Hash01(seed * 17 + k) * MathX.Tau, r0 = 0.15f + 0.2f * Hash01(seed * 5 + k * 3), r1 = 0.55f + 0.4f * Hash01(seed * 11 + k * 5), bend = Hash01(seed * 13 + k * 7) - 0.5f;
                V2 p0 = c + V2.FromAngle(a) * (r * r0), p1 = c + V2.FromAngle(a + bend * 0.4f) * (r * 0.6f), p2 = c + V2.FromAngle(a + bend) * (r * r1);
                Line(p0, p1, 2f, EbLine);
                Line(p1, p2, 2f, EbLine);
                if (seam > 0f)
                {
                    var glow = new Rgba(1f, 0.55f + 0.24f * seam, 0.24f, seam * (0.65f + 0.35f * Mathf.Sin(t * 8f + a)));
                    Line(p0, p1, 1.5f + 2f * seam, glow);
                    Line(p1, p2, 1.5f + 2f * seam, glow);
                }
            }
        }

        readonly V2[] rockPts = new V2[9];  // (Hash01: GrenadeLauncherLook.cs)

        /// A swirling ball's sweep round its owner, fading behind it.
        void DrawSwirlSweep(Bullet b)
        {
            Player o;
            if (!game.Players.TryGetValue(b.Owner, out o))
                return;
            V2 rel = b.Pos - o.Pos;
            float a = rel.Angle, R = rel.Length;
            var col = Defs.BulletColor(b.Kind);
            for (int i = 0; i < 6; i++)
            {
                float k = i / 6f;
                Arc(o.Disp, R, b.Radius * (1.2f - k * 0.8f), col.WithAlpha(0.32f * (1f - k)), 8, a - 0.37f * (i + 1), 0.38f);
            }
        }

        /// The glow pass for a ball (ShotLooks.cs ShotGlow).
        void BallGlow(Bullet b)
        {
            float s = b.Radius / 15f;
            if (b.Kind == Defs.FireballShot)
                GlowDisc(b.Pos, 26f * s * (1f + 0.4f * b.Charge), new Rgba(1f, 0.5f, 0.15f), 0.45f * FireballSoftness());
            else if (b.Kind == Defs.WaterballShot)
                GlowDisc(b.Pos, 22f * s, new Rgba(0.3f, 0.65f, 1f), 0.32f);
            else if (b.Charge > 0.6f)
                GlowDisc(b.Pos, 24f * s, EbSeam, 0.3f * (b.Charge - 0.6f) / 0.4f);
        }

        /// The particles a ball sheds in flight (EmitFromShot): more and bigger as it's charged.
        void EmitBall(Bullet b, V2 back, float dt)
        {
            float c = b.Charge, r = b.Radius;
            float n = dt * (26f + 70f * c);
            for (; n > 0f; n -= 1f)
            {
                if (Rnd(0f, 1f) > n)
                    break;
                V2 off = new V2(Rnd(-1f, 1f), Rnd(-1f, 1f)) * (r * 0.6f), v = (back.IsZero ? V2.FromAngle(Rnd(0f, MathX.Tau)) : back.Rotated(Rnd(-0.7f, 0.7f))) * Rnd(20f, 70f);
                if (b.Kind == Defs.FireballShot)
                {
                    AddPart(new Part { Kind = PSpark, Pos = b.Pos + off, Vel = v, Life = Rnd(0.2f, 0.5f), Max = 0.5f, Size = Rnd(1.2f, 1.8f + 1.4f * c), Col = new Rgba(1f, Rnd(0.5f, 0.85f), 0.25f) });
                    if (Rnd(0f, 1f) < 0.3f)
                        AddPart(new Part { Kind = PDust, Pos = b.Pos + off, Vel = v * 0.4f, Life = Rnd(0.6f, 1.1f), Max = 1.1f, Size = r * Rnd(0.4f, 0.7f), Col = new Rgba(0.24f, 0.22f, 0.27f) });
                }
                else if (b.Kind == Defs.WaterballShot)
                {
                    AddPart(new Part { Kind = PSpark, Pos = b.Pos + off, Vel = v, Life = Rnd(0.25f, 0.5f), Max = 0.5f, Size = Rnd(1.2f, 1.8f + c), Col = new Rgba(0.6f, Rnd(0.82f, 0.95f), 1f) });
                    if (Rnd(0f, 1f) < 0.25f)
                        AddPart(new Part { Kind = PDust, Pos = b.Pos + off, Vel = v * 0.3f, Life = Rnd(0.5f, 0.9f), Max = 0.9f, Size = r * Rnd(0.4f, 0.8f), Col = new Rgba(0.6f, 0.82f, 1f, 0.6f) });
                }
                else
                {
                    if (Rnd(0f, 1f) < 0.5f)
                        AddPart(new Part { Kind = PDust, Pos = b.Pos + off, Vel = v * 0.5f, Life = Rnd(0.5f, 0.9f), Max = 0.9f, Size = r * Rnd(0.3f, 0.6f), Col = new Rgba(0.67f, 0.53f, 0.35f) });
                    if (c > 0.3f && Rnd(0f, 1f) < 0.3f)
                        AddPart(new Part { Kind = PSpark, Pos = b.Pos + off, Vel = v, Life = Rnd(0.2f, 0.4f), Max = 0.4f, Size = Rnd(1f, 1.6f), Col = EbSeam });
                }
            }
        }

        // --- charging ---

        /// Where a ball being charged sits: at the staff tip, pushed out as it grows.
        static V2 BallHand(Player p, float r) => p.Disp + V2.FromAngle(p.Aim) * (p.Def.BodyR + 4f + r);

        /// A ball weapon held down (WorldRenderer.cs): the ball growing at your staff tip, what streams into it, its rings.
        void DrawBallCharge(Player p, bool mine, float t)
        {
            float draw = mine ? Mathf.Max(p.DrawT, 0f) : p.DrawT;
            float c = game.BowCharge(p, draw), full = game.BowFull(p);
            byte kind = Game.BallShotOf(p.Weapon.Id);
            float r = Defs.BulletRadius(kind) * p.Stats.ShotSizeMult * Game.BallScale(c);
            V2 h = BallHand(p, r), dir = V2.FromAngle(p.Aim);
            var col = Defs.BulletColor(kind);
            bool charging = draw >= Game.BowMinDraw;
            if (charging)
            {
                // the charge round your feet
                Arc(p.Disp, p.Def.BodyR + 11f, 3f, new Rgba(0.81f, 0.88f, 1f, 0.15f), 32);
                Arc(p.Disp, p.Def.BodyR + 11f, 3f, c >= 1f ? new Rgba(1f, 0.8f, 0.35f) : col, 32, -MathX.Pi / 2f, MathX.Tau * c);
                if (c < 1f)
                {
                    float ph = MathX.Fmod(t * 2.2f, 1f);  // a ring tightening on the ball, over and over
                    Arc(h, r + 8f + 46f * (1f - ph), 1.5f + 2f * ph, col.WithAlpha(0.15f + 0.55f * ph), 32);
                }
                else
                {
                    float pu = 0.5f + 0.5f * Mathf.Sin(t * 10f);
                    Arc(h, r + 9f + 3f * pu, 2f, col.WithAlpha(0.45f + 0.35f * pu), 32);
                    for (int i = 0; i < 12; i++)  // the gold dashes, turning
                        Arc(h, r + 17f, 2f, new Rgba(1f, 0.8f, 0.35f, 0.6f), 3, t * 1.2f + i * MathX.Tau / 12f, MathX.Tau / 30f);
                }
                if (fxOn)
                    EmitBallInflow(kind, h, r, c);
            }
            if (kind == Defs.FireballShot)
                DrawFireBall(h, r, charging ? c : 0f, t, dir, false, p.Id);
            else if (kind == Defs.WaterballShot)
                DrawWaterBall(h, r, charging ? c : 0f, t, dir, false, p.Id);
            else
                DrawEarthBall(h, r, charging ? c : 0f, t, t * 0.6f, false, p.Id);
            float since = draw - full;
            if (charging && since >= 0f && since < 0.35f)
            {
                float k = since / 0.35f;
                GradDisc(h, r * 1.3f, new Rgba(1f, 1f, 1f, 0.8f * (1f - k)), new Rgba(1f, 1f, 1f, 0f), 18);  // the flash at full
                Arc(h, r + 48f * (1f - (1f - k) * (1f - k)), 3f * (1f - k * 0.5f), new Rgba(1f, 1f, 1f, 0.9f * (1f - k)), 32);
            }
        }

        /// While charging: embers, droplets or pebbles spiralling into the ball from round it.
        void EmitBallInflow(byte kind, V2 h, float r, float c)
        {
            float n = Time.deltaTime * (30f + 110f * c);
            for (; n > 0f; n -= 1f)
            {
                if (Rnd(0f, 1f) > n)
                    break;
                float a = Rnd(0f, MathX.Tau), d = r * 1.4f + Rnd(22f, 46f), life = Rnd(0.25f, 0.4f);
                V2 from = h + V2.FromAngle(a) * d, to = h + V2.FromAngle(a + Rnd(0.6f, 1.2f)) * (r * 0.6f);
                var v = (to - from) * (1f / life);
                if (kind == Defs.FireballShot)
                    AddPart(new Part { Kind = PSpark, Pos = from, Vel = v, Life = life, Max = life, Size = Rnd(1.2f, 1.8f + 1.2f * c), Col = new Rgba(1f, Rnd(0.6f, 0.9f), 0.3f) });
                else if (kind == Defs.WaterballShot)
                    AddPart(new Part { Kind = PSpark, Pos = from, Vel = v, Life = life, Max = life, Size = Rnd(1.2f, 1.8f + c), Col = new Rgba(0.6f, 0.88f, 1f) });
                else
                    AddPart(new Part { Kind = PTumble, Pos = from, Vel = v, Life = life, Max = life, Size = Rnd(1.6f, 2.4f + 1.2f * c), Col = EbMid, Spin = Rnd(-8f, 8f) });
            }
        }

        // --- the end of a ball, and the Ring of Fire ---

        readonly HashSet<Effect> ballBursts = new HashSet<Effect>();

        /// FxKind.BallBurst: a ball bursting, splashing or crumbling (Pos2 = its kind, its charge; Radius = its reach).
        void DrawBallBurst(Effect fx, float f)
        {
            byte kind = (byte)fx.Pos2.X;
            float c = fx.Pos2.Y, R = fx.Radius;
            var col = fx.Color;
            bool big = R > 40f;
            if (fxOn && ballBursts.Add(fx))
            {
                if (ballBursts.Count > 64)
                    ballBursts.Clear();
                int n = (int)(10 + 30f * c + (big ? 20f : 0f));
                for (int i = 0; i < n; i++)
                {
                    V2 v = V2.FromAngle(Rnd(0f, MathX.Tau)) * (Rnd(0.3f, 1f) * (big ? 120f + 1.5f * R : 90f));
                    if (kind == Defs.EarthballShot)
                        AddPart(new Part { Kind = i % 2 == 0 ? PTumble : PDust, Pos = fx.Pos, Vel = v, Life = Rnd(0.35f, 0.8f), Max = 0.8f, Size = Rnd(2f, 4.5f), Col = i % 2 == 0 ? EbMid : new Rgba(0.67f, 0.53f, 0.35f), Spin = Rnd(-9f, 9f) });
                    else if (kind == Defs.WaterballShot)
                        AddPart(new Part { Kind = PSpark, Pos = fx.Pos, Vel = v, Life = Rnd(0.3f, 0.6f), Max = 0.6f, Size = Rnd(1.5f, 3f), Col = new Rgba(0.6f, 0.86f, 1f) });
                    else
                    {
                        AddPart(new Part { Kind = PSpark, Pos = fx.Pos, Vel = v, Life = Rnd(0.25f, 0.6f), Max = 0.6f, Size = Rnd(1.5f, 3f), Col = new Rgba(1f, Rnd(0.55f, 0.9f), 0.3f) });
                        if (big && i % 3 == 0)
                            AddPart(new Part { Kind = PDust, Pos = fx.Pos, Vel = v * 0.3f, Life = Rnd(0.8f, 1.4f), Max = 1.4f, Size = Rnd(8f, 16f), Col = new Rgba(0.24f, 0.22f, 0.27f) });
                    }
                }
            }
            float e = 1f - (1f - f) * (1f - f);
            if (big)
                GradDisc(fx.Pos, R * e, col.WithAlpha(0.3f * (1f - f)), col.WithAlpha(0.08f * (1f - f)), 28);
            if (big)  // (3D: a bubble of it over the floor)
                EfDome(fx.Pos, R * e, R * 0.6f * e, col.WithAlpha(0.3f * (1f - f)));
            Arc(fx.Pos, Mathf.Lerp(big ? 8f : R, big ? R : R + 24f, e), (3f + 3f * c) * (1f - f * 0.5f), col.WithAlpha(0.9f * (1f - f)), 32);
            if (big && kind == Defs.FireballShot && f < 0.3f)
                GradDisc(fx.Pos, R * 0.5f, new Rgba(1f, 0.95f, 0.8f, 0.8f * (1f - f / 0.3f)), FbMid.WithAlpha(0f), 20);  // the flash
        }

        /// ZoneKind.RingOfFire: a ring of flames round where you swirled, dying down.
        void DrawRingOfFire(Zone z, float t)
        {
            float a = Mathf.Clamp01(z.T / 0.5f) * Mathf.Clamp01((z.Duration - z.T) / 0.1f + 0.2f);
            Arc(z.Pos, z.Radius, 16f, new Rgba(1f, 0.47f, 0.16f, 0.3f * a), 48);
            Arc(z.Pos, z.Radius, 3f, new Rgba(1f, 0.82f, 0.47f, 0.6f * a), 48);
            for (int i = 0; i < 18; i++)  // flames licking up off it
            {
                float ang = i * MathX.Tau / 18f + 0.15f * Mathf.Sin(t * 3f + i), fl = 0.5f + 0.5f * Mathf.Sin(t * 14f + i * 2.7f);
                V2 at = z.Pos + V2.FromAngle(ang) * z.Radius;
                if (Ef3D)
                {
                    EfFlame(at, 0f, 11f + 6f * fl, 20f + 16f * fl, new Rgba(1f, 0.86f, 0.45f, 0.95f * a), FbEdge.WithAlpha(0.8f * a), t, i);
                    continue;
                }
                GradDisc(at + new V2(0f, -4f * fl), 6f + 5f * fl, new Rgba(1f, 0.8f, 0.35f, 0.55f * a), FbEdge.WithAlpha(0f), 10);
            }
            if (fxOn && Rnd(0f, 1f) < a)
                AddPart(new Part { Kind = PSpark, Pos = z.Pos + V2.FromAngle(Rnd(0f, MathX.Tau)) * z.Radius, Vel = new V2(Rnd(-10f, 10f), Rnd(-50f, -15f)), Life = Rnd(0.3f, 0.7f), Max = 0.7f, Size = Rnd(1.2f, 2.2f), Col = new Rgba(1f, Rnd(0.55f, 0.85f), 0.25f) });
        }
    }
}
