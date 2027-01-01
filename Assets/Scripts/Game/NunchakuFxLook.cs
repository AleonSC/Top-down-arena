using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// What the Nunchaku's moves throw up in the 3D view (Docs/NunchakuRework.md; both chucks: NunchakuLook.cs), crimson in the Storm and pale wind in the Windmill:
    ///   - the wake: each loose stick's own path through the air (NunSee, told by WeaponBlender.cs where it was drawn);
    ///   - the wheels as a guard (NunGuardLook): a rim round each, brighter the more shots it has turned round, and lit up as it turns one (FxKind.NunSwat);
    ///     and a streak on every shot going back out (NunBolts);
    ///   - in the air (NunDraw, both passes, from KtTrails) and on the floor (NunFloor, under everyone), by the step and its age. What belongs to a hit stays
    ///     where the Ninja stood as it landed (NunSpot), and nothing starts that a stance switch or the parry cut off (NunStopAt).
    public partial class ArenaApp
    {
        struct NunCut { public Vector3 In, Tip; public float T, E; public int Stance; }
        const float NunWakeLife = 0.15f;

        // --- The wake and the wheels -----------------------------------------------------------------------------------------------

        /// A stick has just been drawn here (`at`, along `x`, in the model's own space): if it's a loose one, one more point of its wake.
        void NunSee(Player p, WpItem w, Vector3 at, Vector3 x)
        {
            if (w.G == null || w.G.Name != "NunStick" || w.Sx == 1f)
                return;
            var v = NunViewOf(p);
            var path = v.Path[w.Sx > 1.00015f ? 1 : 0];
            float now = KtClock, u = w.Px / mU;
            if (path.Count > 0 && path[path.Count - 1].T > now)
                path.Clear();  // (the clock began again)
            if (path.Count > 0 && path[path.Count - 1].T >= now)
                return;
            Vector3 tip = M3W(at + x * (24f * u)), root = M3W(at);
            float e = 0f;
            if (path.Count > 0)
            {
                var l = path[path.Count - 1];
                float far = (tip - l.Tip).magnitude;
                if (far > 200f || now - l.T > 0.15f)  // (moved by something else, or not drawn for a while)
                    path.Clear();
                else
                    e = Mathf.Clamp01((far / Mathf.Max(0.004f, now - l.T) - 320f) / 650f);
            }
            path.Add(new NunCut { In = root, Tip = tip, T = now, E = e, Stance = p.NunStance });
            while (now - path[0].T > NunWakeLife)
                path.RemoveAt(0);
        }

        void NunWake(Player p, List<NunCut> path, bool glow)
        {
            const int Fine = 5;
            if (path.Count < 2 || KtClock - path[path.Count - 1].T > NunWakeLife)
                return;
            EfBegin(p.Disp);
            for (int i = 1; i < path.Count; i++)
            {
                NunCut a = path[Mathf.Max(0, i - 2)], b = path[i - 1], c = path[i], d = path[Mathf.Min(path.Count - 1, i + 1)];
                if (b.E + c.E < 0.02f)
                    continue;
                Rgba body = NunCol(c.Stance), edge = body.Mix(Rgba.White, 0.75f);
                Vector3 p0 = b.In, p1 = b.Tip;
                float ea = b.E * Mathf.Clamp01(1f - (KtClock - b.T) / NunWakeLife);
                for (int k = 1; k <= Fine; k++)
                {
                    float u = k / (float)Fine, e = Mathf.Lerp(b.E, c.E, u) * Mathf.Clamp01(1f - (KtClock - Mathf.Lerp(b.T, c.T, u)) / NunWakeLife);
                    Vector3 q0 = NodCurve(a.In, b.In, c.In, d.In, u), q1 = NodCurve(a.Tip, b.Tip, c.Tip, d.Tip, u);
                    EfSliceAt(new V2((p1.x + q1.x) * 0.5f, (p1.y + q1.y) * 0.5f));
                    Vector3 pi = Vector3.Lerp(p1, p0, ea), qi = Vector3.Lerp(q1, q0, e);  // (it thins toward the tip as it goes)
                    if (glow)
                        TmStrip(pi, qi, q1, p1, body.WithAlpha(0f), body.WithAlpha(0f), body.WithAlpha(0.5f * e), body.WithAlpha(0.5f * ea));
                    else
                    {
                        Vector3 pe = Vector3.Lerp(p0, p1, 1f - 0.16f * ea), qe = Vector3.Lerp(q0, q1, 1f - 0.16f * e);
                        TmStrip(pi, qi, q1, p1, body.WithAlpha(0.02f), body.WithAlpha(0.02f), body.WithAlpha(0.62f * e), body.WithAlpha(0.62f * ea));
                        TmStrip(pe, qe, q1, p1, edge.WithAlpha(0.3f * ea), edge.WithAlpha(0.3f * e), edge.WithAlpha(0.95f * e), edge.WithAlpha(0.95f * ea));
                    }
                    p0 = q0; p1 = q1; ea = e;
                }
            }
            EfEnd();
        }

        /// Where a hand's wheel is as it's drawn, and how much it spins as one (from NunHands).
        void NunWheel(Player p, NunView v, int h, NunArm m, Vector3 hand, float lag, bool link, V2 f, V2 sd, float u, float dt)
        {
            float side = h == 0 ? 1f : -1f, spin = p.NunStance == 1 ? Mathf.Clamp01((Mathf.Abs(lag) / NunLag - 850f) / 450f) : 0f;
            v.Wheel[h] += (spin - v.Wheel[h]) * (1f - Mathf.Exp(-dt * 16f));
            if (h == 1 && link)
                v.Wheel[h] = 0f;
            v.Rim[h] = (2f * NunStickLen + m.Chain) * (link ? 1.5f : 1f) * u * Mathf.Lerp(1f, Game.NunWide(p), 0.6f);
            Vector3 a = m.Way(side, 0f), b = m.Way(side, 90f);
            v.Hub[h] = Nv(NunAt(p.Disp, f, sd, u, hand), hand.z * u);
            v.AxisA[h] = new Vector3(f.X * a.x + sd.X * a.y, f.Y * a.x + sd.Y * a.y, a.z);
            v.AxisB[h] = new Vector3(f.X * b.x + sd.X * b.y, f.Y * b.x + sd.Y * b.y, b.z);
            v.Spun = DrawnFrame;
        }

        /// How lit up this player's wheels are by a shot just turned round.
        float NunLit(Player p)
        {
            float lit = 0f;
            foreach (var fx in FxOf(FxKind.NunSwat))
                if (fx.Kind == FxKind.NunSwat && Mathf.RoundToInt(fx.Radius) == p.Id)
                    lit = Mathf.Max(lit, 1f - fx.T / 0.16f);
            return lit;
        }

        void NunGuardLook(Player p, NunView v, bool glow)
        {
            const int N = 36;
            if (DrawnFrame - v.Spun > 2 || v.Wheel[0] + v.Wheel[1] < 0.03f)
                return;
            float load = Mathf.Clamp01(p.NunSwats / (float)Game.NunSwatCap), lit = NunLit(p), al = glow ? 0.06f + 0.1f * load + 0.2f * lit : 0.07f + 0.07f * load + 0.15f * lit;
            Rgba c = Game.NunWind.Mix(Rgba.White, 0.25f + 0.45f * lit);
            for (int h = 0; h < 2; h++)
            {
                float on = v.Wheel[h], r = v.Rim[h], wide = 1.1f + load + lit;
                if (on < 0.03f)
                    continue;
                EfBegin(p.Disp, 4f);
                Vector3 d0 = v.AxisA[h];
                for (int i = 1; i <= N; i++)
                {
                    float w = i * MathX.Tau / N;
                    Vector3 d1 = v.AxisA[h] * Mathf.Cos(w) + v.AxisB[h] * Mathf.Sin(w), p0 = v.Hub[h] + d0 * r, p1 = v.Hub[h] + d1 * r;
                    TmStrip(v.Hub[h] + d0 * (r * 0.45f), v.Hub[h] + d1 * (r * 0.45f), p1, p0, c.WithAlpha(0f), c.WithAlpha(0f), c.WithAlpha(al * on), c.WithAlpha(al * on));
                    if (!glow)
                        EfBar(p0, p1, wide, wide, c.WithAlpha(on * (0.38f + 0.4f * load)), c.WithAlpha(on * (0.38f + 0.4f * load)));
                    d0 = d1;
                }
                EfEnd();
            }
        }

        /// The shots on their way back: a streak on each.
        void NunBolts(bool glow)
        {
            foreach (var b in game.Bullets.Values)
            {
                if (b.Kind != Defs.ArcaneShot || ShotWeapon(b) != WeaponId.Nunchaku || b.Vel.IsZero)
                    continue;
                V2 at = b.Pos, d = b.Vel.Normalized();
                EfBegin(at, PvShotLift);
                NodLens(Nv(at - d * 40f, PvShotLift), Nv(at + d * 9f, PvShotLift), glow ? 11f : 5f, Game.NunWind.WithAlpha(glow ? 0.55f : 0.95f));
                if (!glow)
                    NodLens(Nv(at - d * 20f, PvShotLift), Nv(at + d * 9f, PvShotLift), 2.6f, Rgba.White);
                EfEnd();
            }
        }

        // --- By the step -----------------------------------------------------------------------------------------------------------

        /// How old this step's effect was when a switch or the parry cut it short (99: it wasn't).
        float NunStopAt(Effect fx, Player p)
        {
            if (nunViews.TryGetValue(unchecked(p.Id + pwSalt), out var v) && v.Cut == fx)
                return v.CutAt;
            float at = 99f;
            foreach (var o in FxOf(FxKind.NunStep))
                if (o.Kind == FxKind.NunStep && o.T < fx.T && Mathf.RoundToInt(o.Radius) / 100 == p.Id && NunchakuMotion.IsChange(NunCodeOf(o)))
                    at = Mathf.Min(at, fx.T - o.T);
            return at;
        }

        readonly Dictionary<Effect, V2[]> nunSpots = new Dictionary<Effect, V2[]>();
        readonly List<Effect> nunGone = new List<Effect>();

        /// Seconds since a moment of the step (less than 0: not yet, or it was cut off before it), and where the Ninja stood then (`k`: which of the step's).
        float NunSince(Effect fx, Player p, float stop, int k, float moment, out V2 o)
        {
            o = p.Disp;
            if (fx.T < moment || stop < moment)
                return -1f;
            if (!nunSpots.TryGetValue(fx, out var at))
                nunSpots[fx] = at = new V2[8];
            if (at[k].IsZero)
                at[k] = fx.T - moment < 0.12f ? p.Disp : fx.Pos;
            o = at[k];
            return fx.T - moment;
        }

        static int NunExtra(Effect fx, NunchakuMotion.Step s) => Mathf.Clamp(Mathf.RoundToInt((fx.Dur - s.Dur - s.Tail) / Game.NunAftershockDelay), 0, 9);

        /// The Nunchaku's wakes, wheels and bolts, and what its steps throw in the air, from KtTrails: `glow` the additive pass, else the world's.
        void NunDraw(bool glow)
        {
            bool any = false;
            foreach (var p in game.Players.Values)
            {
                if (p.Weapon.Id != WeaponId.Nunchaku || p.Downed || !nunViews.TryGetValue(unchecked(p.Id + pwSalt), out var v))
                    continue;
                any = true;
                NunGuardLook(p, v, glow);
                NunWake(p, v.Path[0], glow);
                NunWake(p, v.Path[1], glow);
            }
            if (!any)
                return;
            NunBolts(glow);
            foreach (var fx in FxOf(FxKind.NunSwat))
                if (fx.Kind == FxKind.NunSwat)
                    NunCrack(fx.Pos, new V2(1f, 0f), fx.T, 0.62f, Game.NunWind, glow);
            foreach (var fx in FxOf(FxKind.NunStep))
                if (fx.Kind == FxKind.NunStep && game.Players.TryGetValue(Mathf.RoundToInt(fx.Radius) / 100, out var p))
                    NunStepAir(fx, p, glow);
            if (!glow || nunSpots.Count == 0)
                return;
            nunGone.Clear();
            foreach (var s in nunSpots)
                if (s.Key.T >= s.Key.Dur || !game.Effects.Contains(s.Key))
                    nunGone.Add(s.Key);
            foreach (var fx in nunGone)
                nunSpots.Remove(fx);
        }

        void NunStepAir(Effect fx, Player p, bool glow)
        {
            V2 f = (fx.Pos2 - fx.Pos).Normalized(), o;
            float stop = NunStopAt(fx, p), far = (fx.Pos2 - fx.Pos).Length / p.Weapon.Reach, a;
            int code = NunCodeOf(fx);
            var s = NunchakuMotion.StepOf(code);
            if (s == null)
                return;
            bool on = fx.T < stop && NunFxOf(p.Id) == fx;  // (still at it)
            switch (code)
            {
                case 0:  // Double Snap
                    for (int k = 0; k < 2; k++)
                    {
                        a = NunSince(fx, p, stop, k, 0.155f + 0.14f * k, out o);
                        NunCrack(NodOn(o, f, 118f * far, k == 0 ? 6f : -6f), f, a, 1f, Game.NunCrimson, glow);
                    }
                    break;
                case 1: a = NunSince(fx, p, stop, 0, 0.26f, out o); NunGust(o, a, 128f * far, Game.NunCrimson, glow); break;
                case 2:  // Drumroll
                    for (int k = 0; k < 6; k++)
                    {
                        a = NunSince(fx, p, stop, k, 0.19f + 0.1f * k, out o);
                        NunBeatAir(NodOn(o, f, 80f * far, k % 2 == 0 ? 7f : -7f), a, k == 5 ? 1.6f : 1f, glow);
                    }
                    break;
                case 3:  // Thunderclap, and a wave more for each extra projectile
                    a = NunSince(fx, p, stop, 0, 0.4f, out o);
                    for (int k = 0; k <= NunExtra(fx, s) && a >= 0f; k++)
                        NunClap(NodOn(o, f, Game.NunAftershockOut * k, 0f), f, a - Game.NunAftershockDelay * k, far, k == 0, glow);
                    break;
                case 4:  // Hammerfall
                    a = NunSince(fx, p, stop, 1, 0.15f, out o);
                    NodDust(o, a, 1f, glow);
                    a = NunSince(fx, p, stop, 0, 0.55f, out o);
                    NunRing(NodOn(o, f, 66f, 0f), a, 122f * far, Game.NunCrimson, glow);
                    break;
                case 8: a = NunSince(fx, p, stop, 0, 0.19f, out o); NunGrind(NodOn(o, f, 76f * far, 6f), f, a, 0.25f, glow); break;
                case 9: a = NunSince(fx, p, stop, 0, 0.22f, out o); NunWall(o, f, a, far, glow); break;
                case 10:
                    if (on)
                        NunPullAir(p.Disp, fx.T - 0.14f, 0.66f, far, glow);
                    break;
                case 11:  // Long Link, and a split more for each extra projectile
                    a = NunSince(fx, p, stop, 0, 0.625f, out o);
                    for (int k = 0; k <= NunExtra(fx, s) && a >= 0f; k++)
                        NunSplitAir(o, f, a - Game.NunAftershockDelay * k, k == 0 ? 50f : 262f * far + Game.NunAftershockOut * (k - 1), 262f * far + Game.NunAftershockOut * k, glow);
                    break;
                case 12:  // Rotor
                    if (on)
                        NunLiftAir(p.Disp, fx.T - 0.12f, glow);
                    a = NunSince(fx, p, stop, 0, 0.74f, out o);
                    NunRing(o, a, 116f * far, Game.NunWind, glow);
                    break;
            }
        }

        /// Under everyone (from the floor's pass): cracks, dents and scores.
        void NunFloor()
        {
            if (!Ef3D)
                return;
            foreach (var fx in FxOf(FxKind.NunStep))
            {
                if (fx.Kind != FxKind.NunStep || !game.Players.TryGetValue(Mathf.RoundToInt(fx.Radius) / 100, out var p))
                    continue;
                V2 f = (fx.Pos2 - fx.Pos).Normalized(), o;
                float stop = NunStopAt(fx, p), far = (fx.Pos2 - fx.Pos).Length / p.Weapon.Reach, a;
                switch (NunCodeOf(fx))
                {
                    case 2:
                        for (int k = 0; k < 6; k++)
                        {
                            a = NunSince(fx, p, stop, k, 0.19f + 0.1f * k, out o);
                            NunBeat(NodOn(o, f, 80f * far, k % 2 == 0 ? 7f : -7f), a, k == 5 ? 1.6f : 1f);
                        }
                        break;
                    case 3: a = NunSince(fx, p, stop, 0, 0.4f, out o); NunFans(o, f, a, far); break;
                    case 4: a = NunSince(fx, p, stop, 0, 0.55f, out o); NunShock(NodOn(o, f, 66f, 0f), a, 122f * far, Game.NunCrimson); break;
                    case 8: a = NunSince(fx, p, stop, 0, 0.19f, out o); NunScore(NodOn(o, f, 30f, 6f), NodOn(o, f, 84f * far, 6f), a); break;
                    case 11:
                        a = NunSince(fx, p, stop, 0, 0.625f, out o);
                        for (int k = 0; k <= NunExtra(fx, NunchakuMotion.Windmill[3]) && a >= 0f; k++)
                            NunSplit(o, f, a - Game.NunAftershockDelay * k, k == 0 ? 58f : 262f * far + Game.NunAftershockOut * (k - 1), 262f * far + Game.NunAftershockOut * k);
                        break;
                    case 12: a = NunSince(fx, p, stop, 0, 0.74f, out o); NunShock(o, a, 116f * far, Game.NunWind); break;
                }
            }
        }

        // --- What they're made of (from a place on the floor, `a` seconds since; `f` the aim; `glow`: the additive pass) ------------------

        static readonly Rgba NunFloorInk = new Rgba(0.02f, 0.02f, 0.03f);

        /// The crack of a stick at the end of its chain: a small star, and sparks going on.
        void NunCrack(V2 c, V2 f, float a, float k, Rgba col, bool glow)
        {
            if (a < 0f || a > 0.2f)
                return;
            float u = a / 0.2f, r = k * (14f + 16f * NodOut(u));
            Vector3 m = Nv(c, 27f), up = new Vector3(0f, 0f, 1f), ac = new Vector3(0.4f * f.X - f.Y, 0.4f * f.Y + f.X, 0f).normalized, fw = new Vector3(f.X, f.Y, 0f);
            EfBegin(c, 27f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 d = i == 0 ? up : i == 1 ? ac : (i == 2 ? up + ac : up - ac).normalized * 0.6f;
                NodLens(m - d * r, m + d * r, (glow ? 7f : 3.4f) * (1f - u), (glow ? col : Rgba.White).WithAlpha((glow ? 0.5f : 0.95f) * (1f - u)));
            }
            NodLens(m, m + fw * (r * 1.7f), (glow ? 9f : 4.4f) * (1f - u), (glow ? col : col.Mix(Rgba.White, 0.5f)).WithAlpha(1f - u));
            EfPuff(c, 27f, k * 13f * (1f - u), (glow ? col : Rgba.White).WithAlpha(0.7f * (1f - u)));
            EfEnd();
        }

        /// The air the Coil throws out: a low ring, and streaks going round in it.
        void NunGust(V2 c, float a, float r, Rgba col, bool glow)
        {
            if (a < 0f || a > 0.42f)
                return;
            float u = a / 0.42f, f = 1f - u, rr = r * (0.5f + 0.48f * NodOut(u));
            EfBegin(c, 6f);
            EfWave(c, r * (0.45f + 0.55f * NodOut(u)), (glow ? 17f : 12f) * f, col.WithAlpha((glow ? 0.3f : 0.6f) * f));
            for (int k = 0; k < 6; k++)
            {
                float a0 = -a * 9f + k * MathX.Tau / 6f, z = 16f + 7f * (k % 3);
                Vector3 was = Nv(c + V2.FromAngle(a0) * rr, z);
                for (int i = 1; i <= 14; i++)
                {
                    float w = i / 14f, wide = (glow ? 5f : 2.4f) * (1f - w);
                    Vector3 q = Nv(c + V2.FromAngle(a0 + 0.8f * w) * rr, z);
                    EfBar(was, q, wide, wide, col.Mix(Rgba.White, 0.4f).WithAlpha(0.7f * f * (1f - w)), col.WithAlpha(0.5f * f * (1f - w)));
                    was = q;
                }
            }
            EfEnd();
            NodDust(c, a, 1.1f, glow);
        }

        /// A beat of the Drumroll: a dent with cracks in the floor ...
        void NunBeat(V2 c, float a, float k)
        {
            if (a < 0f || a > 0.5f)
                return;
            float f = Mathf.Clamp01((0.5f - a) / 0.35f), g = NodOut(a / 0.08f), hot = Mathf.Clamp01(1f - a / 0.3f);
            int id = (int)c.X;
            for (int i = 0; i < 5; i++)
            {
                float w = i * MathX.Tau / 5f + 0.5f * EfNoise(i + id);
                V2 m = c + V2.FromAngle(w) * (k * g * (8f + 3f * EfNoise(i * 3 + id))), e = m + V2.FromAngle(w + 0.7f * EfNoise(i * 7 + id)) * (k * g * (8f + 4f * EfNoise(i * 5 + id)));
                Line(c, m, 1.9f * k, NunFloorInk.WithAlpha(0.6f * f));
                Line(m, e, k, NunFloorInk.WithAlpha(0.5f * f));
                if (hot > 0f)
                    Line(c, m, k, Game.NunCrimson.WithAlpha(hot));
            }
        }

        /// ... and what jumps out of it.
        void NunBeatAir(V2 c, float a, float k, bool glow)
        {
            if (a < 0f || a > 0.34f)
                return;
            float u = a / 0.34f, f = 1f - u;
            EfBegin(c, 4f);
            EfWave(c, k * 34f * NodOut(u), (glow ? 14f : 10f) * f * k, Game.NunCrimson.WithAlpha((glow ? 0.35f : 0.65f) * f));
            if (a < 0.07f)
                EfPuff(c, 9f, k * 17f * (1f - a / 0.09f), (glow ? Game.NunCrimson : Rgba.White).WithAlpha(0.8f));
            for (int i = 0; i < 6 && !glow; i++)
            {
                V2 q = c + V2.FromAngle(i * 1.05f + c.X) * (6f + 26f * k * u);
                EfShard(Nv(q, Mathf.Max(1f, 4f + 70f * k * u * (1f - u))), 3f * k, a * 11f + i, NodStone);
            }
            EfEnd();
        }

        /// A slam: the cracks under it ...
        void NunShock(V2 c, float a, float r, Rgba col)
        {
            if (a < 0f || a > 1.1f)
                return;
            float f = Mathf.Clamp01((1.1f - a) / 0.6f), g = NodOut(a / 0.1f), hot = Mathf.Clamp01(1f - a / 0.5f);
            Rgba ink = NunFloorInk.WithAlpha(0.88f * f);
            for (int i = 0; i < 9; i++)
            {
                float w = i * MathX.Tau / 9f + 0.3f * EfNoise(i);
                V2 was = c;
                for (int k = 1; k <= 4; k++)
                {
                    w += 0.42f * EfNoise(i * 13 + k * 5);
                    V2 to = was + V2.FromAngle(w) * (g * r * (0.15f + 0.03f * EfNoise(i * 3 + k)));
                    float wide = 4.6f - k;
                    Line(was, to, wide, ink);
                    if (hot > 0f)
                        Line(was, to, wide * 0.4f, col.WithAlpha(hot * (1.1f - 0.2f * k)));
                    if (k == 2 && i % 2 == 0)
                        Line(to, to + V2.FromAngle(w + 0.8f) * (g * r * 0.12f), 1.5f, ink);
                    was = to;
                }
            }
            Circle(c, 9f * g, ink, 14);
        }

        /// ... and the ring it sends out, with stones thrown up.
        void NunRing(V2 c, float a, float r, Rgba col, bool glow)
        {
            if (a < 0f || a > 0.7f)
                return;
            float u = Mathf.Clamp01(a / 0.38f), f = 1f - u;
            EfBegin(c, 6f);
            EfWave(c, r * NodOut(u), (glow ? 34f : 26f) * f, col.WithAlpha((glow ? 0.35f : 0.7f) * f));
            if (!glow)
                EfWave(c, r * 0.97f * NodOut(u), 9f * f, Rgba.White.WithAlpha(0.8f * f));
            if (a < 0.11f)
                EfPuff(c, 10f, 38f * (1f - a / 0.14f), (glow ? col : Rgba.White).WithAlpha(0.85f * (1f - a / 0.11f)));
            for (int i = 0; i < 16 && !glow; i++)
            {
                float v = a / (0.5f + 0.14f * EfNoise(i));
                if (v < 1f)
                    NunRock(c + V2.FromAngle(i * 2.4f) * (10f + 62f * NodOut(v)), i, v, 96f, 3.4f, col);
            }
            EfEnd();
            NodDust(c, a, 1.5f, glow);
        }

        /// A stone thrown `high` up, `v` of the way through its flight.
        void NunRock(V2 at, int i, float v, float high, float small, Rgba col)
        {
            EfLevel(Mathf.Max(0.5f, 3f + high * v * (1f - v) * (1f + 0.4f * EfNoise(i * 3))));
            EfRock(at, i % 3 == 0 ? 6f : small, i * 1.7f, NodStoneDark, NodStone, NodStoneLite, col.WithAlpha(0.6f * (1f - v)), 1f);
        }

        /// A point of a crescent of air: `v` -1..1 along it, `back` behind its front, `z` high in its middle.
        static Vector3 NunBow(V2 o, float aim, float r, float half, float v, float back, float z)
        {
            float w = 1f - v * v;
            return Nv(o + V2.FromAngle(aim + v * half) * (r - back * w), 4f + z * (0.25f + 0.75f * w));
        }

        /// Thunderclap: what goes out ahead of the two sticks meeting: a star, hoops of air, and a fan of sparks (`first`: not a wave of an extra projectile).
        void NunClap(V2 o, V2 f, float a, float far, bool first, bool glow)
        {
            if (a < 0f || a > 0.6f)
                return;
            V2 c = NodOn(o, f, 102f * far, 0f);
            Rgba col = Game.NunCrimson;
            EfBegin(c, 28f);
            if (a < 0.14f && first)
            {
                float u = a / 0.14f;
                EfPuff(c, 28f, 46f * (1f - u), (glow ? col : Rgba.White).WithAlpha(0.95f * (1f - u)));
                for (int i = 0; i < 8; i++)
                {
                    float w = i * MathX.Pi / 8f, k = (i % 2 == 0 ? 64f : 38f) * (0.4f + 0.6f * NodOut(u)), x = 0.35f * Mathf.Sin(w * 2f) * k, y = Mathf.Cos(w) * k;
                    Vector3 d = new Vector3(f.X * x - f.Y * y, f.Y * x + f.X * y, Mathf.Sin(w) * k);
                    NodLens(Nv(c, 28f) - d, Nv(c, 28f) + d, (glow ? 9f : 4.5f) * (1f - u), (glow ? col : Rgba.White).WithAlpha(1f - u));
                }
            }
            for (int k = 0; k < 3; k++)  // the air it drives ahead: three crescents, one over another
            {
                const int N = 24;
                float b = a - 0.045f * k, u = b / 0.42f, fade = (1f - u) * (1f - 0.22f * k), r = (84f + 104f * NodOut(u)) * far, half = 0.5f + 0.34f * NodOut(u), al = (glow ? 0.35f : 0.6f) * fade;
                if (b < 0f || u > 1f)
                    continue;
                Rgba edge = (k == 0 ? Rgba.White : col.Mix(Rgba.White, 0.35f)).WithAlpha(0.9f * fade);
                for (int i = 0; i < N; i++)
                {
                    float v0 = -1f + 2f * i / N, v1 = -1f + 2f * (i + 1f) / N;
                    Vector3 p0 = NunBow(o, f.Angle, r, half, v0, 0f, 46f), p1 = NunBow(o, f.Angle, r, half, v1, 0f, 46f);
                    EfSliceAt(new V2(p0.x, p0.y));
                    TmStrip(NunBow(o, f.Angle, r, half, v0, 26f, 4f), NunBow(o, f.Angle, r, half, v1, 26f, 4f), p1, p0, col.WithAlpha(0f), col.WithAlpha(0f), col.WithAlpha(al), col.WithAlpha(al));
                    if (!glow)
                        EfBar(p0, p1, 4.5f * fade * (1f - v0 * v0) + 0.3f, 4.5f * fade * (1f - v1 * v1) + 0.3f, edge, edge);
                }
            }
            for (int i = 0; i < 18 && !glow; i++)
            {
                float v = a / (0.34f + 0.12f * EfNoise(i));
                if (v >= 1f)
                    continue;
                V2 d = V2.FromAngle(f.Angle + 0.75f * EfNoise(i * 3));
                float r = 20f + 130f * NodOut(v), z = EfNoise(i * 7) * v;
                EfBar(Nv(c + d * r, 26f + 22f * z), Nv(c + d * (r - 26f * (1f - v)), 26f + 18f * z), 2.6f * (1f - v), 0.3f, new Rgba(1f, 0.85f, 0.75f, 1f - v), col.WithAlpha(0f));
            }
            EfEnd();
            NodDust(c, a, 1.4f, glow);
        }

        /// Thunderclap: the scratches it blows in the floor.
        void NunFans(V2 o, V2 f, float a, float far)
        {
            if (a < 0f || a > 0.4f)
                return;
            float g = NodOut(a / 0.16f), fade = Mathf.Clamp01((0.4f - a) / 0.3f);
            for (int i = -3; i <= 3; i++)
            {
                V2 d = V2.FromAngle(f.Angle + i * 0.24f + 0.04f * EfNoise(i + 9)), from = o + d * (98f * far), to = o + d * ((98f + (44f + 16f * EfNoise(i + 20)) * g) * far);
                Line(from, to, 2.2f, NunFloorInk.WithAlpha(0.5f * fade));
                Line(from, to, 1.3f, Game.NunCrimson.WithAlpha(Mathf.Clamp01(1f - a / 0.45f)));
            }
        }

        /// The Buzzsaw biting: sparks thrown back off the rim for `dur` ...
        void NunGrind(V2 c, V2 f, float a, float dur, bool glow)
        {
            if (a < 0f || a > dur + 0.16f)
                return;
            EfBegin(c, 24f);
            if (a < dur)
                EfPuff(c, 24f, (glow ? 15f : 7f) * (0.8f + 0.3f * Mathf.Sin(a * 130f)), (glow ? Game.NunWind : Rgba.White).WithAlpha(0.75f));
            for (int i = 0; i < 40; i++)
            {
                float b = a - dur * i / 40f, v = b / (0.13f + 0.04f * EfNoise(i));
                if (v < 0f || v >= 1f)
                    continue;
                float x = -0.35f + 0.9f * EfNoise(i * 3), y = 0.9f * EfNoise(i * 5);
                Vector3 d = new Vector3(f.X * x - f.Y * y, f.Y * x + f.X * y, 0.55f + 0.5f * EfNoise(i * 7)).normalized, q = Nv(c, 24f) + d * (64f * v) - new Vector3(0f, 0f, 34f * v * v);
                EfBar(q, q - d * (15f * (1f - v)), (glow ? 4f : 2.2f) * (1f - v), 0.3f, (i % 3 == 0 ? Game.NunWind : new Rgba(1f, 0.88f, 0.55f)).WithAlpha(1f - v), new Rgba(1f, 0.6f, 0.3f, 0f));
            }
            EfEnd();
        }

        /// ... and the pair of scores it cuts in the floor.
        void NunScore(V2 a, V2 b, float t)
        {
            if (t < 0f || t > 0.9f)
                return;
            float f = Mathf.Clamp01((0.9f - t) / 0.6f);
            V2 to = V2.Lerp(a, b, NodOut(t / 0.16f)), side = (b - a).Normalized().Orthogonal() * 6f;
            for (int s = -1; s <= 1; s += 2)
            {
                Line(a + side * s, to + side * s, 3.6f, NunFloorInk.WithAlpha(0.8f * f));
                if (t < 0.4f)
                    Line(a + side * s, to + side * s, 1.3f, Game.NunWind.WithAlpha(1f - t / 0.4f));
            }
        }

        /// Gate: two walls of air going out from the middle.
        void NunWall(V2 o, V2 f, float a, float far, bool glow)
        {
            if (a < 0f || a > 0.36f)
                return;
            float u = a / 0.36f, fade = 1f - u;
            EfBegin(o, 6f);
            for (int k = 0; k < 3; k++)
            {
                float r = (56f + 78f * NodOut(u)) * far - 13f * k, z = 12f + 12f * k;
                Rgba col = (k == 0 && !glow ? Rgba.White : Game.NunWind).WithAlpha((glow ? 0.3f : 0.75f) * fade);
                Vector3 was = Nv(o + V2.FromAngle(f.Angle - 1.35f) * r, z);
                for (int i = 1; i <= 22; i++)
                {
                    float wide = (glow ? 11f : 5f) * fade * Mathf.Sin(MathX.Pi * (0.04f + 0.92f * i / 22f));
                    Vector3 q = Nv(o + V2.FromAngle(f.Angle - 1.35f + 2.7f * i / 22f) * r, z);
                    EfBar(was, q, wide, wide, col, col);
                    was = q;
                }
            }
            for (int i = 0; i < 14 && !glow; i++)
            {
                float v = Mathf.Min(1f, u * (1.1f + 0.3f * EfNoise(i)));
                EfPuff(o + V2.FromAngle(f.Angle - 1.3f + 2.6f * i / 13f) * ((60f + 74f * NodOut(v)) * far), 5f + 8f * v, 6f + 8f * v, NodDirt.WithAlpha(0.3f * (1f - v)));
            }
            EfEnd();
        }

        /// Crosswind: streaks and dust going round and in, for `dur`.
        void NunPullAir(V2 c, float a, float dur, float far, bool glow)
        {
            if (a < 0f || a > dur + 0.1f)
                return;
            float on = Mathf.Clamp01(a * 7f) * Mathf.Clamp01((dur + 0.1f - a) * 7f);
            EfBegin(c, 8f);
            for (int k = 0; k < 12; k++)
            {
                float v = Mathf.Repeat(a * 2.1f + k * 0.382f, 1f), r0 = (158f - 96f * v) * far, a0 = -a * 8f + k * 2.4f, z = 8f + 34f * Mathf.Repeat(k * 0.618f, 1f), fade = on * Mathf.Sin(MathX.Pi * v), wide = glow ? 7f : 3.4f;
                Rgba head = (k % 3 == 0 ? Rgba.White : Game.NunWind).WithAlpha((glow ? 0.25f : 0.7f) * fade);
                Vector3 was = Nv(c + V2.FromAngle(a0) * r0, z);
                for (int i = 1; i <= 14; i++)
                {
                    float w = i / 14f;
                    Vector3 q = Nv(c + V2.FromAngle(a0 + 0.85f * w) * (r0 + 20f * w), z);
                    EfBar(was, q, wide * (1f - w), wide * 0.9f * (1f - w), head, Game.NunWind.WithAlpha((glow ? 0.2f : 0.5f) * fade * (1f - w)));
                    was = q;
                }
            }
            for (int i = 0; i < 16 && !glow; i++)
            {
                float v = Mathf.Repeat(a * 1.7f + i * 0.31f, 1f);
                EfPuff(c + V2.FromAngle(-a * 6f + i * 1.9f) * ((150f - 90f * v) * far), 4f + 5f * v, 8f - 4f * v, NodDirt.WithAlpha(0.32f * on * Mathf.Sin(MathX.Pi * v)));
            }
            EfEnd();
        }

        /// Long Link: the line it leaves in the floor, from `from` to `to` ahead ...
        void NunSplit(V2 o, V2 f, float a, float from, float to)
        {
            if (a < 0f || a > 1.2f)
                return;
            float g = NodOut(a / 0.07f), fade = Mathf.Clamp01((1.2f - a) / 0.5f), hot = Mathf.Clamp01(1f - a / 0.55f);
            int n = Mathf.Max(2, Mathf.RoundToInt((to - from) / 20.4f));
            V2 was = NodOn(o, f, from, 0f);
            for (int i = 1; i <= n && i <= g * n + 0.2f; i++)
            {
                int s = EfNoise(i * 11) > 0f ? 1 : -1;
                float x = Mathf.Lerp(from, to, i / (float)n), y = 6f * EfNoise(i * 7 + 2), x0 = x + 12f + 5f * EfNoise(i), y0 = y + s * (9f + 5f * EfNoise(i * 3));
                V2 p = NodOn(o, f, x, y), b0 = NodOn(o, f, x0, y0), b1 = NodOn(o, f, x0 + 5f + 7f * EfNoise(i * 5), y0 + s * (10f + 5f * EfNoise(i * 9)));
                Line(was, p, 7f, NunFloorInk.WithAlpha(0.9f * fade));
                if (hot > 0f)
                    Line(was, p, 2.8f, Game.NunWind.WithAlpha(hot));
                Line(p, b0, 2.8f, NunFloorInk.WithAlpha(0.85f * fade));
                Line(b0, b1, 1.6f, NunFloorInk.WithAlpha(0.8f * fade));
                was = p;
            }
        }

        /// ... and the stone thrown up along it.
        void NunSplitAir(V2 o, V2 f, float a, float from, float to, bool glow)
        {
            if (a < 0f || a > 0.7f)
                return;
            Rgba col = Game.NunWind;
            float fade = 1f - Mathf.Clamp01(a / 0.22f), w = Mathf.Clamp01(a / 0.36f), share = Mathf.Clamp01((to - from) / 200f);
            V2 end = NodOn(o, f, to - 18f, 0f);
            EfBegin(NodOn(o, f, (from + to) * 0.5f, 0f), 8f);
            if (fade > 0f)
            {
                Vector3 p0 = Nv(NodOn(o, f, from, 0f), 9f), p1 = Nv(NodOn(o, f, to + 14f, 0f), 9f);
                NodLens(p0, p1, (glow ? 34f : 19f) * fade, col.WithAlpha((glow ? 0.45f : 0.7f) * fade));
                if (!glow)
                    NodLens(p0, p1, 8f * fade, Rgba.White.WithAlpha(fade));
            }
            EfWave(end, 64f * NodOut(w), (glow ? 28f : 21f) * (1f - w), col.WithAlpha((glow ? 0.35f : 0.7f) * (1f - w)));
            int n = Mathf.RoundToInt(26f * share);
            for (int i = 0; i < n && !glow; i++)
            {
                float v = a / (0.5f + 0.12f * EfNoise(i));
                if (v < 1f)
                    NunRock(NodOn(o, f, Mathf.Lerp(from + 14f, to, i / Mathf.Max(1f, n - 1f)), EfNoise(i * 3) * (8f + 40f * v)), i, v, 118f, 3.2f, col);
            }
            EfEnd();
            NodDust(end, a, 1.2f, glow);
        }

        /// Rotor: the wind under it while it's up.
        void NunLiftAir(V2 c, float a, bool glow)
        {
            if (a < 0f || a > 0.64f)
                return;
            float on = Mathf.Clamp01(a * 8f) * Mathf.Clamp01((0.64f - a) * 8f);
            EfBegin(c, 5f);
            for (int k = 0; k < 3; k++)
            {
                float v = Mathf.Repeat(a * 2.6f + k / 3f, 1f);
                EfWave(c, 20f + 74f * v, (glow ? 11f : 7f) * (1f - v), Game.NunWind.WithAlpha((glow ? 0.25f : 0.5f) * on * (1f - v)));
            }
            for (int i = 0; i < 14 && !glow; i++)
            {
                float v = Mathf.Repeat(a * 2f + i * 0.382f, 1f);
                EfPuff(c + V2.FromAngle(i * 2.4f) * (18f + 76f * v), 4f + 5f * v, 5f + 7f * v, NodDirt.WithAlpha(0.34f * on * (1f - v)));
            }
            EfEnd();
        }
    }
}
