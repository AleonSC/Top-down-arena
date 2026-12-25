using UnityEngine;

namespace Arena
{
    /// The Summoner's late Alts (Core/SummonerAlts.cs), drawn from their effects:
    ///   - FxKind.GolemRally (Pos where the Golem lands, Pos2 where it took off, Radius the taunt's reach, 0 for a second or third Golem):
    ///     its shadow and a dotted arc under the leap, a reticle where it will land, then the taunt rings and landing dust (the slam itself
    ///     is a TitanSlam, TitanLook.cs). The Golem's body is lifted off the floor while it flies (GolemRallyLift, from DrawTitan).
    ///   - FxKind.SeedBloom (Pos a seeded enemy, Pos2 you, Radius its size; Radius below 0: the call round you): a mote of light runs to
    ///     the seed, then a six-petal flower bursts open, pollen drifts up and a freed sprite rises.
    ///   - FxKind.TreantReplant (Pos the new spot, Pos2 the old, Radius the root reach): the Treant tears out (a hole, clods), a ridge
    ///     of earth runs under the floor, and a ring of thorny roots bursts out round the new spot.
    ///   - FxKind.RootSnare (Pos a rooted enemy, Radius its size, Dur the root): roots coil up round it and let go at the end.
    ///   - FxKind.WispNova (Pos where you cast it, Pos2 the wisp count and the ring's first angle, Radius the reach): a ring of pale
    ///     light races out with a streak behind every wisp.
    ///   - FxKind.ImpSacrifice (Pos you, Pos2.X the imps, Radius the reach): a hellfire burst: the flash, a ring of flame tongues
    ///     racing out to the reach, scorch and embers.
    public partial class ArenaApp
    {
        static readonly Rgba RallyStone = new Rgba(0.6f, 0.62f, 0.6f), RallyHot = new Rgba(0.9f, 1f, 1f);
        static readonly Rgba BloomPetal = new Rgba(0.72f, 1f, 0.55f), BloomCore = new Rgba(1f, 0.93f, 0.45f), BloomPollen = new Rgba(1f, 0.97f, 0.7f);
        static readonly Rgba ReplantDirt = new Rgba(0.36f, 0.25f, 0.14f), ReplantDirtLite = new Rgba(0.52f, 0.38f, 0.22f);
        static readonly Rgba ImpHot = new Rgba(1f, 0.85f, 0.45f), ImpDeep = new Rgba(0.55f, 0.06f, 0.04f);
        const float RallyArcHeight = 70f;

        static float SaH(float n) { float x = Mathf.Sin(n * 91.7f + 17.3f) * 43758.5453f; return x - Mathf.Floor(x); }
        static float SaEase(float k) { k = Mathf.Clamp01(k); return 1f - (1f - k) * (1f - k) * (1f - k); }

        /// The six looks' entries in the effect table (WorldEffects.cs BuildFxDraws).
        void SummonerAltFxDraws(FxDraw[] d)
        {
            d[(int)FxKind.GolemRally] = (fx, f, t) => DrawGolemRallyFx(fx);
            d[(int)FxKind.SeedBloom] = (fx, f, t) => DrawSeedBloomFx(fx, t);
            d[(int)FxKind.TreantReplant] = (fx, f, t) => DrawTreantReplantFx(fx);
            d[(int)FxKind.RootSnare] = (fx, f, t) => DrawRootSnareFx(fx, t);
            d[(int)FxKind.WispNova] = (fx, f, t) => DrawWispNovaFx(fx, t);
            d[(int)FxKind.ImpSacrifice] = (fx, f, t) => DrawImpSacrificeFx(fx, t);
        }

        // --- Golem Staff: Rally -------------------------------------------------------------------------------------------------------

        static float RallyPath(float k) => k * k * (3f - 2f * k);  // the same ease the host flies it on

        /// How high a Golem on a Rally leap is off the floor right now (0 when it isn't leaping): DrawTitan lifts its body by this.
        float GolemRallyLift(Minion m)
        {
            if (m.Kind != MinionKind.Golem)
                return 0f;
            foreach (var fx in FxOf(FxKind.GolemRally))
            {
                if (fx.Kind != FxKind.GolemRally || fx.T >= Game.RallyLeapT)
                    continue;
                float k = fx.T / Game.RallyLeapT;
                V2 at = V2.Lerp(fx.Pos2, fx.Pos, RallyPath(k));
                if (at.CloserThan(m.Disp, 70f))
                    return Mathf.Sin(k * Mathf.PI) * RallyArcHeight;
            }
            return 0f;
        }

        void DrawGolemRallyFx(Effect fx)
        {
            float age = fx.T, leap = Game.RallyLeapT;
            bool lead = fx.Radius > 0f;
            if (age < leap)
            {
                float k = age / leap, up = Mathf.Sin(k * Mathf.PI);
                V2 g = V2.Lerp(fx.Pos2, fx.Pos, RallyPath(k));
                // the arc it flies, as a dotted trail behind it
                for (int j = 0; j < 14; j++)
                {
                    float s = k * j / 13f;
                    V2 q = V2.Lerp(fx.Pos2, fx.Pos, RallyPath(s)) - new V2(0f, Mathf.Sin(s * Mathf.PI) * RallyArcHeight);
                    Circle(q, 2.5f + 1.5f * s / Mathf.Max(0.01f, k), Game.RallyColor.WithAlpha(0.15f + 0.45f * s / Mathf.Max(0.01f, k)), 8);
                }
                // its shadow: smaller and fainter the higher it is
                Ellipse(g + new V2(0f, 6f), 40f * (1f - 0.3f * up), 17f * (1f - 0.3f * up), new Rgba(0f, 0f, 0f, 0.5f - 0.15f * up));
                Ellipse(g + new V2(0f, 6f), 24f * (1f - 0.3f * up), 10f * (1f - 0.3f * up), new Rgba(0f, 0f, 0f, 0.35f));
                // where it will land: a reticle closing in
                float r = Game.RallySlam;
                Circle(fx.Pos, r, Game.RallyColor.WithAlpha(0.05f + 0.08f * k), 36);
                Arc(fx.Pos, r, 1.5f + 2f * k, Game.RallyColor.WithAlpha(0.3f + 0.5f * k), 48);
                for (int i = 0; i < 4; i++)
                {
                    float a = i * MathX.Tau / 4f + MathX.Pi / 4f + (1f - k) * 0.8f;
                    float rr = r * (1.45f - 0.45f * SaEase(k));
                    V2 dir = V2.FromAngle(a), side = dir.Orthogonal();
                    V2 tip = fx.Pos + dir * (rr - 4f);
                    Line(tip, tip + dir * 16f + side * 9f, 3f, RallyHot.WithAlpha(0.35f + 0.55f * k));
                    Line(tip, tip + dir * 16f - side * 9f, 3f, RallyHot.WithAlpha(0.35f + 0.55f * k));
                }
                if (lead)
                    Arc(fx.Pos, fx.Radius, 1f, Game.RallyColor.WithAlpha(0.18f * k), 48);
                return;
            }
            float a0 = age - leap, fade = 1f - Mathf.Clamp01(a0 / Mathf.Max(0.05f, fx.Dur - leap));
            // landing dust
            for (int i = 0; i < 14; i++)
            {
                float a = SaH(fx.Pos.X + i) * MathX.Tau, sp = 50f + 90f * SaH(i * 3.1f + fx.Pos.Y);
                V2 p = fx.Pos + V2.FromAngle(a) * (24f + sp * SaEase(a0 / 0.6f)) + new V2(0f, -18f * a0);
                Circle(p, (4f + 4f * SaH(i * 7.7f)) * (0.6f + 0.6f * a0), RallyStone.WithAlpha(0.45f * fade), 8);
            }
            if (!lead)
                return;
            // the taunt: two rings rolling out to its reach, chevrons on the rim pointing in
            for (int w = 0; w < 2; w++)
            {
                float wk = Mathf.Clamp01((a0 - w * 0.18f) / 0.4f);
                if (wk <= 0f)
                    continue;
                float rr = fx.Radius * SaEase(wk);
                Arc(fx.Pos, rr, 5f * (1f - wk) + 1.5f, (w == 0 ? RallyHot : Game.RallyColor).WithAlpha((1f - wk * 0.6f) * fade), 52);
            }
            Circle(fx.Pos, fx.Radius, Game.RallyColor.WithAlpha(0.07f * fade), 40);
            float pull = Mathf.Repeat(a0 * 1.6f, 1f);
            for (int i = 0; i < 10; i++)
            {
                float a = i * MathX.Tau / 10f + 0.3f;
                V2 dir = V2.FromAngle(a), side = dir.Orthogonal();
                V2 tip = fx.Pos + dir * (fx.Radius - 6f - 14f * pull);
                Rgba c = Game.RallyColor.WithAlpha(0.8f * fade * (1f - pull * 0.6f));
                Line(tip, tip + dir * 11f + side * 7f, 2.5f, c);
                Line(tip, tip + dir * 11f - side * 7f, 2.5f, c);
            }
        }

        // --- Sprite Staff: Bloom -----------------------------------------------------------------------------------------------------

        void DrawSeedBloomFx(Effect fx, float t)
        {
            float age = fx.T;
            if (fx.Radius < 0f)  // the call: a ring of pollen off the staff
            {
                float k = Mathf.Clamp01(age / fx.Dur), r = 18f + 52f * SaEase(k);
                Arc(fx.Pos, r, 3f * (1f - k) + 1f, BloomPetal.WithAlpha(0.8f * (1f - k)), 32);
                for (int i = 0; i < 12; i++)
                    Circle(fx.Pos + V2.FromAngle(i * MathX.Tau / 12f + k * 0.8f) * r, 2.2f, BloomPollen.WithAlpha(0.9f * (1f - k)), 6);
                return;
            }
            const float run = 0.12f;
            if (age < run)  // a mote of light runs from you to the seed
            {
                float k = age / run;
                V2 at = V2.Lerp(fx.Pos2, fx.Pos, SaEase(k));
                Line(V2.Lerp(fx.Pos2, fx.Pos, SaEase(Mathf.Max(0f, k - 0.35f))), at, 2.5f, BloomPollen.WithAlpha(0.6f));
                Circle(at, 7f, BloomPetal.WithAlpha(0.3f), 10);
                Circle(at, 3f, BloomPollen, 8);
                return;
            }
            float b = age - run, life = Mathf.Max(0.05f, fx.Dur - run), bk = Mathf.Clamp01(b / life), open = SaEase(b / 0.2f), fade = 1f - Mathf.Clamp01((bk - 0.45f) / 0.55f);
            float R = fx.Radius + 16f;
            Circle(fx.Pos, R * 1.25f * open, BloomPetal.WithAlpha(0.14f * fade), 24);
            Arc(fx.Pos, R * (0.6f + 0.9f * SaEase(b / 0.35f)), 2.5f * (1f - bk) + 0.5f, BloomPetal.WithAlpha(0.7f * fade * (1f - bk)), 28);
            // six petals open and turn a little
            float spin = fx.Pos.X * 0.01f + b * 0.6f;
            for (int i = 0; i < 6; i++)
            {
                V2 dir = V2.FromAngle(spin + i * MathX.Tau / 6f), side = dir.Orthogonal();
                float len = R * open, wdt = R * 0.32f * open;
                V2 c0 = fx.Pos + dir * (fx.Radius * 0.3f);
                if (EfCrystal(EfV(c0, 5f), EfV(c0 + dir * (len * 0.8f), 5f + len * (1.15f - 0.6f * open)), wdt * 0.62f, BloomPetal.Darkened(0.25f).WithAlpha(0.9f * fade), BloomPetal.WithAlpha(0.9f * fade), 0.55f, 0.35f, 0.45f, 4))
                    continue;  // (3D: they open from a bud)
                SetColor(BloomPetal.WithAlpha(0.85f * fade));
                Tri(c0, c0 + dir * (len * 0.55f) + side * wdt, c0 + dir * len);
                Tri(c0, c0 + dir * (len * 0.55f) - side * wdt, c0 + dir * len);
                Line(c0, c0 + dir * (len * 0.8f), 1.2f, BloomPollen.WithAlpha(0.7f * fade));
            }
            Circle(fx.Pos, (fx.Radius * 0.45f + 3f) * (0.5f + 0.5f * open), BloomCore.WithAlpha(fade), 14);
            // pollen drifting up
            for (int i = 0; i < 9; i++)
            {
                float a = SaH(i + fx.Pos.Y) * MathX.Tau, sp = 20f + 40f * SaH(i * 2.3f + fx.Pos.X);
                V2 p = fx.Pos + V2.FromAngle(a) * (sp * bk + R * 0.6f) + new V2(Mathf.Sin(t * 4f + i) * 3f, -35f * bk);
                if (Ef3D)
                {
                    EfBall(p + new V2(0f, 35f * bk), 8f + 40f * bk, 2f, BloomPollen.WithAlpha(0.9f * fade), 6);
                    continue;
                }
                Circle(p, 1.8f, BloomPollen.WithAlpha(0.9f * fade), 6);
            }
            // the freed sprite rises out of it
            V2 sprite = fx.Pos + new V2(Mathf.Sin(b * 9f) * 6f, -(10f + 46f * SaEase(b / 0.5f)));
            EfStand(fx.Pos);
            Circle(sprite, 9f, Kits.Get(MinionKind.Sprite).Color.WithAlpha(0.25f * fade), 12);
            Polygon(sprite, 5f, 4, b * 4f, Kits.Get(MinionKind.Sprite).Color.WithAlpha(fade));
            Line(sprite - new V2(3f, 0f), sprite + new V2(3f, 0f), 1.5f, Rgba.White.WithAlpha(fade));
            EfStandEnd();
        }

        // --- Treant Rod: Replant ---------------------------------------------------------------------------------------------------

        void DrawTreantReplantFx(Effect fx)
        {
            float age = fx.T, f = Mathf.Clamp01(age / fx.Dur);
            V2 from = fx.Pos2, to = fx.Pos, path = to - from;
            float dist = path.Length;
            V2 dir = dist > 1f ? path / dist : new V2(1f, 0f), side = dir.Orthogonal();
            // the old spot: torn up, clods thrown out
            float hole = 1f - Mathf.Clamp01(age / (fx.Dur * 0.9f));
            Ellipse(from, 22f, 12f, ReplantDirt.WithAlpha(0.7f * hole));
            Ellipse(from, 14f, 7f, new Rgba(0.1f, 0.06f, 0.03f, 0.8f * hole));
            for (int i = 0; i < 10; i++)
            {
                float a = SaH(i * 1.7f + from.X) * MathX.Tau, sp = 60f + 80f * SaH(i * 4.1f), k = Mathf.Clamp01(age / 0.55f);
                if (k >= 1f)
                    break;
                V2 p = from + V2.FromAngle(a) * (14f + sp * k) + new V2(0f, -90f * k + 160f * k * k);
                Circle(p, 3f + 2f * SaH(i * 9.3f), (i % 2 == 0 ? ReplantDirt : ReplantDirtLite).WithAlpha(1f - k), 6);
            }
            // a ridge of earth running under the floor to the new spot
            float head = SaEase(age / 0.22f);
            int bumps = Mathf.Max(3, (int)(dist / 18f));
            for (int i = 0; i <= bumps; i++)
            {
                float s = (float)i / bumps;
                if (s > head)
                    break;
                float since = (head - s) * 0.22f + Mathf.Max(0f, age - 0.22f), a = 1f - Mathf.Clamp01(since / 0.7f);
                V2 p = from + path * s + side * (Mathf.Sin(s * 11f) * 4f);
                Circle(p, 6f + 2f * SaH(i), ReplantDirtLite.WithAlpha(0.6f * a), 8);
                Circle(p - new V2(0f, 2f), 3f, ReplantDirt.WithAlpha(0.7f * a), 6);
            }
            if (age < 0.18f)
                return;
            // the new spot: a ring of thorny roots bursting out to the root reach
            float g = age - 0.18f, grow = SaEase(g / 0.3f), out_ = 1f - Mathf.Clamp01((f - 0.65f) / 0.35f);
            Circle(to, fx.Radius * grow, Game.ReplantColor.WithAlpha(0.1f * out_), 36);
            Arc(to, fx.Radius * grow, 3f * out_, Game.ReplantColor.WithAlpha(0.65f * out_), 48);
            for (int i = 0; i < 9; i++)
            {
                float a = i * MathX.Tau / 9f + SaH(i + to.X) * 0.3f;
                V2 d = V2.FromAngle(a);
                DrawRoot(to + d * 14f, d, (fx.Radius - 14f) * grow * (0.8f + 0.2f * SaH(i * 3.3f)), 8f, 5f, i * 1.3f, out_, true, true, true);
            }
            for (int i = 0; i < 12; i++)  // leaves shaken loose
            {
                float a = SaH(i * 5.9f + to.Y) * MathX.Tau, k = Mathf.Clamp01(g / 0.8f);
                V2 p = to + V2.FromAngle(a) * (20f + 70f * SaEase(k)) + new V2(0f, -30f * k);
                SetColor(RootLeaf.WithAlpha(0.9f * (1f - k)));
                V2 ld = V2.FromAngle(a + g * 5f);
                Tri(p + ld * 5f, p + ld.Orthogonal() * 2.5f, p - ld.Orthogonal() * 2.5f);
            }
        }

        void DrawRootSnareFx(Effect fx, float t)
        {
            float age = fx.T, grow = SaEase(age / 0.18f), left = fx.Dur - age, out_ = Mathf.Clamp01(left / 0.25f);
            float r = fx.Radius + 4f;
            float shake = left < 0.25f ? Mathf.Sin(t * 60f) * 1.5f : 0f;
            V2 c = fx.Pos + new V2(shake, 0f);
            Ellipse(c + new V2(0f, r * 0.55f), r * 1.15f, r * 0.45f, ReplantDirt.WithAlpha(0.45f * out_));
            // roots climb from the ground and coil round it
            for (int i = 0; i < 4; i++)
            {
                float a = i * MathX.Tau / 4f + 0.4f + fx.Pos.X * 0.01f;
                V2 d = V2.FromAngle(a);
                V2 foot = c + d * (r + 12f);
                DrawRoot(foot, (c - foot).Normalized(), 12f * grow, 5f, 2f, i, out_, false, false);
                float sweep = 2.2f * grow;
                Arc(c, r - 1f + i % 2 * 3f, 4.5f, RootBark.WithAlpha(out_), 14, a - sweep * 0.5f, sweep);
                Arc(c, r - 1f + i % 2 * 3f, 1.5f, RootBarkHi.WithAlpha(out_), 14, a - sweep * 0.5f, sweep);
                V2 bud = c + V2.FromAngle(a + sweep * 0.5f) * (r + 2f);
                Circle(bud, 2.5f * grow, RootLeaf.WithAlpha(out_), 6);
            }
        }

        // --- Wisp Lantern: Nova ----------------------------------------------------------------------------------------------------

        void DrawWispNovaFx(Effect fx, float t)
        {
            float age = fx.T, outT = fx.Radius / Game.WispSpeed, k = Mathf.Clamp01(age / outT), fade = 1f - Mathf.Clamp01((age - outT * 0.7f) / Mathf.Max(0.05f, fx.Dur - outT * 0.7f));
            int n = Mathf.Max(1, (int)(fx.Pos2.X + 0.5f));
            float r = fx.Radius * k;
            Rgba c = Game.WispNovaColor;
            if (age < 0.12f)  // the flash as they all let go
                Circle(fx.Pos, 30f * (1f - age / 0.12f) + 10f, Rgba.White.WithAlpha(0.5f * (1f - age / 0.12f)), 16);
            Circle(fx.Pos, r, c.WithAlpha(0.05f * fade), 48);
            Arc(fx.Pos, r - 5f, 12f, c.WithAlpha(0.1f * fade), 64);  // a soft glow inside the front
            Arc(fx.Pos, r, 3f * fade + 1f, c.WithAlpha(0.85f * fade), 64);
            Arc(fx.Pos, r * 0.9f, 1.5f, c.WithAlpha(0.3f * fade), 64);
            for (int i = 0; i < 24; i++)  // motes riding the front
            {
                float a = i * MathX.Tau / 24f + SaH(i) * 0.2f, rr = r - 4f - 10f * SaH(i * 3.7f);
                Circle(fx.Pos + V2.FromAngle(a) * rr, 1.6f + SaH(i * 1.3f), Rgba.White.WithAlpha(0.7f * fade * (0.5f + 0.5f * Mathf.Sin(t * 14f + i))), 6);
            }
            for (int i = 0; i < n; i++)
            {
                V2 d = V2.FromAngle(fx.Pos2.Y + MathX.Tau * i / n), side = d.Orthogonal();
                V2 tip = fx.Pos + d * r;
                for (int s = 0; s < 3; s++)  // a streak behind each wisp, brighter toward it
                {
                    float s0 = Mathf.Max(20f, r - 150f + 50f * s), s1 = Mathf.Max(20f, r - 100f + 50f * s);
                    Line(fx.Pos + d * s0, fx.Pos + d * Mathf.Min(r, s1), 6f - s, c.WithAlpha((0.06f + 0.12f * s) * fade));
                }
                Line(fx.Pos + d * Mathf.Max(20f, r - 90f), tip, 1.5f, c.WithAlpha(0.7f * fade));
                Circle(tip, 9f, c.WithAlpha(0.25f * fade), 12);
                Line(tip - d * 7f, tip + d * 7f, 1.5f, Rgba.White.WithAlpha(0.9f * fade));
                Line(tip - side * 7f, tip + side * 7f, 1.5f, Rgba.White.WithAlpha(0.9f * fade));
            }
        }

        // --- Imp Caller: Sacrifice -------------------------------------------------------------------------------------------------

        void DrawImpSacrificeFx(Effect fx, float t)
        {
            float age = fx.T, f = Mathf.Clamp01(age / fx.Dur), wave = SaEase(age / 0.25f), fade = 1f - f;
            int n = Mathf.Max(1, (int)(fx.Pos2.X + 0.5f));
            Rgba imp = Game.SacrificeColor;
            // scorch, then the flash
            Circle(fx.Pos, fx.Radius * wave, ImpDeep.WithAlpha(0.35f * fade), 40);
            if (age < 0.14f)
            {
                float fk = age / 0.14f;
                Circle(fx.Pos, 26f + 50f * fk, ImpHot.WithAlpha(0.8f * (1f - fk)), 20);
                Circle(fx.Pos, 14f + 20f * fk, Rgba.White.WithAlpha(0.8f * (1f - fk)), 14);
            }
            // the ring of flame racing out, tongues licking outward
            float r = fx.Radius * wave;
            Arc(fx.Pos, r, 7f * (1f - f) + 1f, imp.WithAlpha(0.9f * fade), 56);
            Arc(fx.Pos, r - 3f, 2.5f * (1f - f), ImpHot.WithAlpha(0.9f * fade), 56);
            int tongues = 10 + 2 * n;
            for (int i = 0; i < tongues; i++)
            {
                float a = i * MathX.Tau / tongues + SaH(i) * 0.2f, fl = 0.6f + 0.4f * Mathf.Sin(t * 30f + i * 2.1f);
                V2 d = V2.FromAngle(a), side = d.Orthogonal();
                V2 b0 = fx.Pos + d * r;
                float h = (14f + 3f * n) * fl * (1f - f);
                SetColor(imp.WithAlpha(0.85f * fade));
                Tri(b0 - side * 6f, b0 + side * 6f, b0 + d * h + side * (Mathf.Sin(t * 20f + i) * 3f));
                SetColor(ImpHot.WithAlpha(0.8f * fade));
                Tri(b0 - side * 3f, b0 + side * 3f, b0 + d * (h * 0.55f));
            }
            // embers flung out and rising
            for (int i = 0; i < 18; i++)
            {
                float a = SaH(i * 2.7f) * MathX.Tau, sp = 70f + 110f * SaH(i * 6.1f);
                V2 p = fx.Pos + V2.FromAngle(a) * (sp * SaEase(f * 1.4f)) + new V2(0f, -40f * f);
                Circle(p, 2.2f * (1f - f) + 0.6f, (i % 3 == 0 ? ImpHot : imp).WithAlpha(fade), 6);
            }
        }
    }
}
