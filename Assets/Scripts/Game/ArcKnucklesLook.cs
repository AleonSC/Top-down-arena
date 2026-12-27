using UnityEngine;

namespace Arena
{
    /// The Arc Knuckles from above (Docs/Mockups/gauntlets.html, the Arc Coil look; the moves and the 3D view: Views/Models/KnuckleMoves.cs).
    /// The Knight's model leaves its arms out with them; this draws both arms and a coiled blue gauntlet on each fist, in the pose of the move
    /// they're in, a streak behind a thrown one, the right one out on its chain (DrawKnuckleIdle); the hammers' shockwave and the Chain Fist's
    /// lightning; in both views, five diamonds over the head for the combo (gold: the Haymaker or the Counter Hammer is ready) and your own Chain
    /// Fist's target.
    public partial class ArenaApp
    {
        static readonly Rgba KnPlate = new Rgba(0.204f, 0.267f, 0.361f), KnPlateD = new Rgba(0.129f, 0.169f, 0.227f), KnCuff = new Rgba(0.11f, 0.141f, 0.196f),
            KnBand = new Rgba(0.635f, 0.894f, 1f), KnStud = new Rgba(0.933f, 0.98f, 1f), KnInk = new Rgba(0.03f, 0.035f, 0.04f),
            KnSleeve = new Rgba(0.29f, 0.32f, 0.38f), KnArc = new Rgba(0.48f, 0.83f, 1f), KnArcHi = new Rgba(0.93f, 0.98f, 1f), KnGold = new Rgba(1f, 0.82f, 0.29f);

        /// A pose: each fist's place in front of the body (x along the aim, y across, z raised), the body's lunge and twist, the coils' glow.
        struct KnPose
        {
            public float Lx, Ly, Lz, Rx, Ry, Rz, Dx, Tw, G;
        }

        /// The gauntlets on both fists, in the pose of the move they're in (KnuckleMoves.cs).
        void DrawKnuckleIdle(Player p, float t)
        {
            if (p.Weapon.Id != WeaponId.ArcKnuckles || p.Downed)
                return;
            if (KnFists(p))
                return;
            var b = KnBodyOf(p);
            var v = b.K.Now;
            bool gold = p.KnuckleArmed || p.KnuckleHooked || b.Move >= KnuckleMove.Haymaker || b.Move == KnuckleMove.Hammer;
            float c = Mathf.Cos(v[KtYaw] * Mathf.Deg2Rad), s = Mathf.Sin(v[KtYaw] * Mathf.Deg2Rad);
            var m = new KnPose { G = Mathf.Clamp01(v[KtGrip]), Tw = (v[KtYaw] + v[KtTwist] - 20f) * Mathf.Deg2Rad * 0.6f };
            V2 r = new V2(v[KtHand] * KnOutX, v[KtHand + 1] * KnOutY), l = new V2(v[KtLeft] * KnOutX, v[KtLeft + 1] * KnOutY);
            m.Rx = r.X * c - r.Y * s; m.Ry = r.X * s + r.Y * c; m.Lx = l.X * c - l.Y * s; m.Ly = l.X * s + l.Y * c;
            m.Rz = Mathf.Clamp((v[KtHand + 2] - 36f) / 18f, 0f, 1.25f); m.Lz = Mathf.Clamp((v[KtLeft + 2] - 36f) / 18f, 0f, 1.25f);
            int off = 0;
            if (b.Off)
            {
                V2 d = new V2(b.Fist.x, b.Fist.y) - p.Disp, dir = V2.FromAngle(p.Aim), side = dir.Orthogonal() * -1f;
                m.Rx = d.Dot(dir); m.Ry = d.Dot(side); m.Rz = 0f;
                off = b.Move == KnuckleMove.ChainFist ? 1 : b.Move == KnuckleMove.Drag ? 2 : -1;
            }
            for (int i = 0; i < 2; i++)  // the streak behind a fist that's thrown
            {
                V2 at = KnuckleFist(p.Disp, p.Aim, m, i == 0);
                KnTrailAdd(b, i, new Vector3(at.X, at.Y, 0f), Mathf.Clamp01(v[KtBlade + i]));
                var path = b.Trails[i];
                for (int k = 1; k < path.Count; k++)
                {
                    float left = Mathf.Clamp01(1f - (b.Clock - path[k].T) / KnTrailLife), a = left * path[k].E;
                    V2 q = new V2(path[k - 1].At.x, path[k - 1].At.y), o = new V2(path[k].At.x, path[k].At.y);
                    if (a < 0.03f)
                        continue;
                    Line(q, o, 11f * left + 1f, (gold ? KnGold : KnArc).WithAlpha(0.35f * a));
                    Line(q, o, 4f * left + 0.5f, KnArcHi.WithAlpha(0.55f * a));
                }
            }
            DrawKnucklePose(p.Disp, p.Aim, m, p.Def.Color, t, gold, off);
        }
        const float KnOutX = 1.5f, KnOutY = 1.4f;  // px a unit of the figure: its fists, reaching a little farther than they do so they show from above

        /// Where a fist is drawn (raised fists rise up the screen).
        static V2 KnuckleFist(V2 o, float aim, KnPose m, bool right)
        {
            float x = right ? m.Rx : m.Lx, y = right ? m.Ry : m.Ly, z = right ? m.Rz : m.Lz;
            V2 dir = V2.FromAngle(aim), side = dir.Orthogonal() * -1f;  // (+y is clockwise of the aim, as in the mockup and the host's KnuckleGrabFist)
            return o + dir * (x + m.Dx) + side * y + new V2(0f, -z * 12f);
        }

        /// Both arms and gauntlets in a pose (the body and head are the model's).
        void DrawKnucklePose(V2 o, float aim, KnPose m, Rgba armCol, float t, bool gold, int rDet = 0)
        {
            V2 dir = V2.FromAngle(aim), side = dir.Orthogonal() * -1f;
            float body = aim + m.Tw;
            for (int k = 0; k < 2; k++)
            {
                bool right = k == 1;
                float z = right ? m.Rz : m.Lz;
                V2 ground = o + dir * ((right ? m.Rx : m.Lx) + m.Dx) + side * (right ? m.Ry : m.Ly);
                if (z > 0.04f)
                    Circle(ground, 9f * (1f + z * 0.4f), new Rgba(0f, 0f, 0f, 0.3f - 0.08f * z), 14);  // its shadow on the floor
            }
            bool made = WpPose(o, 1f, "Gauntlet");  // (the 3D view: Views/Models/WeaponBlender.cs)
            // the lower fist first, so a raised one is on top
            bool rightFirst = m.Rz <= m.Lz;
            for (int n = 0; n < 2; n++)
            {
                bool right = n == 0 ? rightFirst : !rightFirst;
                V2 s = o + V2.FromAngle(body + (right ? 1.48f : -1.48f)) * 12f, f = KnuckleFist(o, aim, m, right);
                bool det = right && rDet != 0;
                V2 hand = det ? s + dir * 12f : f;  // a fist fired off on its chain: the arm ends in a stub at the wrist
                if (made)
                {
                    float lift = right ? m.Rz : m.Lz;
                    V2 flat = o + dir * ((right ? m.Rx : m.Lx) + m.Dx) + side * (right ? m.Ry : m.Ly), on = flat - (o + V2.FromAngle(body + (right ? 1.48f : -1.48f)) * 11f);
                    V2 aimed = det || on.IsZero ? dir : (dir * 0.6f + on.Normalized() * 0.4f).Normalized();
                    wpZ = 14f * lift;
                    WpArm(right ? 1 : -1, det ? hand : flat, aimed.Orthogonal() * (right ? 1f : -1f));
                    wpHot = (gold ? KnGold : KnArc).Mix(Rgba.White, 0.35f * m.G).WithAlpha(1f);
                    wpRoll = right ? -0.6f : 0.6f;
                    WpAdd("Gauntlet", flat, aimed, 1f, 1f, !right);
                    wpRoll = 0f;
                    if (det)
                        KnuckleCable(hand, flat - dir * 12f);
                    continue;
                }
                Line(s, hand, 7.5f, KnInk);
                Line(s, hand, 5f, armCol.Mix(KnSleeve, 0.35f));
                Circle(s, 6.2f, KnInk, 12);
                Circle(s, 5f, KnSleeve.Mix(armCol, 0.25f), 12);
                V2 d = f - s;
                float ang = d.IsZero ? aim : d.Angle;
                if (det)
                {
                    KnuckleCable(hand, f - dir * 12f);
                    Circle(hand, 3.5f, KnCuff, 10);
                    ang = aim;
                    if (rDet == 1 || rDet == -1)  // the thruster: behind it going out, in front of it (reversed) coming back
                    {
                        V2 at = rDet == 1 ? f - dir * 13f : f + dir * 9f, back = rDet == 1 ? dir * -1f : dir;
                        float fl = 16f + 7f * Mathf.Sin(t * 95f);
                        SetColor(KnArc.WithAlpha(0.85f));
                        Tri(at + side * 5f, at + back * fl, at - side * 5f);
                        SetColor(KnArcHi);
                        Tri(at + side * 2.5f, at + back * fl * 0.55f, at - side * 2.5f);
                    }
                }
                DrawGauntlet(f, ang, right ? m.Rz : m.Lz, m.G, t, right ? 1 : -1, gold);
            }
            WpDone();
        }

        /// One coiled gauntlet: the cuff with its three coils, the plated fist, the glowing knuckle band and its studs.
        void DrawGauntlet(V2 at, float ang, float z, float glow, float t, int side, bool gold)
        {
            float s = 1f + z * 0.42f;
            Rgba band = gold ? KnGold : KnBand;
            if (glow > 0.01f)
            {
                Circle(at, 20f * s, band.WithAlpha(0.12f * glow), 18);
                Circle(at, 13f * s, band.WithAlpha(0.18f * glow), 16);
            }
            V2 dir = V2.FromAngle(ang) * s, nrm = V2.FromAngle(ang).Orthogonal() * s;
            KnBox(at, dir, nrm, -14f, -5f, -5.5f, 5.5f, KnInk, 1.2f);            // the cuff's outline
            KnBox(at, dir, nrm, -14f, -5f, -5.5f, 5.5f, KnCuff, 0f);
            for (int i = 0; i < 3; i++)  // the coils, pulsing
            {
                float x = -12f + i * 2.5f, a = 0.55f + 0.45f * Mathf.Sin(t * 20f + x + side);
                Line(at + dir * x - nrm * 5.5f, at + dir * x + nrm * 5.5f, 1.1f * s, band.WithAlpha(a));
            }
            // the fist: a round plated knuckle, darker at the back, the glowing band of knuckles round its front, three studs
            V2 fc = at + dir * 1.5f;
            float fr = 6.8f * s;
            Circle(fc, fr + 1.3f, KnInk, 16);
            Circle(fc, fr, KnPlate, 16);
            Circle(fc - dir * 2.2f, fr * 0.62f, KnPlateD, 12);
            Arc(fc, fr - 1.2f * s, 4.2f * s, band.WithAlpha(0.3f + 0.3f * glow), 14, ang - 1.25f, 2.5f);  // the band's glow
            Arc(fc, fr - 1.6f * s, 2.6f * s, band, 14, ang - 1.1f, 2.2f);
            for (int i = -1; i <= 1; i++)
                Circle(fc + V2.FromAngle(ang + i * 0.62f) * (fr - 1.6f * s), 1.05f * s, KnStud, 6);
        }

        /// A box along `dir` (x0-x1) and across it (y0-y1) from `at`, grown by `grow` all round.
        void KnBox(V2 at, V2 dir, V2 nrm, float x0, float x1, float y0, float y1, Rgba col, float grow)
        {
            SetColor(col);
            x0 -= grow; x1 += grow; y0 -= grow; y1 += grow;
            Quad(at + dir * x0 + nrm * y0, at + dir * x1 + nrm * y0, at + dir * x1 + nrm * y1, at + dir * x0 + nrm * y1);
        }

        /// Small lightning arcs, a ring and a flash where a fist lands (`u` 0-1 over the burst).
        void KnuckleSparks(V2 at, float u, int seed, float size)
        {
            float a = 1f - u;
            Circle(at, (9f * a + 2f) * size, KnArcHi.WithAlpha(a), 14);
            Arc(at, (8f + 20f * (1f - a * a * a)) * size, (3f * a + 0.5f) * size, KnArc.WithAlpha(0.9f * a), 22);
            for (int i = 0; i < 3; i++)
            {
                float ang = KnHash(seed * 3 + i) * MathX.Tau;
                V2 p = at;
                for (int k = 0; k < 4; k++)
                {
                    ang += (KnHash(seed + i * 7 + k) - 0.5f) * 1.4f;
                    V2 q = p + V2.FromAngle(ang) * 7f * size;
                    Line(p, q, 1.3f, KnArcHi.WithAlpha(a));
                    p = q;
                }
            }
        }

        static float KnHash(int i)
        {
            float s = Mathf.Sin(i * 127.1f + 311.7f) * 43758.547f;
            return s - Mathf.Floor(s);
        }

        /// A hammer's shockwave (`u` seconds after it landed): rings, cracks in the floor, dust.
        void DrawKnuckleQuake(V2 c, float u, float r, bool gold, int seed)
        {
            if (u < 0f || u > 1.2f)
                return;
            Rgba col = gold ? KnGold : KnArc, hi = gold ? new Rgba(1f, 0.96f, 0.84f) : KnArcHi;
            float fade = Mathf.Clamp01(1f - (u - 0.4f) / 0.8f);
            for (int i = 0; i < 10; i++)  // the cracks
            {
                float a = i / 10f * MathX.Tau + KnHash(seed * 10 + i) * 0.5f, len = r * (0.35f + 0.25f * KnHash(i + 3)) * Mathf.Clamp01(u / 0.12f);
                V2 p = c;
                for (int k = 0; k < 4; k++)
                {
                    a += (KnHash(i * 9 + k) - 0.5f) * 0.6f;
                    V2 q = p + V2.FromAngle(a) * len / 4f;
                    Line(p, q, 1.6f, new Rgba(0.03f, 0.035f, 0.05f, 0.9f * fade));
                    Line(p, q, 0.8f, col.WithAlpha(0.6f * fade));
                    p = q;
                }
            }
            float v = Mathf.Clamp01(u / 0.32f), e = 1f - (1f - v) * (1f - v) * (1f - v);
            if (v < 1f)
            {
                Arc(c, r * e, 7f * (1f - v) + 1f, col.WithAlpha((1f - v) * 0.9f), 48);
                Arc(c, Mathf.Max(0f, r * e - 4f), 2f, hi.WithAlpha((1f - v) * 0.8f), 48);
                Circle(c, r * e, col.WithAlpha(0.07f * (1f - v)), 48);
            }
            float v2 = Mathf.Clamp01((u - 0.08f) / 0.4f);
            if (v2 > 0f && v2 < 1f)
                Arc(c, r * 0.75f * (1f - (1f - v2) * (1f - v2) * (1f - v2)), 1.5f, col.WithAlpha((1f - v2) * 0.5f), 40);
            if (u < 0.6f)
                for (int i = 0; i < 14; i++)  // dust at the ring's edge
                {
                    float a = i / 14f * MathX.Tau, d = r * (0.75f + 0.3f * Mathf.Clamp01(u / 0.6f));
                    Circle(c + V2.FromAngle(a) * d, (4f + 6f * u) * (1f - u / 0.6f), new Rgba(0.59f, 0.55f, 0.51f, 0.18f * (1f - u / 0.6f)), 8);
                }
            if (u < 0.1f)
                Circle(c, 26f * (1f - u / 0.1f), hi.WithAlpha(0.9f * (1f - u / 0.1f)), 18);
            if (u < 0.22f)
                for (int i = 0; i < 4; i++)
                    KnuckleSparks(c + V2.FromAngle(i * 1.57f + seed) * r * 0.4f * e, u / 0.22f, seed * 13 + i, 0.7f);
        }

        /// A chain of small links from `a` to `b`, sagging a little.
        void KnuckleCable(V2 a, V2 b)
        {
            float len = a.DistanceTo(b);
            int n = Mathf.Max(2, Mathf.FloorToInt(len / 7f));
            float sag = Mathf.Min(6f, len * 0.03f);
            V2 d = b - a, nrm = (d.IsZero ? new V2(1f, 0f) : d.Normalized()).Orthogonal();
            for (int i = 0; i <= n; i++)
            {
                float k = (float)i / n;
                V2 at = a + d * k + nrm * (Mathf.Sin(Mathf.PI * k) * sag);
                Circle(at, 2.6f, i % 2 == 1 ? new Rgba(0.49f, 0.52f, 0.58f) : new Rgba(0.35f, 0.38f, 0.44f), 6);
                Circle(at, 1.2f, KnInk, 5);
            }
        }

        /// A row of the overhead stack: diamonds for the combo's five moves, lit up to the next one; gold while the Haymaker or the Counter Hammer is ready.
        void DrawKnucklePips(Player p, float t)
        {
            bool gold = p.KnuckleArmed || p.KnuckleHooked;
            if (p.Weapon.Id != WeaponId.ArcKnuckles || p.Downed || p.KnuckleStep == 0 && !gold)
                return;
            V2 c = p.Disp + new V2(0f, OverheadRow(9f) + 4.5f);
            for (int i = 0; i < Game.KnuckleSteps; i++)
            {
                V2 at = c + new V2((i - (Game.KnuckleSteps - 1) / 2f) * 8.5f, 0f);
                float r = i == Game.KnuckleSteps - 1 ? 3.6f : 2.8f;
                Rgba col = gold ? KnGold.WithAlpha(0.65f + 0.35f * Mathf.Sin(t * 14f)) : i < p.KnuckleStep ? KnArc : new Rgba(1f, 1f, 1f, 0.15f);
                Polygon(at, r + 1f, 4, 0f, new Rgba(0f, 0f, 0f, 0.55f));
                Polygon(at, r, 4, 0f, col);
            }
        }

        /// Your own Chain Fist's target: a faint reticle on the enemy it would go for, a bright one on the one it has.
        void DrawKnuckleLock(Player p, float t)
        {
            if (p.Id != game.MyId || p.Weapon.Id != WeaponId.ArcKnuckles || p.Downed)
                return;
            Enemy e;
            bool locked = p.KnuckleHooked || p.KnuckleMove == KnuckleMove.ChainFist || p.KnuckleMove == KnuckleMove.Reel || p.KnuckleMove == KnuckleMove.Drag;
            if (!locked || p.KnuckleTarget == 0 || !game.Enemies.TryGetValue(p.KnuckleTarget, out e))
            {
                locked = false;
                e = game.ChainFistLocalCd <= 0f ? game.KnuckleChainTarget(p, MouseArena()) : null;
            }
            if (e == null || e.Hp <= 0f)
                return;
            float r = e.Radius + 10f + (locked ? 2f * Mathf.Sin(t * 14f) : 0f), spin = locked ? t * 2.5f : 0f;
            Rgba col = (locked ? p.KnuckleHooked ? KnGold : KnArcHi : KnArc).WithAlpha(locked ? 0.95f : 0.45f);
            for (int i = 0; i < 4; i++)  // four corner brackets round it
                Arc(e.Disp, r, locked ? 2.4f : 1.6f, col, 6, spin + i * MathX.Pi / 2f + MathX.Pi / 4f - 0.32f, 0.64f);
            if (locked)
                Circle(e.Disp, 2.2f, col, 8);
        }

        /// A hammer's shockwave, from above (the 3D view: KnuckleMoves.cs).
        void DrawKnuckleSlamFx(Effect fx)
        {
            if (!Ef3D)
                DrawKnuckleQuake(fx.Pos, fx.T, fx.Radius, true, KnSeed(fx) % 97);
        }

        /// The Chain Fist's lightning, from the one it hit to one near it, from above.
        void DrawKnuckleArcFx(Effect fx)
        {
            if (Ef3D)
                return;
            float a = 1f - fx.T / fx.Dur;
            V2 d = fx.Pos2 - fx.Pos, side = d.IsZero ? V2.Zero : d.Normalized().Orthogonal(), was = fx.Pos;
            int seed = KnSeed(fx) + Mathf.FloorToInt(fx.T * 24f) * 5;
            for (int i = 1; i <= 6; i++)
            {
                V2 at = fx.Pos + d * (i / 6f) + side * (i < 6 ? (KnHash(seed + i) - 0.5f) * 18f : 0f);
                Line(was, at, 4.5f * a + 0.5f, KnArc.WithAlpha(0.5f * a));
                Line(was, at, 1.8f, KnArcHi.WithAlpha(a));
                was = at;
            }
            KnuckleSparks(fx.Pos2, 1f - a, seed, 0.8f);
        }
    }
}
