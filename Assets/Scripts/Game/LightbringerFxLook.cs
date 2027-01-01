using UnityEngine;

namespace Arena
{
    /// The Lightbringer's light (Docs/LightbringerRework.md, picked from the Tools/Preview mockups):
    ///   - FxKind.LightShaft: a shaft of sunlight falling on a spot, or Noon's column of sun (the ring where it will fall shows
    ///     first), the wave, dust and motes where it lands, and the cracks of light left in the floor (LbFloor);
    ///   - Halo Turn's ring of light running out at the height of the blade, from FxKind.LightStep (LbHalo);
    ///   - the glint on the raised blade as Noon gathers;
    ///   - FxKind.SearingDawn: a sun bursting over the raised blade, its rays and the flash rolling out over the floor;
    ///   - Mercy's ward, "Hex plates" (DrawMercyPlates): six gold plates with a light running round them; the plate a shot strikes
    ///     flashes white and cracks;
    ///   - FxKind.LightMark: the heal burst and the ward snapping shut on an ally (DrawLightMark), and the sparks of a struck ward.
    /// The standing light is drawn from KtTrails (LbDraw, its covering and its additive layers), the floor's with the other floor
    /// marks; the plates and marks in the additive glow pass (DrawLightGlow), or the ordinary one when Visual effects are off.
    public partial class ArenaApp
    {
        static readonly Rgba LbHealHot = new Rgba(214f / 255f, 1f, 222f / 255f), LbWarm = new Rgba(1f, 0.93f, 0.68f), LbWhite = new Rgba(1f, 0.99f, 0.94f),
            LbSun = new Rgba(1f, 0.8f, 0.38f), LbDust = new Rgba(0.62f, 0.58f, 0.52f);

        static float LbRnd(float s) { double v = System.Math.Sin(s * 127.1 + 311.7) * 43758.5453; return (float)(v - System.Math.Floor(v)); }
        static float Lb01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
        static float LbEo(float t) { float m = 1f - t; return 1f - m * m * m; }
        static float LbRamp(float t, float a, float b) { float u = Lb01((t - a) / (b - a)); return u * u * (3f - 2f * u); }

        /// What a FxKind.LightShaft says: when it lands, whose it is, the strike (Game.LightShaftStrike...), and how long ago it landed.
        static void LbStrikeOf(Effect fx, out float delay, out int owner, out int kind, out float a)
        {
            int code = Mathf.RoundToInt(fx.Pos2.Y);
            delay = fx.Pos2.X; owner = code / 10; kind = code % 10; a = fx.T - delay;
        }

        /// Everything of the Lightbringer that stands in the air, from KtTrails: `glow` the additive layers, else the covering ones.
        void LbDraw(bool glow)
        {
            foreach (var fx in game.Effects)
            {
                if (fx.T >= fx.Dur)
                    continue;
                if (fx.Kind == FxKind.LightShaft)
                    LbStrike(fx, glow);
                else if (fx.Kind == FxKind.SearingDawn)
                    LbSunBurst(fx, glow);
                else if (fx.Kind == FxKind.LightStep)
                {
                    LbHalo(fx, glow);
                    LbRaiseGlint(fx, glow);
                }
            }
        }

        /// One shaft or column: the ring before the column, then the light falling and what it kicks up.
        void LbStrike(Effect fx, bool glow)
        {
            LbStrikeOf(fx, out float delay, out int owner, out int kind, out float a);
            bool column = kind >= Game.LightColumnStrike;
            Player p;
            if (a < 0f && game.Players.TryGetValue(owner, out p) && (p.Parrying || p.Downed))  // cancelled before it fell
            {
                fx.Dur = fx.T;
                return;
            }
            V2 c = fx.Pos;
            float r = fx.Radius;
            if (a < 0f)
            {
                if (!column || glow || a < -Game.ColumnMark)
                    return;
                float u = 1f + a / Game.ColumnMark;
                EfBegin(c, 3f);
                EfWave(c, r, 5f, LbSun.WithAlpha(0.35f + 0.4f * u));
                EfWave(c, r * u, 8f, LbWarm.WithAlpha(0.55f));
                EfEnd();
                return;
            }
            if (column && !glow && owner == game.MyId && a < Time.deltaTime)  // your own column lands: the ground jumps
                Rattle(kind == Game.LightRadiantFx ? 16f : 12f, 0.22f);
            float life = column ? Game.ColumnLife : Game.ShaftLife;
            if (a < life)
                LbShaft(c, r, a, life, glow);
            if (a < 0.9f)
            {
                EfBegin(c, 6f);
                LbSlam(c, r, a, LbSeed(c), glow);
                EfEnd();
            }
        }

        static int LbSeed(V2 c) => Mathf.RoundToInt(c.X * 7f + c.Y * 13f) & 1023;

        /// A shaft of sunlight falling on a spot: it comes down from above, stands, and thins away.
        void LbShaft(V2 c, float r, float a, float life, bool glow)
        {
            float fall = Mathf.Clamp01(a / 0.06f), thin = 1f - KnUp(Mathf.Clamp01((a - life * 0.4f) / (life * 0.6f))), high = 460f, foot = high * (1f - fall);
            EfBegin(c, 40f);
            Vector3 bot = new Vector3(c.X, c.Y, Mathf.Max(2f, foot)), top = new Vector3(c.X, c.Y, high);
            float wide = r * 1.5f * (0.45f + 0.55f * thin) * (a < 0.12f ? 1f + 0.35f * (1f - a / 0.12f) : 1f);
            if (glow)
            {
                EfBar(bot, top, wide * 1.15f, wide * 0.7f, LbSun.WithAlpha(0.22f * thin), LbSun.WithAlpha(0f));
                if (fall >= 1f)
                    EfPuff(c, 8f, r * 1.1f, LbWarm.WithAlpha(0.45f * thin));
                EfEnd();
                return;
            }
            EfBar(bot, top, wide, wide * 0.65f, LbSun.WithAlpha(0.3f * thin), LbSun.WithAlpha(0f));
            EfBar(bot, top, wide * 0.55f, wide * 0.32f, LbWarm.WithAlpha(0.42f * thin), LbWarm.WithAlpha(0f));
            EfBar(bot, new Vector3(c.X, c.Y, high * 0.7f), wide * 0.2f * thin, wide * 0.1f, LbWhite.WithAlpha(0.85f * thin), LbWhite.WithAlpha(0f));
            if (fall >= 1f)
            {
                EfPuff(c, 3f, r * 0.9f, LbWarm.WithAlpha(0.3f * thin));
                EfWave(c, r * (0.85f + 0.15f * KnUp(a / 0.2f)), 13f * thin + 2f, LbSun.WithAlpha(0.9f * thin));
                EfWave(c, r * 0.55f, 7f * thin + 1f, LbWhite.WithAlpha(0.6f * thin));
                for (int i = 0; i < 16; i++)  // motes rising in it
                {
                    float f = Mathf.Repeat(a * 1.6f + i * 0.383f, 1f), g = i * 2.4f + a * 2f, rr = r * (0.25f + 0.7f * Mathf.Abs(EfNoise(i * 7)));
                    EfBall(c + V2.FromAngle(g) * rr, 4f + 110f * f, 1.9f * (1f - f), LbWarm.WithAlpha(thin * Mathf.Sin(MathX.Pi * f)), 6);
                }
            }
            EfEnd();
        }

        /// What stands up off the floor where it lands: light, a wave, dust, motes.
        void LbSlam(V2 c, float r, float a, int seed, bool glow)
        {
            float u = Mathf.Clamp01(a / 0.34f), grow = KnUp(u), fade = 1f - u;
            if (glow)
            {
                if (u < 1f)
                {
                    EfPuff(c, 8f, Mathf.Min(r, 90f) * (0.45f + 0.4f * grow), LbSun.WithAlpha(0.6f * fade * fade));
                    EfWave(c, r * grow, 20f * fade + 3f, LbSun.WithAlpha(0.4f * fade));
                }
                return;
            }
            if (u < 1f)
            {
                EfWave(c, r * 1.03f * grow, 20f * fade + 4f, LbSun.WithAlpha(0.8f * fade));
                EfWave(c, r * grow, 9f * fade + 2f, Rgba.White.WithAlpha(0.9f * fade));
                if (a < 0.09f)
                    EfPuff(c, 10f, Mathf.Min(r, 90f) * 0.4f * (1f - a / 0.12f), LbWhite.WithAlpha(0.9f));
            }
            float spread = Mathf.Min(r, 100f);
            for (int i = 0; i < 12; i++)
            {
                float g = i * MathX.Tau / 12f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / (0.6f + 0.2f * EfNoise(seed + i)));
                if (v < 1f)
                    EfPuff(c + V2.FromAngle(g) * (spread * (0.3f + 0.7f * KnUp(v))), 4f + 14f * v, 6f + 9f * v, LbDust.WithAlpha(0.26f * (1f - v)));
            }
            for (int i = 0; i < 16; i++)
            {
                float g = i * MathX.Tau / 16f + 0.4f * EfNoise(seed + i * 7), v = a / 0.8f;
                if (v >= 1f)
                    continue;
                V2 q = c + V2.FromAngle(g) * (spread * (0.35f + 0.6f * KnUp(v)));
                EfBall(q, 6f + (40f + 30f * EfNoise(seed + i * 3)) * KnUp(v), 1.9f * (1f - v), LbWarm.WithAlpha(1f - v), 6);
            }
        }

        /// Cracks of light in the floor where a shaft or the column struck, cooling to dark ones.
        void LbFloor()
        {
            foreach (var fx in game.Effects)
            {
                if (fx.Kind != FxKind.LightShaft || fx.T >= fx.Dur)
                    continue;
                LbStrikeOf(fx, out _, out _, out _, out float a);
                if (a < 0f || a > 1.2f)
                    continue;
                LbCracks(fx.Pos, fx.Radius, a);
            }
        }

        /// The floor cracked `a` s ago by light `r` px wide (the Quarterstaff's Lantern Slam too).
        void LbCracks(V2 c, float r, float a)
        {
            if (a < 0f || a > 1.2f)
                return;
            int seed = LbSeed(c);
            float cool = Mathf.Clamp01(1f - (a - 0.6f) / 0.6f), grow = Mathf.Clamp01(a / 0.09f);
            for (int i = 0; i < 8; i++)
            {
                float g = i * MathX.Tau / 8f + 0.3f * EfNoise(seed + i), len = Mathf.Min(70f, r * 0.7f) * (0.75f + 0.3f * EfNoise(seed + i * 5)) * grow;
                V2 was = c;
                for (int k = 1; k <= 3; k++)
                {
                    V2 n = c + V2.FromAngle(g + 0.18f * EfNoise(seed + i * 9 + k)) * (len * k / 3f);
                    Line(was, n, 3.4f * (1f - 0.7f * k / 3f), new Rgba(0.03f, 0.03f, 0.05f, 0.8f * cool));
                    if (a < 0.6f)
                        Line(was, n, 1.6f * (1f - 0.7f * k / 3f), LbSun.WithAlpha(1f - a / 0.6f));
                    was = n;
                }
            }
        }

        static readonly float LbHaloAt = LightbringerMotion.Steps[Game.LightHalo - 1].Dur * LightbringerMotion.HaloHit;  // s: when Halo Turn lands

        /// Halo Turn's ring: a level band of light running out at the height of the blade, sparks riding on it.
        void LbHalo(Effect fx, bool glow)
        {
            int code = Mathf.RoundToInt(fx.Radius);
            float a = fx.T - LbHaloAt;
            Player p;
            if (code % 10 != Game.LightHalo || a > 0.5f || !game.Players.TryGetValue(code / 10, out p))
                return;
            if (a < 0f)
            {
                if (p.Parrying || p.Downed)  // cancelled before it ran out
                    fx.Dur = fx.T;
                return;
            }
            const float Z = 30f;
            float v = a / 0.5f, r = (fx.Pos2 - fx.Pos).Length * (0.3f + 0.7f * KnUp(v * 1.5f)), fade = 1f - v * v;
            V2 c = p.Disp;
            EfBegin(c, Z);
            if (glow)
                EfWave(c, r, 20f * fade + 2f, LbSun.WithAlpha(0.5f * fade), 56, 0f, MathX.Tau, 0.1f, Z - 6f);
            else
            {
                EfWave(c, r, 11f * fade + 1f, LbSun.WithAlpha(0.9f * fade), 56, 0f, MathX.Tau, 0.1f, Z);
                EfWave(c, r * 0.97f, 4f * fade + 1f, LbWhite.WithAlpha(0.95f * fade), 56, 0f, MathX.Tau, 0.1f, Z + 3f);
                EfWave(c, r * 0.82f, 4f * fade, LbWarm.WithAlpha(0.5f * fade), 56, 0f, MathX.Tau, 0.1f, Z);
                for (int i = 0; i < 20; i++)
                {
                    float g = i * MathX.Tau / 20f + a * 3f;
                    EfBall(c + V2.FromAngle(g) * (r * (0.92f + 0.08f * EfNoise(i))), Z + 6f + 16f * v * Mathf.Abs(EfNoise(i * 3)), 2f * (1f - v), LbWarm.WithAlpha(fade), 6);
                }
            }
            EfEnd();
        }

        /// A glint at the raised point while Noon gathers.
        void LbRaiseGlint(Effect fx, bool glow)
        {
            int code = Mathf.RoundToInt(fx.Radius), id = code / 10, kind = code % 10;
            Player p;
            if (kind < Game.LightNoon || fx.T < 0.34f || fx.T >= 0.62f || !game.Players.TryGetValue(id, out p) || p.Parrying || p.Downed)
                return;
            float u = (fx.T - 0.34f) / 0.28f, k = Mathf.Sin(MathX.Pi * Mathf.Min(1f, u * 1.1f));
            V2 c = p.Disp + V2.FromAngle((fx.Pos2 - fx.Pos).Angle) * -4f;
            var w = new Vector3(c.X, c.Y, 96f);
            EfBegin(c, w.z);
            if (glow)
                EfPuff(c, w.z, 26f * k, LbSun.WithAlpha(0.6f));
            else
                for (int i = 0; i < 4; i++)
                {
                    float g = i * MathX.Pi / 2f + Time.time * 3f, len = (i % 2 == 0 ? 30f : 18f) * k;
                    var d = new Vector3(Mathf.Cos(g) * len, 0f, Mathf.Sin(g) * len);
                    EfBar(w, w + d, 4f * k, 0.3f, LbWhite, LbWarm.WithAlpha(0f));
                    EfBar(w, w - d, 4f * k, 0.3f, LbWhite, LbWarm.WithAlpha(0f));
                }
            EfEnd();
        }

        /// A sun bursting over the raised blade: a disc and its rays, and the flash rolling out over the floor.
        void LbSunBurst(Effect fx, bool glow)
        {
            float a = fx.T - Game.SearAt;
            if (a < 0f || a > 1.1f)
                return;
            int id = Mathf.RoundToInt(fx.Radius);
            Player p;
            game.Players.TryGetValue(id, out p);
            V2 floor = p != null ? p.Disp : fx.Pos, c = floor + V2.FromAngle((fx.Pos2 - fx.Pos).Angle) * 2f;
            if (!glow && id == game.MyId && a < Time.deltaTime)
                Rattle(10f, 0.22f);
            var w = new Vector3(c.X, c.Y, 118f);
            float grow = KnUp(a / 0.12f), fade = 1f - Mathf.Clamp01((a - 0.45f) / 0.65f);
            EfBegin(c, w.z);
            if (glow)
            {
                EfPuff(c, w.z, 74f * grow * fade, LbSun.WithAlpha(0.7f));
                if (a < 0.2f)
                    EfPuff(c, w.z, 170f * (a / 0.2f), LbWarm.WithAlpha(0.75f * (1f - a / 0.2f)));
            }
            else
            {
                for (int i = 0; i < 16; i++)
                {
                    float g = i * MathX.Tau / 16f + a * 0.9f, len = (i % 2 == 0 ? 100f : 60f) * grow * fade;
                    var d = new Vector3(Mathf.Cos(g), 0f, Mathf.Sin(g));
                    Vector3 from = w + d * (18f * grow), to = w + d * (18f + len);
                    if (to.z < 4f)
                        to.z = 4f;
                    EfBar(from, to, 7f * fade, 0.3f, LbWarm.WithAlpha(0.9f * fade), LbSun.WithAlpha(0f));
                }
                EfBall(c, w.z, 17f * grow * fade, LbSun, 20);
                EfBall(c, w.z + 1f, 11f * grow * fade, LbWhite, 16);
            }
            EfEnd();
            float v = a / 0.45f;
            if (v >= 1f)
                return;
            EfBegin(floor, 8f);
            EfWave(floor, Game.SearRadius * KnUp(v), (glow ? 34f : 26f) * (1f - v) + 4f, (glow ? LbSun : LbWhite).WithAlpha((glow ? 0.5f : 0.8f) * (1f - v)), 56);
            EfEnd();
        }

        /// Without the 3D view: a flat ring where a strike or the burst lands.
        void DrawLightShaftFlat(Effect fx)
        {
            if (Ef3D)
                return;
            LbStrikeOf(fx, out _, out _, out int kind, out float a);
            if (a >= 0f && a < 0.5f)
                Arc(fx.Pos, fx.Radius, 6f * (1f - a / 0.5f) + 1f, LbSun.WithAlpha(1f - a / 0.5f), 40);
            else if (a < 0f && kind >= Game.LightColumnStrike && a >= -Game.ColumnMark)
                Arc(fx.Pos, fx.Radius, 2f, LbSun.WithAlpha(0.6f), 40);
        }

        /// The Lightbringer's additive layers on players, from DrawGlowPass (Juice.cs).
        void DrawLightGlow()
        {
            foreach (var fx in game.Effects)
                if (fx.Kind == FxKind.LightMark && fx.T < fx.Dur)
                    DrawLightMark(fx);
            foreach (var p in game.Players.Values)
                DrawMercyPlates(p, Time.time);
        }

        // --- Mercy's ward: Hex plates ----------------------------------------------------------------------------------------

        /// The newest strike on this player's ward (FxKind.LightMark kind 3), or null.
        Effect MercyHitOf(int id)
        {
            Effect best = null;
            foreach (var fx in FxOf(FxKind.LightMark))
                if (fx.Kind == FxKind.LightMark && fx.T < fx.Dur && Mathf.RoundToInt(fx.Radius) == id && Mathf.RoundToInt(fx.Pos2.X) == 3 && (best == null || fx.T < best.T))
                    best = fx;
            return best;
        }

        /// Six gold plates round a warded player, a light running round them; the plate a shot strikes flashes white and cracks.
        void DrawMercyPlates(Player p, float t)
        {
            if (p.MercyT <= 0f || p.Downed)
                return;
            float since = Game.MercyTime - p.MercyT, fade = Mathf.Min(Lb01(since / 0.15f), Lb01(p.MercyT / 0.2f));
            float r = p.Def.BodyR + 10f, rot = t * 0.35f;
            int lit = Mathf.FloorToInt(t * 6f) % 6;
            var hit = MercyHitOf(p.Id);
            int hitPlate = -1;
            float hitK = 0f;
            if (hit != null && hit.T < 0.35f)
            {
                hitK = 1f - hit.T / 0.35f;
                hitPlate = Mathf.FloorToInt(Mathf.Repeat(hit.Pos2.Y - rot, MathX.Tau) / (MathX.Tau / 6f)) % 6;
            }
            V2 a = p.Disp;
            for (int i = 0; i < 6; i++)
            {
                float a0 = i / 6f * MathX.Tau + rot, a1 = a0 + MathX.Tau / 6f, gap = 0.06f, hk = i == hitPlate ? hitK : 0f;
                V2 p0 = a + V2.FromAngle(a0 + gap) * r, p1 = a + V2.FromAngle(a1 - gap) * r, q0 = a + V2.FromAngle(a0 + gap) * (r - 7f), q1 = a + V2.FromAngle(a1 - gap) * (r - 7f);
                float b = (i == lit ? 0.5f : 0.22f) + hk * 0.6f;
                SetColor(hk > 0f ? new Rgba(1f, 1f, 1f, b * fade) : LbLight.WithAlpha(b * fade));
                Quad(p0, p1, q1, q0);
                Line(p0, p1, 1.2f, LbHot.WithAlpha(0.7f * fade));
                if (hk > 0f)
                {
                    V2 mid = (p0 + p1) * 0.5f;
                    for (int c = 0; c < 3; c++)
                    {
                        float an = a0 + MathX.Tau / 12f + (c - 1) * 0.5f;
                        Line(mid, mid - V2.FromAngle(an) * 6f, 1f, new Rgba(1f, 1f, 1f, hk));
                    }
                }
            }
        }

        // --- Marks on allies -------------------------------------------------------------------------------------------------

        /// FxKind.LightMark: a heal burst (1), the ward snapping shut (2), or the sparks where a shot struck the ward (3).
        void DrawLightMark(Effect fx)
        {
            int id = Mathf.RoundToInt(fx.Radius), kind = Mathf.RoundToInt(fx.Pos2.X);
            Player p;
            game.Players.TryGetValue(id, out p);
            V2 a = p != null ? p.Disp : fx.Pos;
            float bodyR = p != null ? p.Def.BodyR : 14f;
            if (kind == 3)
            {
                float h = fx.T;
                if (h >= 0.25f)
                    return;
                V2 at = a + V2.FromAngle(fx.Pos2.Y) * (bodyR + 10f);
                for (int i = 0; i < 6; i++)
                {
                    V2 d = V2.FromAngle(LbRnd(i) * MathX.Tau);
                    float rr = 4f + h * 80f;
                    Line(at + d * rr, at + d * (rr + 6f), 1.5f, LbHot.WithAlpha(1f - h / 0.25f));
                }
                return;
            }
            float q = fx.T - fx.Pos2.Y;
            if (kind == 2)
            {
                if (q < 0f || q >= 0.5f)
                    return;
                float al = 1f - q / 0.5f, r = bodyR + 7f + 12f * (1f - LbEo(Lb01(q / 0.3f)));
                V2 prev = default(V2);
                for (int i = 0; i <= 6; i++)
                {
                    V2 pt = a + V2.FromAngle(i / 6f * MathX.Tau + MathX.Pi / 6f) * r;
                    if (i > 0)
                        Line(prev, pt, 3f * al + 1f, LbLight.WithAlpha(al));
                    prev = pt;
                }
                return;
            }
            if (q < 0f || q > 0.8f)
                return;
            bool big = fx.Color.A > 0.75f;
            float fa = 1f - q / 0.8f;
            if (q < 0.25f)
                Arc(a, 16f + q * (big ? 140f : 70f), 2.5f, LbHeal.WithAlpha(0.8f * (1f - q / 0.25f)), 40);
            for (int i = 0; i < (big ? 9 : 6); i++)  // little plus signs of light rising off them
            {
                float an = LbRnd(i + id * 7) * MathX.Tau, rr = 8f + LbRnd(i + 3) * 12f;
                float yy = a.Y + Mathf.Sin(an) * rr - q * (30f + LbRnd(i + 5) * 30f), xx = a.X + Mathf.Cos(an) * rr;
                Line(new V2(xx - 2.5f, yy), new V2(xx + 2.5f, yy), 1.6f, LbHealHot.WithAlpha(fa));
                Line(new V2(xx, yy - 2.5f), new V2(xx, yy + 2.5f), 1.6f, LbHealHot.WithAlpha(fa));
            }
        }
    }
}
