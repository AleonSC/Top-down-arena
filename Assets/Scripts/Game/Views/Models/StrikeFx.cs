using UnityEngine;

namespace Arena
{
    /// The DPS Soldier's Airstrike and Claymore in the 3D view: what they throw up (DpsSoldierFx.cs has the rest).
    ///   - Airstrike (AirDraw), from its one effect's age like AirstrikeLook.cs: the flare spitting sparks under a column of red smoke; the jet's burners,
    ///     wing-tip streaks and the dust it drags along the floor; each bomb a rolling fireball; then the lane standing in flames, lit as they fall.
    ///   - Claymore (ClayDraw): laser tripwires in the air that shoot out as it arms, a third sweeping between them, and a blast that is a fan of fire full of
    ///     steel balls.
    public partial class ArenaApp
    {
        static readonly Rgba AirHeat = new Rgba(1f, 0.45f, 0.14f);

        /// One of the Airstrike's bombs: its blast is drawn here, not as a grenade's.
        bool IsAirBoom(Effect boom)
        {
            if (!Pv3D || !IsGrenadeBoom(boom))
                return false;
            foreach (var fx in FxOf(FxKind.Airstrike))
            {
                V2 lane = fx.Pos2 - fx.Pos;
                float len = lane.Length;
                if (len < 1f)
                    continue;
                int i = Mathf.RoundToInt(((boom.Pos - fx.Pos).Dot(lane / len) - Game.AirFirstBomb) / Game.AirSpacing);
                if (i >= 0 && boom.Pos.CloserThan(fx.Pos + lane * (Game.AirBombAlong(i) / len), 4f) && Mathf.Abs(fx.T - Game.AirBombTime(i) - boom.T) < 0.3f)
                    return true;
            }
            return false;
        }

        bool AirOff(V2 p, float r, float tall) => PvOffScreen(p.X - r, p.Y - r, 0f, p.X + r, p.Y + r, tall, 0.05f);

        void AirDraw(bool glow)
        {
            foreach (var fx in FxOf(FxKind.Airstrike))
            {
                V2 lane = fx.Pos2 - fx.Pos;
                float len = lane.Length, age = fx.T;
                if (len < 1f)
                    continue;
                V2 dir = lane / len;
                int bombs = Game.AirBombCount(len), owner = Mathf.FloorToInt(fx.Radius / 10000f);
                if (fx.Color.A > 0.75f)
                    AirFlare(fx, fx.Pos + dir * (fx.Radius - owner * 10000f), owner, bombs > 0 ? Game.AirBombTime(bombs - 1) : Game.AirJetT, glow);
                AirFlames(fx.Pos, dir, len, age, bombs, glow);
                for (int i = 0; i < bombs; i++)
                {
                    V2 at = fx.Pos + dir * Game.AirBombAlong(i);
                    float a = age - Game.AirBombTime(i);
                    if (a > 1f || a < -Game.AirFall || AirOff(at, 130f, 150f))
                        continue;
                    if (a >= 0f)
                        AirBlast(at, Game.AirBombRadius, a, MdcSeed(at) + i * 31, glow);
                    else if (!glow)  // the streak it falls on
                    {
                        float u = 1f + a / Game.AirFall;
                        Vector3 p = Mdc3(at - dir * (50f * (1f - u)), 12f + (JetHeight - 14f) * (1f - u * u));
                        EfAir(60f);
                        EfStick(p - Mdc3(dir, -1.1f) * (46f * u), p, 0.4f, 7f, FragGold.WithAlpha(0f), FragFlash.WithAlpha(0.75f));
                        EfEnd();
                    }
                }
                float js = (age - Game.AirJetT) * Game.AirJetSpeed - Game.AirLead;
                if (age >= Game.AirJetT && js < len + 900f)
                    AirWake(fx.Pos, dir, js, len, glow);
            }
        }

        /// The flare: sparks off it in the air, then hissing under its smoke.
        void AirFlare(Effect fx, V2 at, int owner, float lastBomb, bool glow)
        {
            float age = fx.T, t = juiceClock;
            if (age < Game.AirFlareT)
            {
                if (!game.Players.TryGetValue(owner, out var p))
                    return;
                float u = age / Game.AirFlareT;
                System.Func<float, Vector3> way = q => Mdc3(V2.Lerp(p.Disp, at, q), Mathf.Lerp(34f, 6f, q) + 90f * Mathf.Sin(MathX.Pi * q));
                Vector3 head = way(u);
                EfAir(60f);
                if (glow)
                    EfPuff(DzV(head), head.z, 34f, AirRed.WithAlpha(0.8f));
                else
                {
                    for (int k = 0; k < 2; k++)
                    {
                        for (int i = 0; i <= 14; i++)
                        {
                            mdcBand.Add(way(Mathf.Lerp(u, Mathf.Max(0f, u - 0.5f), i / 14f)));
                            mdcBandCol.Add((k == 0 ? AirRed : FragFlash).WithAlpha((k == 0 ? 0.6f : 0.9f) * (1f - i / 14f)));
                        }
                        MdcBand(k == 0 ? 17f : 6f, 1f);
                    }
                    EfBall(DzV(head), head.z, 6.5f, FragFlash);
                }
                EfEnd();
                return;
            }
            float sa = age - Game.AirFlareT, k0 = Mathf.Clamp01(1f - (age - lastBomb - 0.4f) / 0.9f) * Mathf.Clamp01(sa / 0.1f);
            MdcFlash(Mdc3(at, 8f), sa, 34f, Vector3.right, AirRed, glow);
            MdcWave(at, 60f, sa, AirRed, glow);
            if (k0 <= 0f)
                return;
            EfBegin(at, 30f);
            if (glow)
                EfPuff(at, 10f, 40f + 7f * Mathf.Sin(t * 37f) + 5f * Mathf.Sin(t * 53f), AirRed.WithAlpha(0.75f * k0));
            else
            {
                for (int i = 0, n = DsN(22); i < n; i++)  // a column of smoke, leaning off and spreading as it climbs
                {
                    float u = Mathf.Repeat(sa * 0.6f + i / (float)n, 1f), g = i * 2.4f + sa;
                    if (sa * 1.3f < u)
                        continue;  // (not out of it yet)
                    V2 p = at + new V2(34f * u * u, 0f) + V2.FromAngle(g) * (3f + 13f * u);
                    EfPuff(p, 8f + 135f * u, 9f + 25f * u, AirSmoke.Mix(AirRed, 0.75f - 0.4f * u).WithAlpha(0.8f * k0 * (1f - u) * Mathf.Min(1f, u * 9f)));
                }
                EfBall(at, 7f, 5f, Rgba.White.WithAlpha(k0));
                for (int i = 0, n = DsN(14); i < n; i++)
                {
                    float u = Mathf.Repeat(t * 3.1f + EfNoise(i * 7), 1f), g = EfNoise(i * 11 + (int)(t * 3.1f + EfNoise(i * 7))) * MathX.Pi;
                    Vector3 d = new Vector3(Mathf.Cos(g) * 34f, Mathf.Sin(g) * 34f, 44f), q = Mdc3(at, 8f) + d * u;
                    q.z -= 30f * u * u;
                    EfStick(q, q + d * 0.16f, 2.4f * (1f - u), 0.6f, FragFlash.WithAlpha(k0 * (1f - u)), AirRed.WithAlpha(k0 * (1f - u)));
                }
            }
            EfEnd();
        }

        /// The jet going over, `js` px along the lane: its burners, the streaks off its wing tips, the dust dragged up under it.
        void AirWake(V2 from, V2 dir, float js, float len, bool glow)
        {
            V2 c = from + dir * js, side = dir.Orthogonal();
            EfBegin(c, JetHeight);
            if (js < len + 500f)
            {
                Vector3 tail = Mdc3(c - dir * 62f, JetHeight);
                if (glow)
                    EfPuff(DzV(tail - Mdc3(dir) * 14f), JetHeight, 26f, AirEngine.WithAlpha(0.6f));
                else
                {
                    EfTrail(q => tail - Mdc3(dir) * (130f * q), 12, 26f, 0.85f, 0.95f, juiceClock);
                    EfTrail(q => tail - Mdc3(dir) * (70f * q), 8, 13f, 1f, 1f, juiceClock);
                    for (int s = -1; s <= 1; s += 2)  // off its wing tips
                    {
                        Vector3 tip = Mdc3(c - dir * 10f + side * (s * 58f), JetHeight);
                        EfStick(tip - Mdc3(dir) * 300f, tip, 1f, 4.5f, Rgba.White.WithAlpha(0f), Rgba.White.WithAlpha(0.7f));
                    }
                }
            }
            EfEnd();
            if (glow)
                return;
            EfAir(10f);
            for (float s = 20f; s < len; s += fxReduced ? 90f : 45f)  // the dust
            {
                float a = (js - s) / Game.AirJetSpeed, u = a / 0.6f;
                if (a < 0f || u >= 1f)
                    continue;
                for (int k = -1; k <= 1; k += 2)
                    EfPuff(from + dir * (s + 30f * u) + side * (k * (16f + 74f * KnUp(u))), 6f + 16f * u, 9f + 15f * u, MdcDust.WithAlpha(0.34f * (1f - u)));
            }
            EfEnd();
        }

        /// A bomb going off: white, then a ball of fire climbing out of itself and gone to smoke; slabs and sparks.
        void AirBlast(V2 at, float r, float a, int seed, bool glow)
        {
            float u = Mathf.Clamp01(a / 0.9f);
            EfBegin(at, 24f);
            if (glow)
            {
                float k = Mathf.Clamp01(1f - a / 0.45f);
                if (k > 0f)
                    EfPuff(at, 26f, r * (0.7f + 0.3f * (1f - k)), AirHeat.WithAlpha(0.6f * k * k));
                EfEnd();
                return;
            }
            EfDown();
            Circle(at, r * 0.62f * KnUp(a / 0.1f), BkInk.WithAlpha(0.5f * (1f - u)), 24);
            EfUp();
            if (a < 0.4f)
            {
                float v = a / 0.4f;
                EfWave(at, r * KnUp(v), 40f * (1f - v) + 3f, FragOrange.WithAlpha(0.9f * (1f - v)));
                EfWave(at, r * 0.95f * KnUp(v), 17f * (1f - v) + 2f, FragFlash.WithAlpha(1f - v));
            }
            for (int i = 0, n = DsN(7); i < n; i++)  // the fire, rolling up and out
            {
                float g = i * MathX.Tau / n + 0.5f * EfNoise(seed + i), o = KnUp(a / 0.5f), k = 0.8f + 0.25f * EfNoise(seed + i * 5), mid = i == 0 ? 0f : 1f;
                V2 p = at + V2.FromAngle(g) * (r * 0.46f * o * k * mid);
                EfBillow(Mdc3(p, 12f + (i == 0 ? 74f : 42f) * o * k + 20f * u), r * (0.2f + (i == 0 ? 0.22f : 0.13f) * o), Mathf.Clamp01(1.05f - a / 0.5f), a < 0.25f ? 0.95f : 0.95f * Mathf.Clamp01(1f - (a - 0.25f) / 0.4f), a * 2f + i, seed + i);
            }
            if (a < 0.3f)  // jets of it
            {
                float v = a / 0.3f;
                EfSolidAt(at);
                Vector3 root = EfCam(Mdc3(at, 6f));
                for (int i = 0, n = DsN(7); i < n; i++)
                {
                    float g = (i + 0.4f * EfNoise(seed + i * 3)) * MathX.Tau / n;
                    Vector3 way = EfCam(Mdc3(at + V2.FromAngle(g) * (r * 0.95f * KnUp(v)), 30f + 60f * KnUp(v) * (0.7f + 0.4f * EfNoise(seed + i * 7)))) - root;
                    EfTongue(root, way, r * 0.3f * (1f - 0.5f * v), 0.1f, 0.95f - 0.4f * v, 1f - v * v, a * 2f, seed + i, 6);
                }
                EfSolidDone();
            }
            if (a < 0.09f)
                EfPuff(at, 24f, r * 0.5f * (1f - a / 0.14f), Rgba.White);
            for (int i = 0, n = DsN(9); i < n; i++)
            {
                float g = i * MathX.Tau / n + 0.4f * EfNoise(seed + i * 7), sp = 0.8f + 0.3f * EfNoise(seed + i * 11), z = (290f * a - 430f * a * a) * (0.85f + 0.3f * EfNoise(seed + i * 17));
                if (z <= 0f)
                    continue;
                EfUp(z + 3f);
                EfRock(at + V2.FromAngle(g) * (r * (0.2f + 1.7f * a) * sp), 3f + 2f * sp, seed + i, new Rgba(0.09f, 0.08f, 0.1f), new Rgba(0.27f, 0.25f, 0.27f), new Rgba(0.6f, 0.52f, 0.48f), FragOrange.WithAlpha(0.7f), 1f);
            }
            EfEnd();
            MdcSparks(Mdc3(at, 14f), a, 0.65f, 18, 260f, 260f, FragGold, seed, 3.2f);
        }

        /// The lane in flames: each stretch lit by its own bomb, flaring high and settling, embers going up off it.
        void AirFlames(V2 from, V2 dir, float len, float age, int bombs, bool glow)
        {
            float end = Game.AirFireEnd(len), t = juiceClock;
            if (bombs == 0 || age < Game.AirBombTime(0) || age > end)
                return;
            V2 side = dir.Orthogonal();
            float step = fxReduced ? 44f : 22f, half = Game.AirFireHalf;
            EfAir(20f);
            int n = 0;
            for (float s = 12f; s < len; s += step, n++)
            {
                int near = Mathf.Clamp(Mathf.RoundToInt((s - Game.AirFirstBomb) / Game.AirSpacing), 0, bombs - 1);
                float lit = age - Game.AirBombTime(near) - 0.12f, on = Mathf.Clamp01(lit / 0.15f) * Mathf.Clamp01((end - age) / (0.35f + 0.3f * ElRnd(n)));
                V2 p = from + dir * (s + 9f * EfNoise(n * 3)) + side * (half * 0.92f * (Mathf.Repeat(n * 0.618f, 1f) * 2f - 1f));
                if (on <= 0.02f || AirOff(p, 30f, 90f))
                    continue;
                float flare = 1f + 0.6f * Mathf.Clamp01(1f - lit / 0.5f), h = (62f + 24f * EfNoise(n * 7)) * flare * (0.35f + 0.65f * on), w = (36f + 9f * EfNoise(n * 11)) * (0.6f + 0.4f * on);
                if (glow)
                {
                    if (n % 2 == 0)
                        EfPuff(p, 16f, 42f, AirHeat.WithAlpha((0.2f + 0.05f * Mathf.Sin(t * 17f + n)) * on));
                    continue;
                }
                EfSolidAt(p);
                Vector3 lo = EfCam(Mdc3(p, 0.5f)), up = EfCam(Mdc3(p, h)) - lo;
                float f = 0.86f + 0.14f * Mathf.Sin(t * 12f + n * 2.3f), lean = 0.16f * EfNoise(n * 13);
                EfTongue(lo, up * f, w, lean, 0.68f, 0.85f * on, t, n * 1.7f, 7, true);
                EfTongue(lo, up * (0.58f * f), w * 0.55f, lean, 1f, 0.95f * on, t, n * 1.7f + 0.4f, 5, true);
                EfSolidDone();
                float e = Mathf.Repeat(t * 0.8f + ElRnd(n + 40), 1f);  // an ember
                Vector3 q = Mdc3(p + new V2(9f * Mathf.Sin(t * 3f + n), 0f), 34f + 100f * e);
                EfStick(q, q + new Vector3(2f * Mathf.Sin(t * 5f + n), 0f, 5f), 2.4f * (1f - e), 1f, FragGold.WithAlpha(on * (1f - e)), AirHeat.WithAlpha(on * (1f - e)));
            }
            EfEnd();
        }

        /// LightingLook.cs: the flare's, then the burning lane's (five along it).
        void AirstrikeLight(Effect fx)
        {
            V2 lane = fx.Pos2 - fx.Pos;
            float len = lane.Length, end = Game.AirFireEnd(len);
            int bombs = Game.AirBombCount(len);
            if (len < 1f || bombs == 0 || fx.T > end)
                return;
            float first = Game.AirBombTime(0);
            if (fx.T < first)
            {
                if (fx.Color.A > 0.75f && fx.T > Game.AirFlareT)
                    AddLight(fx.Pos + lane * (Mathf.Repeat(fx.Radius, 10000f) / len), 170f, 0.34f + 0.05f * Mathf.Sin(juiceClock * 37f), AirRed);
                return;
            }
            float on = Mathf.Clamp01((fx.T - Game.AirBombTime(bombs - 1)) / 0.3f) * Mathf.Clamp01((end - fx.T) / 0.5f);
            for (int i = 0; i < 5; i++)
                AddLight(fx.Pos + lane * ((i + 0.5f) / 5f), Mathf.Min(260f, len * 0.16f + 90f), (0.36f + 0.05f * Mathf.Sin(juiceClock * (13f + i) + i)) * on, FireLight);
        }

        // --- Claymore -----------------------------------------------------------------------------------------------------------------

        void ClayDraw(bool glow)
        {
            foreach (var z in game.Zones.Values)
                if (z.Kind == ZoneKind.Claymore && !AirOff(z.Pos, Game.ClaymoreTrigReach, 30f))
                    ClayBeams(z, glow);
            foreach (var fx in FxOf(FxKind.ClaymoreBlast))
                ClayBlast(fx, glow);
        }

        /// Its tripwires: run out as it arms, then a third sweeping between them; white hot on the fuse.
        void ClayBeams(Zone z, bool glow)
        {
            const float high = 12f;
            float age = z.Duration - z.T, t = game.AnimT, state = z.GuardFrac, half = Game.ClaymoreTrigHalf;
            bool armed = state >= Game.ClaymoreArmed, tripped = state >= Game.ClaymoreTripped;
            if (!glow && age < 0.5f)
            {
                MdcPuff(Mdc3(z.Pos, 3f), age, 26f, z.Id, false);
                MdcSparks(Mdc3(z.Pos, 4f), age, 0.35f, 8, 90f, 110f, ClayGold, z.Id * 7);
            }
            float since = age - Game.ClaymoreArm;
            if (armed && !tripped)
                MdcFlash(Mdc3(z.Pos, high), since, 26f, Mdc3(V2.FromAngle(z.Aim)), ClayRed, glow);
            EfBegin(z.Pos, high);
            bool on = Mathf.Repeat(t * 30f, 1f) < 0.5f;
            float reach = Game.ClaymoreTrigReach * (armed ? 1f : KnUp(state) * 0.999f);
            Rgba ink = armed ? ClayRed : ClayGold, core = tripped ? Rgba.White : ink.Mix(Rgba.White, 0.55f);
            float a = armed ? tripped ? 1f : 0.75f + 0.15f * Mathf.Sin(t * 23f) : 0.35f + 0.4f * state;
            for (int i = armed && !tripped ? -1 : 0; i < (tripped ? 5 : 2); i++)
            {
                float off = i < 0 ? half * 0.93f * Mathf.Sin(t * 2.4f + z.Id) : tripped ? half * (i - 2) * 0.5f : i == 0 ? -half : half, k = i < 0 ? 0.6f : 1f;
                Vector3 from = Mdc3(z.Pos, high), to = Mdc3(z.Pos + V2.FromAngle(z.Aim + off) * reach, high);
                if (glow)
                {
                    EfStick(from, to, 9f, 9f, ink.WithAlpha(0.3f * a * k), ink.WithAlpha(0.22f * a * k));
                    EfPuff(DzV(to), high, 8f, ink.WithAlpha(0.6f * a * k));
                    continue;
                }
                EfStick(from, to, 4.4f, 4.4f, ink.WithAlpha(0.5f * a * k), ink.WithAlpha(0.4f * a * k));
                EfStick(from, to, 1.5f, 1.5f, core.WithAlpha(a * k), core.WithAlpha(a * k));
                EfBall(DzV(to), high, 2.4f, core.WithAlpha(a * k), 7);
            }
            if (tripped && glow)
                EfPuff(z.Pos, high, on ? 34f : 20f, ClayRed.WithAlpha(0.9f));
            EfEnd();
        }

        /// The blast: a fan of fire out of the plate, the steel balls ahead of it, its front standing on the floor; smoke and a scorch after.
        void ClayBlast(Effect fx, bool glow)
        {
            float a = fx.T, aim = (fx.Pos2 - fx.Pos).Angle, half = Game.ClaymoreBlastHalf, reach = fx.Radius;
            V2 at = fx.Pos, f = V2.FromAngle(aim);
            int seed = MdcSeed(at);
            if (a > 1.2f)
                return;
            MdcFlash(Mdc3(at + f * 10f, 14f), a, 62f, Mdc3(f), FragOrange, glow);
            EfBegin(at, 14f);
            if (glow)
            {
                float k = Mathf.Clamp01(1f - a / 0.4f);
                for (int i = 0; i < 3 && k > 0f; i++)
                    EfPuff(at + f * (reach * (0.18f + 0.26f * i) * KnUp(a / 0.12f)), 18f, 30f + 20f * i, AirHeat.WithAlpha(0.55f * k * k));
                EfEnd();
                return;
            }
            EfDown();
            float cool = Mathf.Clamp01((1.2f - a) / 0.6f);
            for (int i = 0, n = DsN(15); i < n; i++)  // scorched streaks, hot for a moment
            {
                float g = aim + half * 0.96f * (2f * (i + 0.5f) / n - 1f), l = reach * (0.6f + 0.25f * EfNoise(seed + i * 3)) * KnUp(a / 0.12f);
                V2 d = V2.FromAngle(g), s = d.Orthogonal() * (4f + 2.5f * EfNoise(seed + i));
                SetColor(BkInk.WithAlpha(0.5f * cool));
                Quad(at + d * 12f, at + d * (l * 0.6f) + s, at + d * l, at + d * (l * 0.6f) - s);
                Line(at + d * 14f, at + d * (l * 0.8f), 2f, FragOrange.WithAlpha(0.8f * Mathf.Clamp01(1f - a / 0.6f)));
            }
            EfUp();
            if (a < 0.42f)
            {
                float v = a / 0.42f, r = reach * KnUp(a / 0.2f);
                EfWave(at, r, 46f * (1f - v) + 2f, FragOrange.WithAlpha(0.9f * (1f - v)), 24, aim - half, half * 2f, 0.5f);
                EfWave(at, r * 0.97f, 20f * (1f - v) + 2f, ClayHot.WithAlpha(1f - v), 24, aim - half, half * 2f, 0.5f);
            }
            for (int i = 0, n = DsN(19); i < n; i++)  // fire rolling out, then smoke
            {
                float g = aim + half * 0.94f * (2f * Mathf.Repeat((i + 0.5f) * 0.618f, 1f) - 1f), q = Mathf.Sqrt(0.06f + 0.94f * (i + 0.5f) / n), k = 0.55f + 0.45f * Mathf.Abs(EfNoise(seed + i * 7)), o = KnUp(a / (0.24f + 0.12f * k));
                EfBillow(Mdc3(at + V2.FromAngle(g) * (reach * 0.86f * q * o), 7f + 13f * k * o + 20f * a), 8f + 26f * k * (0.45f + 0.55f * q) * o, Mathf.Clamp01(1.05f - a / (0.3f + 0.2f * k)), a < 0.16f ? 0.9f : 0.9f * Mathf.Clamp01(1f - (a - 0.16f) / (0.24f + 0.22f * k)), a * 2f + i, seed + i);
            }
            if (a < 0.3f)
            {
                float v = a / 0.3f;
                EfSolidAt(at + f * 20f);
                Vector3 root = EfCam(Mdc3(at, 12f));
                for (int i = 0, n = DsN(13); i < n; i++)
                {
                    float g = aim + half * 0.97f * (2f * (i + 0.5f) / n - 1f), l = reach * (0.8f + 0.18f * EfNoise(seed + i * 9)) * KnUp(a / 0.13f);
                    EfTongue(root, EfCam(Mdc3(at + V2.FromAngle(g) * l, 20f + 14f * EfNoise(seed + i))) - root, 40f * (1f - 0.5f * v), 0.05f * EfNoise(seed + i * 2), 1f - 0.45f * v, 1f - v * v, a * 2f, seed + i, 8);
                }
                EfSolidDone();
            }
            for (int i = 0, n = DsN(44); i < n && a < 0.34f; i++)  // the balls, each to the end of its reach, then a spark
            {
                float g = aim + half * (2f * (i + 0.5f + 0.4f * EfNoise(seed + i)) / n - 1f), stop = reach * (0.94f + 0.12f * EfNoise(seed + i * 3)), go = 1700f * a, high = 14f + 12f * EfNoise(seed + i * 7);
                Vector3 d = Mdc3(V2.FromAngle(g)), o = Mdc3(at, high);
                if (go < stop + 90f)
                    EfStick(o + d * Mathf.Max(8f, go - 90f), o + d * Mathf.Min(stop, go), 0.4f, 3.2f, FragGold.WithAlpha(0f), Rgba.White);
                float s = (go - stop) / 1700f / 0.14f;
                if (s > 0f && s < 1f)
                    for (int k = -1; k <= 1; k++)
                    {
                        Vector3 w = Mdc3(V2.FromAngle(g + k * 0.8f), 0.5f), q = o + d * stop;
                        EfStick(q + w * (11f * s), q + w * (8f + 15f * s), 2.2f * (1f - s), 0.4f, Rgba.White.WithAlpha(1f - s), FragGold.WithAlpha(0f));
                    }
            }
            EfEnd();
            MdcSparks(Mdc3(at + f * 70f, 16f), a, 0.6f, 20, 220f, 190f, FragGold, seed, 3f);
        }
    }
}
