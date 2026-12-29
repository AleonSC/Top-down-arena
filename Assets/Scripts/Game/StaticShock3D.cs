using UnityEngine;

namespace Arena
{
    /// Static Shock in the 3D view (Core/StaticShock.cs has the rules, StaticShockLook.cs the look from above, the colours, the heat and the sparks).
    ///   cone     crackle between the two palms (Shk3Hand: WeaponBlender.cs marks where they are); a haze filling the cone, jagged fronts of static riding
    ///            out through it, forked filaments at every height, some of them biting the floor (DrawStaticCone3D)
    ///   circuit  a thick forked bolt from the palms to a chest and from chest to chest, a second strand round it as the shock grows; jagged hoops round
    ///            whatever is wired. Gold ones to teammates
    ///   gold     Overcharge: arcs off the body, a hoop climbing it, its light trailing at chest height (Overcharge3D)
    ///   ball     the Arc Cannon's ball is a ball: a white core in jagged hoops that roll with it, bolts down to the floor, light and arcs left on the floor
    ///            behind it (ArcBall3D)
    ///   burst    a column of lightning in a dome of arcs, a wave over the floor, bolts leaping out over heads, grit thrown up (ArcBurst3D)
    /// All in the glow pass (Visual effects on). FxCalm: fewer filaments, no forks, grit or column.
    /// Preview: `STATICSHOCK=<s> [SSHEAT=<s>] [SSALT=1] VIEW=3d shot.sh x hud 3 1 3`.
    public partial class ArenaApp
    {
        // ---- lightning with a height of its own: midpoint displacement, up to four levels (17 points)

        readonly Vector3[] shk3 = new Vector3[17], shk3Tmp = new Vector3[17], shk3Fork = new Vector3[3];

        /// The jagged way from `a` to `b` into shk3, `bow` px higher in its middle, never under the floor; gives how many points.
        int Shk3Path(Vector3 a, Vector3 b, float disp, float bow, uint seed, int levels)
        {
            Vector3 ax = (b - a).normalized, x = Vector3.Cross(ax, new Vector3(0.13f, 0.21f, 0.97f)).normalized, y = Vector3.Cross(ax, x);
            var pts = shk3;
            pts[0] = a;
            pts[1] = b;
            int n = 2;
            for (int k = 0; k < levels; k++)
            {
                int m = 0;
                for (int i = 0; i < n - 1; i++)
                {
                    shk3Tmp[m++] = pts[i];
                    shk3Tmp[m++] = (pts[i] + pts[i + 1]) * 0.5f + x * ((Rand01(ref seed) * 2f - 1f) * disp) + y * ((Rand01(ref seed) * 2f - 1f) * disp * 0.8f);
                }
                shk3Tmp[m++] = pts[n - 1];
                System.Array.Copy(shk3Tmp, pts, m);
                n = m;
                disp *= 0.55f;
            }
            for (int i = 1; i < n - 1; i++)
            {
                float u = (float)i / (n - 1);
                pts[i].z = Mathf.Max(1.5f, pts[i].z + bow * 4f * u * (1f - u));
            }
            return n;
        }

        /// A bolt in the air: a soft light along it, a glowing jagged rod and a hot core, `thin` of its width left at its end, `forks` branches off it.
        void Shk3Bolt(Vector3 a, Vector3 b, float disp, float bow, uint seed, Rgba glow, Rgba core, float w, float alpha, int forks = 0, float thin = 1f)
        {
            float len = (b - a).magnitude;
            if (alpha <= 0.01f || len < 1f)
                return;
            int n = Shk3Path(a, b, disp, bow, seed, len > 110f ? 4 : len > 28f ? 3 : 2), half = (n - 1) / 2;
            RailGlow(shk3[0], shk3[half], w * 6f, glow.WithAlpha(0.11f * alpha));
            RailGlow(shk3[half], shk3[n - 1], w * 6f * thin, glow.WithAlpha(0.11f * alpha));
            if (FxCalm)
                forks = 0;
            forks = Mathf.Min(forks, shk3Fork.Length);
            for (int i = 0; i < n - 1; i++)
            {
                float u = Mathf.Lerp(1f, thin, (float)i / (n - 1)), v = Mathf.Lerp(1f, thin, (i + 1f) / (n - 1));
                EfStick(shk3[i], shk3[i + 1], w * 3f * u, w * 3f * v, glow.WithAlpha(0.22f * alpha), glow.WithAlpha(0.22f * alpha));
                EfStick(shk3[i], shk3[i + 1], w * u, w * v, core.WithAlpha(alpha), core.WithAlpha(alpha));
            }
            for (int k = 0; k < forks; k++)
                shk3Fork[k] = shk3[1 + (int)(Rand01(ref seed) * (n - 3))];
            Vector3 way = (b - a) / len;
            for (int k = 0; k < forks; k++)  // branches, off to a side and mostly down, thinning to nothing
            {
                Vector3 p = shk3Fork[k], off = new Vector3(Rand01(ref seed) * 2f - 1f, Rand01(ref seed) * 2f - 1f, Rand01(ref seed) * 1.5f - 1f);
                Vector3 q = p + (way * 0.7f + off).normalized * (Mathf.Min(60f, len * 0.36f) * (0.5f + 0.5f * Rand01(ref seed)));
                q.z = Mathf.Max(1.5f, q.z);
                int m = Shk3Path(p, q, (q - p).magnitude * 0.18f, 0f, seed + 77u, 2);
                for (int i = 0; i < m - 1; i++)
                {
                    float u = 1f - (float)i / (m - 1), v = 1f - (i + 1f) / (m - 1);
                    EfStick(shk3[i], shk3[i + 1], w * 2.2f * u, w * 2.2f * v, glow.WithAlpha(0.28f * alpha), glow.WithAlpha(0.28f * alpha));
                    EfStick(shk3[i], shk3[i + 1], w * 0.7f * u, w * 0.7f * v, core.WithAlpha(0.9f * alpha), core.WithAlpha(0.9f * alpha));
                }
            }
        }

        /// A jagged ring round `c` in the plane of `x` and `y`, never under the floor; `gap` of it (0 to 1) missing, somewhere new each strike.
        void Shk3Hoop(Vector3 c, Vector3 x, Vector3 y, float r, float jag, float w, Rgba glow, Rgba core, uint seed, float alpha, int segs = 14, float gap = 0f)
        {
            if (alpha <= 0.01f)
                return;
            float start = Rand01(ref seed) * MathX.Tau, sweep = MathX.Tau * (1f - gap), r0 = r + (Rand01(ref seed) * 2f - 1f) * jag;
            Vector3 p = Vector3.zero;
            for (int i = 0; i <= segs; i++)
            {
                float a = start + sweep * i / segs, d = i == 0 || i == segs && gap <= 0f ? r0 : r + (Rand01(ref seed) * 2f - 1f) * jag;
                Vector3 q = c + x * (Mathf.Cos(a) * d) + y * (Mathf.Sin(a) * d);
                q.z = Mathf.Max(1.5f, q.z);
                if (i > 0)
                {
                    EfStick(p, q, w * 3f, w * 3f, glow.WithAlpha(0.3f * alpha), glow.WithAlpha(0.3f * alpha));
                    EfStick(p, q, w, w, core.WithAlpha(alpha), core.WithAlpha(alpha));
                }
                p = q;
            }
        }

        /// The floor lit where a bolt bites it.
        void Shk3Bite(Vector3 at, float r, Rgba col, float alpha)
        {
            EfDown();
            GlowDisc(new V2(at.x, at.y), r, col, alpha);
            EfUp();
        }

        // ---- the cone and its circuit

        /// Between its palms.
        Vector3 Shk3Hand(Player p) => GunTipOf(p, 1, out V2 at, out float z) ? EfV(at, z) : EfV(Game.StaticHand(p, p.Disp), PvShotLift);

        Vector3 Shk3Chest(Enemy e) => EfV(e.Disp, LiftOf(e) + e.Radius * 1.15f);

        static Vector3 Shk3Chest(Player q) => EfV(q.Disp, q.Def.BodyR * 1.25f);

        void DrawStaticCone3D(Player p, float t, int fr)
        {
            Vector3 o = Shk3Hand(p);
            V2 h = Game.StaticHand(p, p.Disp), foot = new V2(o.x, o.y);
            float R = Game.StaticRangeOf(p), aim = p.Aim, half = Game.StaticHalf;
            uint fs = ShkSeed(fr, p.Id, 7);
            float fl = 0.75f + 0.25f * Rand01(ref fs);
            V2.Axes(aim, out V2 dir, out V2 side);

            // Its light on the floor, just where it hits.
            FanGradient(h, R, ShkFanIn.WithAlpha(0.3f * fl), ShkFanMid.WithAlpha(0.03f * fl), 20, aim - half, 2f * half);
            Arc(h, R, 1.4f, ShkRim.WithAlpha(0.3f * fl), 24, aim - half, 2f * half);

            EfBegin(foot, o.z);
            for (int i = 0; i < 7; i++)  // the haze that fills it, drifting out
            {
                float u = Mathf.Repeat(t * 0.9f + i / 7f, 1f), d = 16f + (R - 40f) * u, wide = d * Mathf.Tan(half) * 0.55f;
                EfPuff(foot + dir * d + side * (wide * EfNoise(i * 31 + 5)), o.z + 4f * EfNoise(i * 17), 9f + d * 0.24f, ShkFanMid.WithAlpha(0.09f * fl * Mathf.Sin(u * MathX.Pi)));
            }
            int fronts = FxCalm ? 2 : 4;
            for (int k = 0; k < fronts; k++)  // jagged fronts of static riding out through it, swelling as they go
            {
                float u = Mathf.Repeat(t * 1.7f + (float)k / fronts, 1f), d = 14f + (R - 14f) * u, on = Mathf.Min(1f, u * 6f) * (1f - u * u);
                uint s = ShkSeed(fr, p.Id * 8 + k, 29);
                Vector3 q0 = Vector3.zero, first = q0;
                const int n = 18;
                for (int i = 0; i <= n; i++)
                {
                    float a = MathX.Tau * i / n, jag = 1f + 0.09f * (Rand01(ref s) * 2f - 1f), across = Mathf.Cos(a) * half * 0.94f;
                    V2 at = h + V2.FromAngle(aim + across) * (d * jag);
                    Vector3 q = i == n ? first : EfV(at, Mathf.Max(1.5f, o.z + Mathf.Sin(a) * (4f + 0.2f * d) * jag));
                    if (i == 0)
                        first = q;
                    else
                    {
                        EfStick(q0, q, 4.5f, 4.5f, ShkLinkGlow.WithAlpha(0.14f * on), ShkLinkGlow.WithAlpha(0.14f * on));
                        EfStick(q0, q, 1.3f, 1.3f, ShkCrackCore.WithAlpha(0.5f * on), ShkCrackCore.WithAlpha(0.5f * on));
                    }
                    q0 = q;
                }
            }
            int threads = FxCalm ? 5 : 10;
            for (int i = 0; i < threads; i++)  // filaments at every height, every third one biting the floor
            {
                uint s = ShkSeed(fr, p.Id * 16 + i, 11);
                float a = aim + (Rand01(ref s) * 2f - 1f) * half, L = (0.35f + 0.65f * Rand01(ref s)) * R, up = Rand01(ref s);
                bool down = i % 3 == 0;
                Vector3 end = EfV(h + V2.FromAngle(a) * L, down ? 1.5f : Mathf.Max(3f, o.z + (up * 1.7f - 0.6f) * 0.2f * L));
                Shk3Bolt(o, end, L * 0.1f, down ? 6f : 0f, s, ShkCrackGlow, ShkCrackCore, 1.05f, 0.5f, i % 2, 0.35f);
                if (down)
                    Shk3Bite(end, 13f, ShkCrackGlow, 0.5f);
            }

            // The circuit: palms to chest, chest to chest.
            ShkCircuit(p);
            for (int i = 0; i < shkIn.Count; i++)
            {
                var e = shkIn[i];
                float heat = ShkHeatOf(e.Id);
                Shk3Link(shkFrom[i] < 0 ? o : Shk3Chest(shkIn[shkFrom[i]]), Shk3Chest(e), heat, ShkSeed(fr, e.Id, 3));
                Shk3Wired(e.Disp, LiftOf(e), e.Radius, heat, ShkSeed(fr, e.Id, 5));
            }
            foreach (var tr in game.RoomTrapList)  // room turrets in it take the shock too
            {
                if (tr.Kind != TrapKind.Turret || !Game.InStaticCone(h, aim, R, tr.Pos, RoomTraps.TurretHitR))
                    continue;
                long key = ShkTurretKey(tr.Pos);
                float heat = ShkHeatOf(key);
                Shk3Link(o, EfV(tr.Pos, RoomTraps.TurretHitR), heat, ShkSeed(fr, (int)(key & 0xffffff), 23));
                Shk3Wired(tr.Pos, 0f, RoomTraps.TurretHitR, heat, ShkSeed(fr, (int)(key & 0xffffff), 25));
            }
            foreach (var q in game.Players.Values)
                if (q != p && !q.Downed && Game.InStaticCone(h, aim, R, q.Disp, q.Def.BodyR))
                {
                    Vector3 c = Shk3Chest(q);
                    Shk3Bolt(o, c, 12f, 10f, ShkSeed(fr, q.Id, 9), OcLinkGlow, OcCore, 1.9f, 1f, 1);
                    EfPuff(q.Disp, c.z, 15f, OcGlow.WithAlpha(0.5f));
                }

            Shk3Crackle(o, fl, fr, p.Id);
            EfEnd();
        }

        /// The crackle in its palms: light, a white core and little arcs every way.
        void Shk3Crackle(Vector3 o, float fl, int fr, int id, float alpha = 1f)
        {
            V2 at = new V2(o.x, o.y);
            EfPuff(at, o.z, 24f, ShkHand.WithAlpha(0.3f * fl * alpha));
            EfBall(at, o.z, 3.6f + 1.4f * fl, Rgba.White.WithAlpha(alpha), 12);
            for (int i = 0; i < 5; i++)
            {
                uint s = ShkSeed(fr, id * 8 + i, 31);
                float a = Rand01(ref s) * MathX.Tau, up = Rand01(ref s) * 2f - 1f, L = 9f + 8f * Rand01(ref s);
                Shk3Bolt(o, o + new Vector3(Mathf.Cos(a), Mathf.Sin(a), up).normalized * L, 2.6f, 0f, s, ShkLinkGlow, Rgba.White, 1f, 0.9f * alpha, 0, 0.3f);
            }
        }

        /// A link of the circuit, thicker and whiter as the shock grows, a second strand round it from halfway there.
        void Shk3Link(Vector3 a, Vector3 b, float heat, uint seed, float fat = 0f, float alpha = 1f, int forks = 2)
        {
            float len = (b - a).magnitude;
            Rgba glow = ShkHotGlow(heat * 0.5f);
            Shk3Bolt(a, b, Mathf.Min(24f, len * 0.15f), Mathf.Min(16f, len * 0.09f), seed, glow, Rgba.White, 2f + fat + 1.1f * heat, alpha, forks);
            float more = Mathf.Clamp01((heat - 0.25f) * 1.6f);
            if (more > 0f)
                Shk3Bolt(a, b, Mathf.Min(34f, len * 0.24f), Mathf.Min(10f, len * 0.05f), seed * 31u + 7u, ShkLinkGlow, ShkCrackCore, 0.8f + 0.5f * more, 0.75f * more * alpha);
        }

        /// What the shock does to a body `r` px wide at `at`, `lift` px off the floor: light in its chest, jagged hoops round it, a bolt down to the floor.
        void Shk3Wired(V2 at, float lift, float r, float heat, uint seed, float alpha = 1f, bool lite = false)
        {
            float flick = 0.6f + 0.4f * Rand01(ref seed), tall = r * 1.95f;
            EfPuff(at, lift + r * 1.15f, r * (1.4f + 0.5f * heat), ShkEnemyGlow.WithAlpha((0.13f + 0.05f * heat) * flick * alpha));
            int hoops = FxCalm || lite ? 1 : 2;
            for (int i = 0; i < hoops; i++)
            {
                float z = lift + tall * (0.15f + 0.75f * Rand01(ref seed)), ang = Rand01(ref seed) * MathX.Tau, tilt = 0.5f * (Rand01(ref seed) - 0.5f);
                Vector3 x = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), tilt), y = new Vector3(-Mathf.Sin(ang), Mathf.Cos(ang), -tilt * 0.5f);
                Shk3Hoop(EfV(at, z), x, y, r * 1.12f, r * 0.2f, 1.1f + 0.7f * heat, ShkLinkGlow, Rgba.White, seed + (uint)i * 7919u, 0.85f * alpha, 12, 0.35f);
            }
            if (heat > 0.35f && lift < 4f && !lite)
            {
                float a = Rand01(ref seed) * MathX.Tau;
                Vector3 end = EfV(at + V2.FromAngle(a) * (r * (1.7f + 0.8f * heat)), 1.5f);
                Shk3Bolt(EfV(at, r * 1.4f), end, r * 0.4f, r * 0.4f, seed, ShkLinkGlow, Rgba.White, 1.2f + 0.5f * heat, 0.9f * alpha, 1, 0.5f);
                Shk3Bite(end, r * 1.1f, ShkLinkGlow, 0.5f * alpha);
            }
        }

        // ---- Overcharge

        void Overcharge3D(Player p, float t, int fr, float fade)
        {
            float r = p.Def.BodyR, tall = r * 2.5f;
            EfBegin(p.Disp, r);
            if (ocTrail.TryGetValue(p.Id, out var tr))
                for (int i = 2; i < tr.Count; i += 2)
                    if (tr[i].DistanceTo(p.Disp) > 6f)
                        EfPuff(tr[i], r * 1.1f, r * (1.1f - i * 0.05f), OcGlow.WithAlpha(0.26f * (1f - i / 14f) * fade));
            EfPuff(p.Disp, r * 1.2f, r * 1.9f, OcGlow.WithAlpha(0.22f * (0.8f + 0.2f * Mathf.Sin(t * 12f)) * fade));
            float climb = Mathf.Repeat(t * 0.8f + p.Id * 0.37f, 1f);  // a hoop climbing the body, over and over
            Shk3Hoop(EfV(p.Disp, 3f + tall * climb), new Vector3(1f, 0f, 0f), new Vector3(0f, 1f, 0f), r * 1.15f, r * 0.12f, 1.1f, OcLinkGlow, OcCore, ShkSeed(fr, p.Id, 33), 0.8f * Mathf.Sin(climb * MathX.Pi) * fade, 16);
            uint s = ShkSeed(fr, p.Id, 21);
            if (Rand01(ref s) < 0.6f)
            {
                float a = Rand01(ref s) * MathX.Tau, z = tall * (0.3f + 0.6f * Rand01(ref s));
                V2 d = V2.FromAngle(a);
                Shk3Bolt(EfV(p.Disp + d * (r * 0.8f), z), EfV(p.Disp + d * (r * 2f), Mathf.Max(2f, z + r * (1.4f * Rand01(ref s) - 0.9f))), 4f, 3f, s, OcLinkGlow, OcCore, 1.2f, fade, 0, 0.4f);
            }
            EfEnd();
        }

        // ---- the Arc Cannon

        void ArcBall3D(Effect fx)
        {
            float dur = Mathf.Max(0.05f, fx.Dur), age = fx.T, R = Game.CannonBallR;
            if (age >= dur)
                return;
            V2 at = Game.ArcBallAt(fx.Pos, fx.Pos2, age, dur), dir = (fx.Pos2 - fx.Pos).Normalized(), side = dir.Orthogonal();
            float grow = EaseOut3(Mathf.Clamp01(age / 0.14f)), r = R * grow, z = R + 3f + 1.5f * Mathf.Sin(age * 17f), rolled = at.DistanceTo(fx.Pos) / R;
            int bf = Mathf.FloorToInt(age * 20f), whose = (int)(fx.Pos.X * 3f + fx.Pos.Y);
            Vector3 c = EfV(at, z), f = EfV(dir, 0f), x = EfV(side, 0f), up = Vector3.forward;

            // On the floor: its light, and the way it came still burning.
            GlowDisc(at, R * 3.2f, AcHalo, 0.5f * grow);
            for (int i = 1; i <= 16; i++)
            {
                float back = age - i * 0.03f;
                if (back >= 0f)
                    GlowDisc(Game.ArcBallAt(fx.Pos, fx.Pos2, back, dur), R * (1.25f - i * 0.045f), AcTrail, 0.24f * (1f - i / 17f));
            }

            EfBegin(at, z);
            for (int i = 0; i < 5; i++)  // arcs left jumping along that way
            {
                uint s = ShkSeed(bf, whose + i, 41);
                float back = age - 0.05f - 0.09f * i, on = 1f - i / 5f;
                if (back < 0f || FxCalm && i > 1)
                    break;
                V2 m = Game.ArcBallAt(fx.Pos, fx.Pos2, back, dur);
                Vector3 a = EfV(m + side * (R * (Rand01(ref s) * 1.6f - 0.8f)), 1.5f), b = EfV(m - dir * (18f + 16f * Rand01(ref s)) + side * (R * (Rand01(ref s) * 1.6f - 0.8f)), 1.5f);
                Shk3Bolt(a, b, 5f, 8f + 10f * Rand01(ref s), s, AcBolt, AcFlash, 1.2f, 0.8f * on);
            }
            for (int i = 4; i >= 1; i--)  // its light, trailing at its own height
            {
                float back = age - i * 0.035f;
                if (back >= 0f)
                    EfPuff(Game.ArcBallAt(fx.Pos, fx.Pos2, back, dur), z, r * (1.15f - 0.16f * i), AcTrail.WithAlpha(0.2f - 0.035f * i));
            }
            for (int i = 0; i < (FxCalm ? 1 : 3); i++)  // bolts down to the floor round it
            {
                uint s = ShkSeed(bf, whose + i, 43);
                float a = Rand01(ref s) * MathX.Tau;
                Vector3 end = EfV(at + V2.FromAngle(a) * (R * (1.3f + 1.1f * Rand01(ref s))), 1.5f);
                Shk3Bolt(c + (end - c) * 0.4f, end, 7f, 6f, s, AcBolt, Rgba.White, 1.7f, grow, 1, 0.5f);
                Shk3Bite(end, 17f, AcHalo, 0.6f);
            }
            EfPuff(at, z, r * 2f, AcHalo.WithAlpha(0.2f));
            EfBall(at, z, r, AcHalo.WithAlpha(0.26f), 20);
            EfPuff(at, z, r * 0.8f, AcInner.WithAlpha(0.2f));
            EfBall(at, z, r * 0.3f * (1f + 0.08f * Mathf.Sin(age * 30f)), Rgba.White, 16);
            for (int i = 0; i < 3; i++)  // hoops of lightning over it, turning over as it rolls
            {
                float a = -rolled + i * MathX.Tau / 6f, b = 0.45f * (i - 1);
                Vector3 e1 = f * Mathf.Cos(a) + up * Mathf.Sin(a), e2 = (x + (f * -Mathf.Sin(a) + up * Mathf.Cos(a)) * b).normalized;
                Shk3Hoop(c, e1, e2, r, r * 0.09f, 1.6f, AcBolt, AcFlash, ShkSeed(bf, whose + i, 45), 1f, 18);
            }
            for (int i = 0; i < 6; i++)  // arcs from its core out through its skin
            {
                uint s = ShkSeed(bf, whose + i, 47);
                float a = Rand01(ref s) * MathX.Tau, v = Rand01(ref s) * 2f - 1f, h = Mathf.Sqrt(1f - v * v);
                Vector3 way = new Vector3(Mathf.Cos(a) * h, Mathf.Sin(a) * h, v) * r;
                Shk3Bolt(c + way * 0.35f, c + way * (0.85f + 0.5f * Rand01(ref s)), 4f, 0f, s, AcBolt, Rgba.White, 1.2f, 0.9f, 0, 0.4f);
            }
            EfEnd();
        }

        void ArcBurst3D(Effect fx)
        {
            float T = fx.T, R = fx.Radius, k = Mathf.Clamp01(T / 0.35f), e = EaseOut3(k), z0 = Game.CannonBallR;
            int bf = Mathf.FloorToInt(T * 20f), whose = (int)(fx.Pos.X * 3f + fx.Pos.Y);
            V2 o = fx.Pos;
            Vector3 c = EfV(o, z0);

            GlowDisc(o, R * 1.2f, AcHalo, 0.5f * Mathf.Clamp01(1f - T / Game.CannonBurstFx));  // the floor stays lit
            float flash = Mathf.Clamp01(1f - T / 0.14f);
            if (flash > 0f)
                GlowDisc(o, R * 1.5f, AcFlash, 0.7f * flash);

            EfBegin(o, z0);
            float ra = Mathf.Clamp01(1f - T / 0.6f);
            if (ra > 0f)  // the wave over the floor to its reach, a second one after it
            {
                EfWave(o, R * e, 6f + 30f * (1f - k) + 6f * ra, AcRing.WithAlpha(0.85f * ra), 48);
                Shk3Hoop(EfV(o, 3f), new Vector3(1f, 0f, 0f), new Vector3(0f, 1f, 0f), R * e, 3f, 2f, AcBolt, AcFlash, ShkSeed(bf, whose, 49), ra, 36);
                float e2 = EaseOut3(Mathf.Clamp01((T - 0.07f) / 0.4f));
                EfWave(o, R * 0.72f * e2, 16f * (1f - e2) + 4f, AcInnerRing.WithAlpha(0.5f * ra), 40);
            }
            float dome = Mathf.Clamp01(1f - T / 0.42f);
            if (dome > 0f)
            {
                float dr = R * (0.25f + 0.7f * e), dh = dr * 0.72f;
                EfDome(o, dr, dh, AcHalo.WithAlpha(0.34f * dome));
                int arcs = FxCalm ? 5 : 11;
                for (int i = 0; i < arcs; i++)  // lightning running down it from its top to the floor
                {
                    uint s = ShkSeed(bf, whose + i, 51);
                    float ang = MathX.Tau * (i + 0.7f * Rand01(ref s)) / arcs, u = 1f, w = 1.8f * (0.6f + 0.4f * dome);
                    Vector3 p = EfDomeAt(o, dr, dh, ang, u);
                    for (int j = 1; j <= 7; j++)
                    {
                        u = 1f - j / 7f;
                        ang += (Rand01(ref s) * 2f - 1f) * 0.24f;
                        Vector3 q = EfDomeAt(o, dr * (1f + 0.05f * (Rand01(ref s) * 2f - 1f)), dh, ang, u);
                        q.z = Mathf.Max(1.5f, q.z);
                        EfStick(p, q, w * 3.2f, w * 3.2f, AcBurstBolt.WithAlpha(0.32f * dome), AcBurstBolt.WithAlpha(0.32f * dome));
                        EfStick(p, q, w, w, Rgba.White.WithAlpha(dome), Rgba.White.WithAlpha(dome));
                        p = q;
                    }
                    Shk3Bite(p, 16f, AcBurstBolt, 0.6f * dome);
                }
            }
            float col = Mathf.Clamp01(1f - T / 0.26f);
            if (col > 0f && !FxCalm)  // the column out of its middle
            {
                EfPillar(o, 46f * col + 8f, 190f, AcHalo.WithAlpha(0.6f * col));
                EfPillar(o, 16f * col + 3f, 170f, AcFlash.WithAlpha(0.9f * col));
                for (int i = 0; i < 3; i++)
                {
                    uint s = ShkSeed(bf, whose + i, 53);
                    Vector3 top = c + new Vector3(50f * (Rand01(ref s) - 0.5f), 50f * (Rand01(ref s) - 0.5f), 120f + 60f * Rand01(ref s));
                    Shk3Bolt(EfV(o, 2f), top, 20f, 0f, s, AcBurstBolt, Rgba.White, 2.6f, col, 2, 0.3f);
                }
            }
            if (T < 0.45f)  // bolts leaping out over heads and down to the floor
            {
                float on = 1f - T / 0.45f;
                int bolts = FxCalm ? 5 : 9;
                for (int i = 0; i < bolts; i++)
                {
                    uint s = ShkSeed(bf, whose + i, 17);
                    float a = (i + 0.8f * (Rand01(ref s) - 0.5f)) / bolts * MathX.Tau, L = R * (0.7f + 0.35f * Rand01(ref s));
                    Vector3 end = EfV(o + V2.FromAngle(a) * L, 1.5f);
                    Shk3Bolt(c, end, 13f, 14f + 26f * Rand01(ref s), s, AcBurstBolt, Rgba.White, 2f, on, 1, 0.5f);
                    Shk3Bite(end, 18f, AcBurstBolt, 0.55f * on);
                }
                EfPuff(o, z0, 40f * on + 10f, AcFlash.WithAlpha(0.55f * on * on));
                EfBall(o, z0, 17f * on * on, Rgba.White.WithAlpha(on), 14);
            }
            if (!FxCalm && T < 0.7f)
                for (int i = 0; i < 20; i++)  // grit thrown up, glowing
                {
                    float a = i * 2.4f + Hash01(whose + i * 3.1f), g = Hash01(whose + i * 7.7f), u = T / (0.4f + 0.3f * g);
                    if (u < 1f)
                        EfShard(EfV(o + V2.FromAngle(a) * (R * (0.15f + 0.85f * g) * EaseOut3(u)), EfArcUp(u, z0, 24f + 42f * Hash01(whose + i * 5.3f))), 2f + 2.4f * g, T * 13f + i, (i % 2 == 0 ? AcBurstBolt : ShkLinkGlow).WithAlpha(0.9f * (1f - u * u)));
                }

            if (T < Game.CannonStun)  // the enemies it stunned stay caged in it
                foreach (var en in game.Enemies.Values)
                {
                    if (!ShkShowable(en) || en.Def.IsBoss || en.Def.Heavy || !en.Disp.WithinReach(o, R + en.Radius))
                        continue;
                    uint s = ShkSeed(ShkFrame(game.AnimT), en.Id, 19);
                    float lift = LiftOf(en), r = en.Radius, on = Mathf.Clamp01((Game.CannonStun - T) / 0.2f);
                    EfPuff(en.Disp, lift + r * 1.15f, r * 1.7f, AcHalo.WithAlpha(0.35f * on));
                    for (int j = 0; j < 2; j++)
                        Shk3Hoop(EfV(en.Disp, lift + r * (0.5f + 1.1f * j)), new Vector3(1f, 0f, 0f), new Vector3(0f, 1f, 0f), r * (1.3f - 0.15f * j), r * 0.2f, 1.4f, AcBolt, AcFlash, s + (uint)j * 7919u, 0.9f * on, 14);
                }
            EfEnd();
        }
    }
}
