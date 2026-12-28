using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Twin Blades' Crescent Waltz in the 3D view (Docs/TwinBlades3D.md): each step a line of poses in time like the Katana's
    /// (KatanaMoves.cs), with a sabre in each hand and the whole body in it, timed as the host's hits are (Core/TwinBladesMotion.cs). Twin Fang's
    /// throw and catch too; the pair in the air is DrawFangPair's (TwinBladesLook.cs). From above, and as Rubber Chickens, they're that file's.
    public partial class ArenaApp
    {
        const float TmLong = 50f;             // the sabre, from the hand
        const float TmLife = 0.2f;            // how long its light lasts
        const int TmThrow = 6, TmCatch = 7;

        /// The guard, the five steps of the chain, the throw and the catch.
        static readonly string[] TmMoves =
        {
            "h 0 15 13 23|b 0 8 28|l 0 9 -14 21|B 0 -34 34|c 0 3.5|n 0 14|w 0 -12|R 0 8 6|L 0 -9 -7",
            // 1 Cross Draw: both out of a cross at the hips, one rising, one falling
            "h 0 15 13 23,.06 9 -11 17,.095 24 2 24,.13 10 21 35,.24 8 21 36,.38 15 13 23|b 0 8 28,.06 -140 -22,.095 0 2,.13 118 34,.24 124 38,.38 8 28|l 0 9 -14 21,.06 7 11 33,.095 23 -2 27,.13 9 -21 16,.24 7 -21 15,.38 9 -14 21"
                + "|B 0 -34 34,.06 140 34,.095 0 4,.13 -118 -22,.24 -124 -24,.38 -34 34|c 0 3.5,.06 7,.12 5,.38 3.5|n 0 14,.06 30,.12 12,.24 10,.38 14|w 0 -12,.06 -4,.12 6,.38 -12|R 0 8 6,.06 14 6,.24 14 6,.38 8 6|L 0 -9 -7,.06 -12 -8,.24 -12 -8,.38 -9 -7"
                + "|e .06 0,.075 1,.13 1,.16 0|E .06 0,.075 1,.13 1,.16 0",
            // 2 Rise and Fall: the left from the floor up through them, the right down after it
            "l 0 15 -13 23,.055 7 -18 14,.09 24 -5 25,.125 14 6 43,.3 6 -10 40,.5 15 -13 23|B 0 -8 28,.055 -125 -38,.09 -14 6,.125 58 62,.3 20 78,.5 -8 28|h 0 9 14 21,.125 2 16 40,.2 0 13 47,.24 23 4 28,.275 13 -10 14,.38 12 -11 14,.5 9 14 21"
                + "|b 0 34 34,.125 110 60,.2 140 74,.24 10 12,.275 -62 -34,.38 -66 -36,.5 34 34|u .05 0,.12 5,.2 4,.27 0|c 0 3.5,.055 8.5,.12 0,.2 0,.275 8,.38 7,.5 3.5|n 0 14,.055 32,.12 -8,.2 -12,.275 34,.38 30,.5 14|w 0 12,.055 -34,.125 26,.2 34,.275 -30,.38 -30,.5 12|L 0 8 -6,.12 10 -6,.27 6 -7,.5 8 -6|R 0 -9 7,.12 -10 7,.2 2 7 4,.27 14 7,.38 14 7,.5 -9 7|E .055 0,.07 1,.125 1,.155 0|e .2 0,.215 1,.275 1,.305 0",
            // 3 Low Reaper: down on one leg, once round at the ankles, both blades out the same side
            "h 0 15 13 23,.07 10 16 14,.12 13 20 11,.3 13 20 11,.42 15 13 20,.56 15 13 23|b 0 8 28,.07 100 -10,.12 62 -7,.3 62 -7,.42 40 10,.56 8 28|l 0 9 -14 21,.07 15 9 16,.12 20 7 13,.3 20 7 13,.42 12 -8 18,.56 9 -14 21"
                + "|B 0 -34 34,.07 74 -8,.12 34 -6,.3 34 -6,.42 -10 14,.56 -34 34|y .06 0,.09 24,.29 -330,.34 -360|c 0 3.5,.08 10.5,.32 10.5,.44 8,.56 3.5|n 0 14,.08 34,.32 32,.56 14|w 0 -12,.08 20,.14 -14,.32 -14,.56 -12"
                + "|R 0 8 6,.1 3 5,.32 3 5,.56 8 6|L 0 -9 -7,.1 -4 -21 1,.32 -4 -21 1,.46 -9 -10,.56 -9 -7|e .09 0,.11 1,.3 1,.34 0|E .09 0,.11 1,.3 1,.34 0",
            // 4 Rising Spiral: up out of a crouch, twice round, the blades climbing
            "h 0 15 13 23,.09 8 18 12,.14 8 25 16,.28 6 24 33,.4 3 15 49,.5 3 15 49,.66 15 13 23|b 0 8 28,.09 110 -26,.14 84 -14,.28 84 8,.4 70 44,.5 60 60,.66 8 28|l 0 9 -14 21,.09 13 5 12,.14 8 -25 12,.28 6 -24 28,.4 3 -15 47,.5 3 -15 48,.66 9 -14 21"
                + "|B 0 -34 34,.09 70 -20,.14 -96 -18,.28 -96 0,.4 -80 40,.5 -70 60,.66 -34 34|y .08 0,.11 24,.42 -700,.47 -720|u .1 0,.22 12,.38 27,.46 24,.58 0|c 0 3.5,.09 11,.18 2,.5 0,.58 8,.66 3.5|n 0 14,.09 34,.2 4,.4 -8,.58 20,.66 14|w 0 -12,.12 0,.5 0,.66 -12"
                + "|R 0 8 6,.14 5 6,.24 3 4 -1,.5 3 5 -1,.58 8 6|L 0 -9 -7,.14 -5 -6,.24 -2 -4 3,.5 -3 -5 4,.58 -9 -7|e .1 0,.13 1,.42 1,.47 0|E .1 0,.13 1,.42 1,.47 0",
            // 5 Moonfall: high over them, turning over, both points down into the floor
            "h 0 15 13 23,.1 12 14 18,.2 8 10 50,.42 6 8 52,.5 19 6 24,.7 19 6 22,.9 15 13 23|b 0 8 28,.1 60 -20,.2 20 80,.42 0 96,.5 0 -72,.7 0 -72,.9 8 28|l 0 9 -14 21,.1 12 -14 18,.2 8 -10 50,.42 6 -8 52,.5 19 -6 24,.7 19 -6 22,.9 9 -14 21"
                + "|B 0 -34 34,.1 -60 -20,.2 -20 80,.42 0 96,.5 0 -72,.7 0 -72,.9 -34 34|p .13 0,.2 50,.36 350,.41 360|u .1 0,.22 34,.34 46,.42 44,.5 0|c 0 3.5,.1 11,.18 0,.44 0,.51 13,.7 12,.9 3.5|n 0 14,.1 30,.2 24,.42 -16,.5 44,.7 40,.9 14|w 0 -12,.15 0,.7 0,.9 -12"
                + "|R 0 8 6,.13 6 6,.2 6 6 10,.4 6 7 9,.5 11 9,.7 11 9,.9 8 6|L 0 -9 -7,.13 -6 -6,.2 4 -6 11,.4 -5 -7 10,.5 -10 -9,.7 -10 -9,.9 -9 -7|e .42 0,.44 1,.5 1,.56 0|E .42 0,.44 1,.5 1,.56 0",
            // 6 Twin Fang: both cocked back over the shoulders, and thrown; then the hands reach after them
            "h 0 15 13 23,.13 -8 20 35,.17 4 18 36,.25 25 7 28,.45 19 9 26|b 0 8 28,.13 135 34,.25 8 2,.45 12 10|l 0 9 -14 21,.13 -8 -20 35,.17 4 -18 36,.25 25 -7 28,.45 19 -9 25|B 0 -34 34,.13 -135 34,.25 -8 2,.45 -12 10"
                + "|c 0 3.5,.13 6,.25 7,.45 4|n 0 14,.13 -10,.25 32,.45 18|w 0 -12,.13 0,.45 0|R 0 8 6,.13 6 6,.25 14 6,.45 12 6|L 0 -9 -7,.25 -12 -7,.45 -10 -7|e .15 0,.17 1,.24 1,.27 0|E .15 0,.17 1,.24 1,.27 0",
            // 7 the catch: they land in the hands, which give, and turn them home
            "h 0 21 9 27,.07 9 15 26,.28 15 13 23|b 0 20 20,.07 70 40,.28 8 28|l 0 21 -9 26,.07 9 -16 25,.28 9 -14 21|B 0 -20 20,.07 -70 40,.28 -34 34|c 0 4,.07 6,.28 3.5|n 0 18,.07 6,.28 14|w 0 0,.28 -12|R 0 12 6,.28 8 6|L 0 -10 -7,.28 -9 -7",
        };
        /// How far each one's light goes, px: its hits' reach (0: the blades' own length).
        static readonly float[] TmReach = { 0f, Game.TwinReach, Game.TwinReach, Game.TwinReaperReach, Game.TwinReach, 0f, 0f, 0f };

        static readonly KtClip[] tmClips = new KtClip[TmMoves.Length];
        static KtClip TmClipOf(int i) => tmClips[i] ?? (tmClips[i] = new KtClip(TmMoves[i]));

        bool TmHas(Player p) => p != null && p.Weapon != null && p.Weapon.Id == WeaponId.TwinBlades && !IsChicken(p);

        /// Its hands and sabres are drawn here, not by TwinBladesLook.cs.
        bool TmOn(Player p) => TmHas(p) && KtOn(p);

        /// Move `i` from `at` on (0: back to the guard), out of the pose it's in.
        static void TmGo(KtBody b, int i, float at)
        {
            System.Array.Copy(b.Now, b.From, KtN);
            foreach (int k in KtRound)
                b.From[k] -= 360f * Mathf.Round(b.From[k] / 360f);
            b.Step = i; b.At = at; b.Stepped = i > 0; b.Legs = TmClipOf(i).End;
        }

        /// Its pose at `t`: the move's, out of the last one and back into the guard.
        static void TmShown(KtBody b, float t, float[] v)
        {
            KtClip g = TmClipOf(0), c = TmClipOf(b.Step);
            float s = t - b.At, back = b.Step == 0 ? 1f : b.Step == TmThrow ? 0f : KtSoft((s - c.End) / 0.2f), into = KtSoft(s / (b.Step == 0 ? 0.12f : KtIn));  // (a throw waits for the catch)
            for (int k = 0; k < KtN; k++)
            {
                float rest = g.At(k, 0f, 0f), at = c.At(k, s, rest);
                if (k == KtYaw || k == KtPitch || k == KtRoll)
                    rest += 360f * Mathf.Round((at - rest) / 360f);
                v[k] = at + (rest - at) * back;
                if (into < 1f)
                    v[k] = Mathf.Lerp(b.From[k], v[k], into);
            }
            float breath = Mathf.Sin(t * 2.6f) * (b.Step == TmThrow ? KtSoft((s - c.End) / 0.2f) : back);
            v[KtHand + 2] += 0.4f * breath; v[KtLeft + 2] += 0.4f * breath; v[KtCrouch] += 0.35f * breath;
        }

        KtBody TmTick(Player p)
        {
            var b = KtBodyFor(p);
            float now = KtClock;
            int step = TwinBladesMotion.StepOf(p.Combo), count = p.Combo >> 3;
            if (step > TwinBladesMotion.Steps.Length)
                step = 0;
            if (b.Count < 0 || now - b.Clock > 0.2f || now < b.Clock)  // first seen: what it's in the middle of
            {
                b.Path.Clear(); b.Path2.Clear();
                TmGo(b, 0, now - 9f);
                var fx = TwinFxOf(p.Id, out var fang);
                if (p.FangOut != 0)
                    TmGo(b, TmThrow, now - (fang != null ? fang.T : 9f));
                else if (fx != null && step > 0)
                    TmGo(b, step, now - fx.T);
                b.Count = count; b.Fang = p.FangOut;
                b.Clock = now; b.Aim = p.Aim; b.Disp = p.Disp;
            }
            float from = Mathf.Max(b.Clock, now - 0.02f);
            if (p.FangOut != 0 && b.Fang == 0)
                TmGo(b, TmThrow, from);
            else if (p.FangOut == 0 && b.Fang != 0)
                TmGo(b, TmCatch, from);
            else if (p.FangOut == 0 && count != b.Count && step > 0)
                TmGo(b, step, from);
            else if (step == 0 && b.Step > 0 && b.Step < TmThrow && now - b.At < b.Legs)
                TmGo(b, 0, now);  // (a parry took it back)
            b.Count = count; b.Fang = p.FangOut;

            float dt = Mathf.Clamp(now - b.Clock, 0f, 0.05f), u = p.Def.BodyR / 18f * MsHeroU, turn = MathX.WrapPi(p.Aim - b.Aim);
            int n = b.Stepped && now - b.At < b.Legs ? Mathf.Clamp(Mathf.CeilToInt(dt / 0.0021f), 1, 20) : 1;
            for (int i = 1; i <= n; i++)
            {
                float f = (float)i / n, t = now - dt * (1f - f);
                TmShown(b, t, b.Now);
                V2 at = b.Disp + (p.Disp - b.Disp) * f;
                TmLeave(b.Path, b, KtHand, KtBlade, KtCut, at, b.Aim + turn * f, u, t);
                TmLeave(b.Path2, b, KtLeft, TmBlade, TmCut, at, b.Aim + turn * f, u, t);
            }
            b.Clock = now; b.Disp = p.Disp; b.Aim = p.Aim;
            TmFade(b.Path, now); TmFade(b.Path2, now);
            return b;
        }

        static void TmFade(List<KtPath> path, float now)
        {
            while (path.Count > 0 && now - path[0].T > TmLife)
                path.RemoveAt(0);
        }

        static void TmLeave(List<KtPath> path, KtBody b, int hand, int blade, int cut, V2 at, float aim, float u, float t)
        {
            var v = b.Now;
            float e = v[cut];
            if (e <= 0.01f && (path.Count == 0 || path[path.Count - 1].E <= 0f))
                return;
            Vector3 h = KtV(v, hand), way = KtWay(v[blade], v[blade + 1]);
            path.Add(new KtPath
            {
                In = KtAt(v, at, aim, u, h + way * 20f), Tip = KtAt(v, at, aim, u, h + way * TmLong), T = t, E = Mathf.Max(0f, e),
                Far = KtAt(v, at, aim, u, h + way * Mathf.Max(TmLong + 4f, TmReach[b.Step] / u - 20f)),
            });
        }

        /// Both arms and the sabres in hand, to WpFlush. False: drawn as from above.
        bool TmSabres(Player p)
        {
            if (!TmOn(p))
                return false;
            var b = KtOf(p);
            if (b == null || !WpPose(p.Disp, 1f, "Sabre", p))
                return false;
            var v = b.Now;
            var was = b.Was;
            TmShown(b, KtClock - 0.012f, was);
            float u = p.Def.BodyR / 18f * MsHeroU;
            V2.Axes(p.Aim, out V2 dir, out V2 side);
            for (int s = 1; s >= -1; s -= 2)
            {
                int h = s > 0 ? KtHand : KtLeft, bl = s > 0 ? KtBlade : TmBlade;
                Vector3 hand = KtV(v, h), x = KtWay(v[bl], v[bl + 1]);
                // its edge the way it cuts; at rest, down
                Vector3 cut = KtUnturn(v, KtTurn(v, hand + x * TmLong) - KtTurn(was, KtV(was, h) + KtWay(was[bl], was[bl + 1]) * TmLong));
                Vector3 edge = Vector3.Lerp(new Vector3(0f, 0f, -1f), cut.normalized, Mathf.Clamp01(cut.magnitude / 5f));
                Vector3 y = Vector3.Cross(Vector3.forward, x).normalized, z = Vector3.Cross(x, y);
                wpHot = v[s > 0 ? KtCut : TmCut] > 0.4f ? TwinTrail.Mix(Rgba.White, 0.4f).WithAlpha(1f) : default(Rgba);
                if (p.FangOut < 2)  // (thrown: empty hands)
                    KtPart("Sabre", hand, x, Mathf.Atan2(Vector3.Dot(edge, z), Vector3.Dot(edge, y)), 1f, u, dir, side);
                wpHot = default(Rgba);
                KtArm(-s, hand, x, u, dir, side);  // (h is on its left here, l on its right)
            }
            WpDone();
            return true;
        }

        /// The chain on a loop, as someone holding Fire plays it (the skin picker's stage): what their Combo is at `t`.
        static int TmChainAt(float t)
        {
            const float rest = 0.9f;  // the guard, before it starts again
            var steps = TwinBladesMotion.Steps;
            float loop = rest;
            foreach (var s in steps)
                loop += s.Dur * s.Next;
            int round = Mathf.FloorToInt(t / loop), i = 0;
            t -= round * loop;
            for (; i < steps.Length - 1 && t >= steps[i].Dur * steps[i].Next; i++)
                t -= steps[i].Dur * steps[i].Next;
            return ((round * steps.Length + i + 1) & 0xffff) << 3 | (i + 1);
        }

        /// Moonlight: a clear film behind each blade, brighter to its edge.
        void TmTrails(KtBody b, bool glow)
        {
            for (int side = 0; side < 2; side++)
            {
                var path = side == 0 ? b.Path : b.Path2;
                for (int i = 1; i < path.Count; i++)
                {
                    KtPath p = path[i - 1], q = path[i];
                    float a = p.E * Mathf.Clamp01(1f - (KtClock - p.T) / TmLife), c = q.E * Mathf.Clamp01(1f - (KtClock - q.T) / TmLife);
                    if (a + c < 0.01f || (q.Tip - p.Tip).sqrMagnitude < 0.01f)
                        continue;
                    a *= a; c *= c;
                    KtSlice(p, q);
                    Rgba moon = TwinTrail, deep = new Rgba(0.2f, 0.36f, 0.72f), white = new Rgba(0.94f, 0.98f, 1f);
                    Vector3 p1 = Vector3.Lerp(p.In, p.Far, 0.93f), q1 = Vector3.Lerp(q.In, q.Far, 0.93f);
                    if (!glow)
                    {
                        TmStrip(p.In, q.In, q.Far, p.Far, deep.WithAlpha(0f), deep.WithAlpha(0f), deep.Mix(moon, 0.4f).WithAlpha(0.62f * c), deep.Mix(moon, 0.4f).WithAlpha(0.62f * a));
                        TmStrip(p1, q1, q.Far, p.Far, moon.WithAlpha(0f), moon.WithAlpha(0f), white.WithAlpha(0.95f * c), white.WithAlpha(0.95f * a));
                    }
                    else
                        TmStrip(Vector3.Lerp(p.In, p.Far, 0.4f), Vector3.Lerp(q.In, q.Far, 0.4f), q.Far, p.Far, moon.WithAlpha(0f), moon.WithAlpha(0f), moon.WithAlpha(0.34f * c), moon.WithAlpha(0.34f * a));
                }
            }
        }

        void TmStrip(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rgba ca, Rgba cb, Rgba cc, Rgba cd) =>
            EfQuadCam(EfCam(a), EfCam(b), EfCam(c), EfCam(d), EfInk(ca), EfInk(cb), EfInk(cc), EfInk(cd));
    }
}
