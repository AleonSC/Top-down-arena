using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The DPS Hemomancer's Embolus Spears in the 3D view (Docs/EmbolusSpearsRework.md; their rules: Core/EmbolusSpears.cs): where every spear is, from effects alone, both passes
    /// (EmDraw, from KtTrails; `glow`: the additive one). What they're made of and throw up is EmbolusFxLook.cs's; where they are at a time of the move, EmbolusMotion's.
    ///   - FxKind.EmbolusMove: the body's clip (EmSee; HemoClips.cs), which hands are empty (EsHeldGrow), and the Great Embolus while it's made and held up (EmForge).
    ///   - FxKind.EmbolusCast: the Crosscast's spears out and back on their cords (EmCross), the Clot Rain (EmRain), the Pinwheel (EmWheels), the Great one in the air (EmGreat). They
    ///     leave from where the hands have them, which is remembered (emFrom), and come back to where the hands are.
    ///   - FxKind.EmbolusHit: somebody run through. FxKind.EmbolusBlast: the floor and the air where the rain or the Great one goes off.
    ///   - EmTick, EmSee, EmFelt, EmLanded: your own hit-stop and shake.
    public partial class ArenaApp
    {
        static readonly Rgba EsShaft = Hx(0x7a1020), EsShine = Hx(0xe0303f), EsHead = Hx(0xb0142a), EsEdge = Hx(0xff6b7d);
        const float EmThrown = 1.27f, EmOver = 24f;  // a spear's size in the air (Crosscast, rain and wheel: larger); px off the floor of what it strikes

        readonly Dictionary<Effect, Vector3[]> emFrom = new Dictionary<Effect, Vector3[]>();  // where the two spears were in the hands as it began: left, right

        // --- Whose, and when --------------------------------------------------------------------------------------------------

        static int EmMoveOf(Effect fx, out int id)
        {
            int code = Mathf.RoundToInt(fx.Radius);
            id = code / 10;
            return code % 10;
        }

        static float EmPace(Effect fx, int move) => EmbolusMotion.Len((EsMove)move) / Mathf.Max(0.05f, fx.Dur - Game.EsTail);

        static bool EmIsMove(int code) => code >= (int)EsMove.Cross && code <= (int)EsMove.Great;

        /// s since what an effect of theirs, `t` s old, shows was taken back or crumbled; -1: it wasn't.
        float EmGone(int id, float t, bool wheel)
        {
            foreach (var fx in FxOf(FxKind.EmbolusMove))
            {
                int code = EmMoveOf(fx, out int who);
                if (who == id && fx.T < t && (code == Game.EsCrumbled || wheel && code == Game.EsDropped))
                    return fx.T;
            }
            return -1f;
        }

        /// How much of hand i's spear (0 left, 1 right) is in it, 0..1: 0 while it's out, rising while a new one hardens.
        float EsHeldGrow(Player p, int i)
        {
            Effect last = null;
            foreach (var fx in FxOf(FxKind.EmbolusMove))
                if (EmMoveOf(fx, out int id) >= 0 && id == p.Id && (last == null || fx.T < last.T))
                    last = fx;
            if (last == null)
                return 1f;
            int move = EmMoveOf(last, out _);
            if (!EmIsMove(move))
                return KtSoft(last.T / 0.2f);
            float t = last.T * EmPace(last, move), from, to, grow = 0.01f;
            switch ((EsMove)move)
            {
                case EsMove.Cross: from = EmbolusMotion.CrossLeave[i]; to = EmbolusMotion.CrossHome[i]; break;
                case EsMove.Rain: from = EmbolusMotion.RainLeave + (i == 0 ? 0.03f : 0f); to = EmbolusMotion.RainFresh; grow = 0.24f; break;
                case EsMove.Wheel: from = EmbolusMotion.WheelLeave; to = EmbolusMotion.WheelCatch; break;
                default: from = EmbolusMotion.GreatLeave; to = EmbolusMotion.GreatFresh; grow = 0.26f; break;
            }
            return t < from ? 1f : KtSoft((t - to) / grow);
        }

        /// Its hand's spear, by its middle, in the arena (`side` -1 left, 1 right).
        Vector3 EmHand(Player p, int side, float ahead = 14f)
        {
            if (HmPosed(p) || HmOn(p))
                return HmHand(p, HmBodyOf(p), side, ahead);
            V2 h = Game.EsHand(p.Disp, p.Aim, side < 0 ? 0 : 1);
            return EfV(h, EmOver);
        }

        Vector3 EmLeft(Effect fx, Player p, int side)
        {
            if (!emFrom.TryGetValue(fx, out var at))
                emFrom[fx] = at = new[] { EmHand(p, -1), EmHand(p, 1) };
            return at[side < 0 ? 0 : 1];
        }

        // --- All of it -----------------------------------------------------------------------------------------------------------

        void EmDraw(bool glow)
        {
            foreach (var fx in FxOf(FxKind.EmbolusCast))
            {
                if (fx.Kind != FxKind.EmbolusCast || fx.T >= fx.Dur)
                    continue;
                Game.EsCastOf(fx, out int id, out EsPart part, out int spears);
                if (!game.Players.TryGetValue(id, out var p))
                    continue;
                float t = Game.EsCastAt(fx, part);
                switch (part)
                {
                    case EsPart.Rain: EmRain(fx, p, t, spears, glow); break;
                    case EsPart.Wheel: EmWheels(fx, p, t, glow); break;
                    case EsPart.Great: EmGreat(fx, p, t, glow); break;
                    default: EmCross(fx, p, t, part == EsPart.CrossL ? 0 : 1, glow); break;
                }
            }
            foreach (var fx in FxOf(FxKind.EmbolusMove))
                if (fx.Kind == FxKind.EmbolusMove && EmMoveOf(fx, out int id) == (int)EsMove.Great && game.Players.TryGetValue(id, out var p))
                    EmForge(fx, p, glow);
            if (!fxOn)
                return;
            foreach (var fx in FxOf(FxKind.EmbolusHit))
                if (fx.Kind == FxKind.EmbolusHit && fx.T < 0.5f)
                {
                    V2 on = fx.Pos;
                    float lift = 0f;
                    if (game.Enemies.TryGetValue(Mathf.RoundToInt(fx.Pos2.X), out var e))
                    {
                        on = e.Disp; lift = LiftOf(e);
                    }
                    int part = Mathf.RoundToInt(fx.Pos2.Y) % 100 % Game.EsMore;
                    bool down = part == (int)EsPart.Rain;
                    V2 way = V2.FromAngle(fx.Radius);
                    EmPierce(EfV(on, EmOver + lift), new Vector3(way.X * (down ? 0.3f : 1f), way.Y * (down ? 0.3f : 1f), down ? -1f : part == Game.EsBurstHit ? 0.5f : 0.05f).normalized, fx.T, part == (int)EsPart.Great ? 1.5f : 0.95f, EmSeed(fx), glow);
                }
            foreach (var fx in FxOf(FxKind.EmbolusBlast))
                if (fx.Kind == FxKind.EmbolusBlast)
                    EmGoesOff(fx, glow);
        }

        static int EmSeed(Effect fx) => (int)(Mathf.Abs(fx.Pos.X) * 7.3f + Mathf.Abs(fx.Pos.Y) * 3.1f) % 997;

        /// One spear in the air, `way` the way it points, with the blood it drags along `path` (its middle a moment ago, and so on back) and the cord to `hand`.
        void EmFlies(Vector3 at, Vector3 way, float size, float roll, float hot, float wake, Func<float, Vector3> path, float t, float since, int id, bool glow)
        {
            EmSpear(at, way, size, roll * MathX.Tau * t, hot, id, glow);
            if (wake <= 0f || !fxOn)
                return;
            emPath.Clear();
            emPath.Add(at - way * (4f * size));
            for (int i = 1; i <= 9 && t - 0.011f * i >= since; i++)
                emPath.Add(path(t - 0.011f * i));
            EmWake(emPath, Mathf.Min(size, 1.9f) * wake, t, glow);
        }
        readonly List<Vector3> emPath = new List<Vector3>();

        // --- Crosscast -----------------------------------------------------------------------------------------------------------

        void EmCross(Effect fx, Player p, float t, int hand, bool glow)
        {
            int side = hand == 0 ? -1 : 1;
            float leave = EmbolusMotion.CrossLeave[hand], land = leave + EmbolusMotion.CrossFly, pull = EmbolusMotion.CrossPull, home = EmbolusMotion.CrossHome[hand], cut = fx.Color.A;
            V2 way0 = fx.Pos2 - fx.Pos, dir = way0.Normalized();
            float d = way0.Length;
            Vector3 from = EmLeft(fx, p, side), start = EfV(EmbolusMotion.CrossAt(fx.Pos, dir, d, side, 0f), 0f), off = from - start;
            Func<float, Vector3> there = x =>
            {
                float u = Mathf.Clamp01((x - leave) / EmbolusMotion.CrossFly), e = (1f - u) * (1f - u);
                V2 q = EmbolusMotion.CrossAt(fx.Pos, dir, d, side, u * cut);
                return new Vector3(q.X + off.x * e, q.Y + off.y * e, Mathf.Lerp(from.z, 17f, u) + 10f * Mathf.Sin(MathX.Pi * u));
            };
            Vector3 stuck = there(land), flat = (stuck - there(land - 0.01f));
            flat.z = 0f;
            Vector3 down = (flat.normalized + new Vector3(0f, 0f, -0.42f)).normalized, foot = new Vector3(stuck.x, stuck.y, 9f);
            if (fxOn)
            {
                EmSplash(foot, t - land, 0.8f, glow);
                EmSplash(foot, t - pull, 0.7f, glow);
            }
            float gone = EmGone(p.Id, fx.T, false);
            if (gone >= 0f || t >= home)
                return;
            Vector3 hold = EmHand(p, side);
            Func<float, Vector3> back = x =>
            {
                float w = EmbolusMotion.CrossBack(x, hand);
                V2 q = EmbolusMotion.CrossHomeAt(fx.Pos, dir, d, side, cut, w, EmXY(hold));
                return new Vector3(q.X, q.Y, Mathf.Lerp(stuck.z, hold.z, w) + 12f * Mathf.Sin(MathX.Pi * w));
            };
            Vector3 at, way;
            float taut;
            if (t < land)
            {
                at = there(t);
                way = Vector3.Lerp((there(Mathf.Min(land, t + 0.006f)) - there(Mathf.Max(leave, t - 0.006f))).normalized, down, ShSoft(t, land - 0.03f, land)).normalized;
                taut = 0.9f;
            }
            else if (t < pull)
            {
                float q = Mathf.Sin((t - land) * 70f) * Mathf.Exp(-(t - land) * 11f);
                at = stuck;
                way = (down + new Vector3(-dir.Y * 0.2f * q, dir.X * 0.2f * q, 0.16f * q)).normalized;
                taut = 0.35f + 0.65f * ShSoft(t, pull - 0.1f, pull);
            }
            else
            {
                at = back(t);
                way = Vector3.Lerp(down, (back(Mathf.Max(pull, t - 0.006f)) - back(Mathf.Min(home, t + 0.006f))).normalized, ShSoft(t, pull, pull + 0.05f)).normalized;
                taut = 1f;
            }
            const float size = 1.5f;
            bool flies = t < land || t > pull;
            EmFlies(at, way, size, flies ? 4f : 0f, 0f, flies ? 1.25f : 0f, t < land ? there : back, t, t < land ? leave : pull, p.Id, glow);
            EmCord(EmHand(p, side, 2f), at - way * (20f * size), taut, glow);
        }

        // --- Clot Rain -----------------------------------------------------------------------------------------------------------

        void EmRain(Effect fx, Player p, float t, int n, bool glow)
        {
            const float size = 1.55f;
            float leave = EmbolusMotion.RainLeave, off = EmbolusMotion.RainBurst, big = Game.EsRainR * fx.Color.A * 4f;
            V2 dir = (fx.Pos2 - fx.Pos).Normalized(), lat = dir.Orthogonal();
            for (int s = -1; s <= 1; s += 2)
            {
                float up = leave + (s < 0 ? 0.03f : 0f);
                Vector3 hand = EmLeft(fx, p, s);
                if (t < up || t > up + 0.26f)
                    continue;
                V2 go = dir * 90f - lat * (s * 12f);
                Func<float, Vector3> rise = x => hand + new Vector3(go.X, go.Y, 560f) * ((x - up) / 0.26f);
                EmFlies(rise(t), new Vector3(go.X, go.Y, 560f).normalized, EmThrown, 6f, 0f, 1.6f, rise, t, up, p.Id, glow);
            }
            if (fxOn)
                EmSplash(EfV(fx.Pos, 0f), t - leave + 0.04f, 0.7f, glow);
            for (int i = 0; i < n; i++)
            {
                float at = EmbolusMotion.RainAt(i, n), end = off + 0.012f * (i % 5);
                if (t < at - 0.1f)
                    continue;
                V2 spot = EmbolusMotion.RainSpot(fx.Pos2, i, n, big);
                Vector3 way = new Vector3(dir.X * 0.34f + lat.X * 0.05f * EfNoise(i), dir.Y * 0.34f + lat.Y * 0.05f * EfNoise(i), -1f).normalized, foot = EfV(spot, 0f), stick = foot - way * 21f;
                if (t < at)
                {
                    Func<float, Vector3> fall = x => stick - way * (420f * (at - x) / 0.1f);
                    EmFlies(fall(t), way, size, 5f, 0f, 1.5f, fall, t, at - 0.1f, p.Id, glow);
                    continue;
                }
                if (t < end)
                {
                    float q = 0.16f * Mathf.Sin((t - at) * 75f) * Mathf.Exp(-(t - at) * 13f);
                    EmSpear(stick, (way + new Vector3(dir.X * q, dir.Y * q, 0f)).normalized, size, 0f, ShSoft(t, off - 0.3f, off), p.Id, glow);
                }
                if (!fxOn)
                    continue;
                EmSplash(foot, t - at, 0.55f, glow);
                EmBurst(stick, i % 3 == 0 ? 46f : 34f, t - end, 0.55f, i * 31, glow);
            }
        }

        // --- Pinwheel ------------------------------------------------------------------------------------------------------------

        void EmWheels(Effect fx, Player p, float t, bool glow)
        {
            float a = EmbolusMotion.WheelLeave, b = EmbolusMotion.WheelCatch, aim = (fx.Pos2 - fx.Pos).Angle;
            if (t >= b + 0.05f || EmGone(p.Id, fx.T, true) >= 0f)
                return;
            Vector3 mid = EfV(p.Disp, EmOver);
            if (fxOn)
                EmWheel(mid, x => aim + EmbolusMotion.WheelTurn(x), x => EmbolusMotion.WheelRad(x, 1f), t, a, b, glow);
            if (t >= b)
                return;
            const float size = 1.75f;
            for (int s = -1; s <= 1; s += 2)
            {
                float ph = aim + (s > 0 ? 0f : MathX.Pi);
                Func<float, Vector3> round = x =>
                {
                    V2 q = V2.FromAngle(ph + EmbolusMotion.WheelTurn(x)) * EmbolusMotion.WheelRad(x, 1f);
                    return mid + new Vector3(q.X, q.Y, 0f);
                };
                V2 o = V2.FromAngle(ph + EmbolusMotion.WheelTurn(t)), w = o * 0.55f + o.Orthogonal() * 0.84f;
                Vector3 at = round(t), way = new Vector3(w.X, w.Y, 0.02f).normalized;
                EmFlies(at, way, size, 2f, 0f, 1.7f, round, t, a, p.Id, glow);
                EmCord(EmHand(p, s, 2f), at - way * (20f * size), 1f, glow);
            }
        }

        // --- Great Embolus -------------------------------------------------------------------------------------------------------

        /// Where it's held, over their head, at `t`.
        Vector3 EmOverhead(Player p, float t, V2 dir)
        {
            float up = HmPosed(p) || HmOn(p) ? HmBodyOf(p).K.Now[KtUp] * p.Def.BodyR / 18f * MsHeroU : 0f, x = 4f - 26f * ShSoft(t, 0.74f, 0.88f);
            return EfV(p.Disp + dir * x, 66f + up);
        }

        static float EmGreatGrown(float t) => EmThrown + 3.1f * ShSoft(t, EmbolusMotion.GreatMade - 0.04f, EmbolusMotion.GreatGrown) * (1f + 0.04f * Mathf.Sin(t * 40f));

        /// The two out of the hands, one over the head, drinking till it's grown.
        void EmForge(Effect fx, Player p, bool glow)
        {
            float t = fx.T * EmPace(fx, (int)EsMove.Great), a = EmbolusMotion.GreatLeave, made = EmbolusMotion.GreatMade, go = EmbolusMotion.GreatHurl;
            if (t >= go || EmGone(p.Id, fx.T, false) >= 0f)
                return;
            foreach (var cast in FxOf(FxKind.EmbolusCast))  // (it's gone already)
            {
                Game.EsCastOf(cast, out int id, out EsPart part, out _);
                if (id == p.Id && part == EsPart.Great && cast.T < fx.T)
                    return;
            }
            V2 dir = V2.FromAngle(p.Aim), right = new V2(-dir.Y, dir.X);
            Vector3 over = EmOverhead(p, t, dir);
            if (fxOn)
                EmGather(over, dir, 78f, t, 0.1f, go - 0.06f, glow);
            if (t < a)
                return;
            if (t >= made)
            {
                EmSpear(over, new Vector3(dir.X, dir.Y, 0.05f).normalized, EmGreatGrown(t), 1.6f * MathX.Tau * t, 0.35f * ShSoft(t, made, EmbolusMotion.GreatGrown), p.Id, glow);
                return;
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 hand = EmLeft(fx, p, s);
                float u = (t - a) / (made - a), q = Mathf.Sin(MathX.Pi * u), turn = -s * 0.5f * (1f - ShSoft(t, a, made));
                V2 side = right * (s * 26f * q), way = dir + right * turn;
                EmSpear(Vector3.Lerp(hand, over, u) + new Vector3(side.X, side.Y, 14f * q), new Vector3(way.X, way.Y, 0.1f).normalized, EmThrown, 8f * MathX.Tau * t, 0f, p.Id, glow);
            }
        }

        void EmGreat(Effect fx, Player p, float t, bool glow)
        {
            float go = EmbolusMotion.GreatHurl, hit = EmbolusMotion.GreatHit, stop = EmbolusMotion.GreatStop, off = EmbolusMotion.GreatBurst, big = fx.Color.A * 4f;
            V2 to = fx.Pos2 - fx.Pos, dir = to.Normalized();
            float d = to.Length;
            if (!emFrom.TryGetValue(fx, out var kept))
                emFrom[fx] = kept = new[] { EmOverhead(p, go, dir) };
            Vector3 from = kept[0];
            if (fxOn)
                EmSplash(EfV(fx.Pos - dir * 8f, 0f), t - go, 0.9f, glow);
            if (t >= off)
                return;
            Func<float, Vector3> fly = x =>
            {
                float u = EmbolusMotion.GreatAt(x, d), v = Mathf.Clamp01((x - go) / (hit - go));
                V2 q = V2.Lerp(new V2(from.x, from.y), fx.Pos2, u);
                return EfV(q, Mathf.Lerp(from.z, 30f, v) - 5f * ShSoft(x, hit, stop));
            };
            Vector3 at = fly(t);
            EmFlies(at, new Vector3(dir.X, dir.Y, -0.16f).normalized, EmGreatGrown(t) * big, 0f, 0.35f + 0.65f * ShSoft(t, stop, off), t < stop + 0.1f ? 1.7f : 0f, fly, t, go, p.Id, glow);
            if (fxOn && t >= stop)
                EmFuse(at, dir, big, (t - stop) / (off - stop), glow);
        }

        /// FxKind.EmbolusBlast: the middle of the Clot Rain, or the Great one bursting with a ring of spikes out of the floor.
        void EmGoesOff(Effect fx, bool glow)
        {
            bool great = Mathf.RoundToInt(fx.Pos2.Y) == (int)EsPart.Great;
            float r = fx.Radius, a = fx.T;
            int seed = EmSeed(fx);
            if (!glow)
                EmCrater(fx.Pos, r * (great ? 0.71f : 0.73f), a, seed);
            EmBurst(EfV(fx.Pos, great ? 26f : 16f), r, a - (great ? 0f : 0.01f), great ? 1.6f : 1.25f, seed, glow);
            if (!great)
                return;
            float k = r / Game.EsGreatR;
            for (int i = 0; i < 12; i++)
            {
                float g = i * MathX.Tau / 12f + 0.2f, out_ = (40f + 10f * EfNoise(i)) * k;
                EmSpike(EfV(fx.Pos + V2.FromAngle(g) * out_, 0f), new Vector3(Mathf.Cos(g) * 0.8f, Mathf.Sin(g) * 0.8f, 1f).normalized, (58f + 14f * EfNoise(i + 9)) * k, 6.5f * k, a - 0.006f * (i % 4), 0.34f + 0.012f * (i % 5), 200 + i, glow);
            }
        }

        // --- On the floor, under everyone ----------------------------------------------------------------------------------------

        /// The pools under what's stuck in the floor, where the rain is about to come down, the trench the Great one ploughs (WorldRenderer.cs).
        void DrawEmbolusFloor()
        {
            if (!In3D || !fxOn)
                return;
            foreach (var fx in FxOf(FxKind.EmbolusCast))
            {
                if (fx.Kind != FxKind.EmbolusCast)
                    continue;
                Game.EsCastOf(fx, out int id, out EsPart part, out int n);
                float t = Game.EsCastAt(fx, part);
                V2 to = fx.Pos2 - fx.Pos, dir = to.Normalized();
                if (part == EsPart.CrossL || part == EsPart.CrossR)
                {
                    int hand = part == EsPart.CrossL ? 0 : 1;
                    EmPool(EmbolusMotion.CrossAt(fx.Pos, dir, to.Length, hand == 0 ? -1 : 1, fx.Color.A), 20f, t - EmbolusMotion.CrossLeave[hand] - EmbolusMotion.CrossFly, EmbolusMotion.CrossPull + 0.7f - t, id + hand * 40);
                }
                else if (part == EsPart.Rain)
                    for (int i = 0; i < n; i++)
                    {
                        float at = EmbolusMotion.RainAt(i, n);
                        V2 spot = EmbolusMotion.RainSpot(fx.Pos2, i, n, Game.EsRainR * fx.Color.A * 4f);
                        EmMark(spot, (t - EmbolusMotion.RainMark - 0.01f * i) / (at - EmbolusMotion.RainMark - 0.01f * i));
                        EmPool(spot, 15f, t - at, 1.9f - t, i);
                    }
                else if (part == EsPart.Great)
                    EmTrench(fx.Pos2 - dir * Mathf.Min(150f, to.Length * 0.6f), fx.Pos2 + dir * 30f, (t - EmbolusMotion.GreatHurl - 0.04f) / 0.22f, 2.3f - t);
            }
        }

        // --- What starts the body, and what you feel -----------------------------------------------------------------------------

        /// A new EmbolusMove (HmSee).
        void EmSee(Effect fx)
        {
            int code = EmMoveOf(fx, out int id);
            var p = BlbOwner(id);
            if (EmIsMove(code))
            {
                float pace = EmPace(fx, code);
                HmPlay(p, code == (int)EsMove.Great ? HmMove.EsGreat : HmMove.EsCross + (code - 1), fx.T, pace);
            }
            else
                HmPlay(p, HmMove.EsTaken, fx.T);
        }

        static readonly GkBlow[] emRainBlows = EmRainFelt(), emMade = { new GkBlow { At = EmbolusMotion.GreatMade, Px = 5f }, new GkBlow { At = 0.56f, Px = 6f }, new GkBlow { At = 0.74f, Px = 8f } },
            emCrossLands = { new GkBlow { At = EmbolusMotion.CrossFly, Px = 6f } }, emHurled = { new GkBlow { At = 0f, Hold = 0.03f, Px = 8f } }, emNone = { };

        static GkBlow[] EmRainFelt()
        {
            var all = new GkBlow[Game.EsRainSpears];
            for (int i = 0; i < all.Length; i++)
                all[i] = new GkBlow { At = EmbolusMotion.RainAt(i, all.Length) - EmbolusMotion.RainLeave, Hold = i == 0 ? 0.03f : 0f, Px = 4f };
            return all;
        }

        /// Once a frame: your own, each moment once.
        void EmTick()
        {
            foreach (var fx in FxOf(FxKind.EmbolusCast))
            {
                Game.EsCastOf(fx, out int id, out EsPart part, out _);
                GkFeel(fx, id, part == EsPart.Rain ? emRainBlows : part == EsPart.Great ? emHurled : part == EsPart.Wheel ? emNone : emCrossLands, 0f, 0f);  // (Views/Models/GoreMoves.cs)
            }
            foreach (var fx in FxOf(FxKind.EmbolusMove))
                if (EmMoveOf(fx, out int id) == (int)EsMove.Great)
                    GkFeel(fx, id, emMade, 0f, 0f);
            GkForget(emFrom);
        }

        /// ClipFeel.cs: one of yours went through somebody.
        void EmFelt(int code)
        {
            bool first = code < Game.EsMore;
            switch (code % Game.EsMore)
            {
                case (int)EsPart.Great: OrbBlow(first ? 0.11f : 0.012f, first ? 12f : 3f); break;
                case (int)EsPart.Rain: OrbBlow(0.012f, 3f); break;
                case (int)EsPart.Wheel: OrbBlow(first ? 0.03f : 0.01f, first ? 4f : 2f); break;
                case Game.EsBurstHit: break;  // (EmLanded)
                default: OrbBlow(first ? 0.035f : 0.014f, first ? 4f : 2.5f); break;
            }
        }

        /// FxKind.EmbolusBlast (Juice.cs).
        void EmLanded(Effect fx, Player me)
        {
            bool great = Mathf.RoundToInt(fx.Pos2.Y) == (int)EsPart.Great;
            if (me == null)
                return;
            if ((int)fx.Pos2.X == me.Id)
                OrbBlow(great ? 0.16f : 0.14f, great ? 20f : 16f);
            else if (trauma < 0.3f && me.Pos.DistanceTo(fx.Pos) < 500f)
                Shake(0.12f);
        }

        // --- Held ----------------------------------------------------------------------------------------------------------------

        /// Hand i's spear in the model's frame (grip at the origin, +x along the aim): CharacterModels.cs DrawHeld.
        void DrawEsHeld(Player p, int i, float t)
        {
            float g = EsHeldGrow(p, i);
            if (g <= 0.01f)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 10f + i);  // an empty hand: blood beading on the palm
                MCirc(2f, 0f, 2f + pulse, Hx(0xc3142a), 8);
                return;
            }
            float L = 40f * g, x0 = -8f;
            MLine(x0, 0f, x0 + L, 0f, 6f, EsEdge.WithAlpha(0.2f));
            MLine(x0, 0f, x0 + L - 7f, 0f, 3.4f, EsShaft);
            MLine(x0 + 2f, -0.8f, x0 + L - 8f, -0.8f, 0.9f, EsShine);
            MPoly(EsHead, x0 + L - 11f, 0f, x0 + L - 5f, -4f * g, x0 + L + 4f, 0f, x0 + L - 5f, 4f * g);
            MLine(x0 + L - 11f, 0f, x0 + L + 4f, 0f, 0.8f, EsEdge);
        }
    }
}
