using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Halberd's moves on the figure (Docs/HalberdRework.md), and what they do to the floor and to whoever they strike. Each move's poses are Core/HalberdMotion.cs's,
    /// the ones the host times the hits from, laid on from wherever the last move left off (KnightMoves.cs KmLay). The halberd itself: Game/HalberdLook.cs.
    ///   - HbDraw (KtTrails): a thrust's light, dust off the floor under a low or wide cut, the floor struck, everyone Hook hauls in, a mark on each enemy struck
    ///     (FxKind.HalberdHit, HalberdHaul). What belongs to a place stays where the knight stood when it happened (HbFloor).
    ///   - HbBlow, HbFloorFeel: your own moves' hit-stop and shake (ClipFeel.cs).
    public partial class ArenaApp
    {
        static readonly Rgba HbEmber = new Rgba(1f, 0.67f, 0.36f), HbHot = new Rgba(1f, 0.93f, 0.78f), HbDust = new Rgba(0.69f, 0.59f, 0.47f), HbStone = new Rgba(0.4f, 0.34f, 0.28f);

        static KmSet HbSet()
        {
            var clips = new string[HalberdMotion.Guards.Length + HalberdMotion.Count];
            HalberdMotion.Guards.CopyTo(clips, 0);
            for (int i = 1; i <= HalberdMotion.Count; i++)
                clips[HalberdMotion.Guards.Length - 1 + i] = HalberdMotion.Of(i).Body;
            return new KmSet(clips) { Guards = HalberdMotion.Guards.Length, Laid = true, Slip = 16f, Wide = 62f, Light = new Rgba(1f, 0.86f, 0.66f), Deep = new Rgba(0.86f, 0.36f, 0.12f), Rare = new Rgba(1f, 0.72f, 0.3f) };
        }

        void KmHalberd(Player p, ref KmMove o)
        {
            o.Clip = o.Guard = p.HbStance == 1 ? 1 : 0;
            var fx = HbPlaying(p, out var m);
            if (fx == null)
                return;
            o.Guard = m.To; o.Clip = 1 + (int)m.Id; o.T = HbShown(fx, m); o.By = fx;
        }

        // --- The floor, as each move has left it ----------------------------------------------------------------------------------

        struct HbPuffAt { public V2 At, Go; public float T; public int N; }

        sealed class HbFloor
        {
            public float Shown = -1f, StabT = -1f, BurstT = -1f, BurstR;  // how far into the move it has got; when (the effect's age) the thrust went in and the floor was struck
            public V2 Stab, Dir, Burst;
            public readonly List<HbPuffAt> Dust = new List<HbPuffAt>();
        }

        readonly Dictionary<Effect, HbFloor> hbFloors = new Dictionary<Effect, HbFloor>();
        readonly List<Effect> hbGone = new List<Effect>();

        /// A move's dust: from, to (s), how far out (px).
        static bool HbDustOf(HbMove m, out float from, out float to, out float r)
        {
            switch (m)
            {
                case HbMove.LowReap: from = 0.16f; to = 0.46f; r = 178f; return true;
                case HbMove.ReapingWheel: from = 0.24f; to = 0.74f; r = 190f; return true;
                case HbMove.Whirl: from = 0.4f; to = 0.76f; r = 186f; return true;
            }
            from = to = r = 0f;
            return false;
        }

        /// When a move strikes the floor (s; -1 it doesn't), how far ahead and how wide (px).
        static float HbBurstOf(HbMove m, out float ahead, out float r)
        {
            ahead = 0f;
            switch (m)
            {
                case HbMove.ReapingWheel: r = 120f; return HalberdMotion.WheelBurstAt;
                case HbMove.Whirl: r = 110f; return HalberdMotion.WhirlBurstAt;
                case HbMove.GroundRend: ahead = 190f; r = 58f; return HalberdMotion.RendBlowAt;
                case HbMove.Hook: ahead = 154f; r = 54f; return HalberdMotion.HookPullAt + HalberdMotion.HookPullTime;
            }
            r = 0f;
            return -1f;
        }

        /// What a move has done to the floor since the last frame: each thing once, from where the knight is now.
        void HbStep(Effect fx, HalberdMotion.Move m, Player p, HbFloor f)
        {
            float was = f.Shown, s = f.Shown = HbShown(fx, m), far = (fx.Pos2 - fx.Pos).Length / HalberdMotion.BaseReach;
            V2 dir = V2.FromAngle(p.Aim);
            if (m.Strike != null && m.Id != HbMove.ButtStroke && was < m.Strike.At && s >= m.Strike.At)
            {
                f.Stab = p.Disp; f.Dir = dir; f.StabT = fx.T;
            }
            float at = HbBurstOf(m.Id, out float ahead, out float r);
            if (at > 0f && was < at && s >= at)
            {
                f.Burst = p.Disp + dir * (ahead * far); f.BurstT = fx.T; f.BurstR = r * (ahead > 0f ? 1f : far);
            }
            if (p.Id == game.MyId)
                HbFloorFeel(m.Id, was, s);
            if (!HbDustOf(m.Id, out float from, out float to, out r))
                return;
            const float every = 0.012f;
            for (int i = Mathf.Max(0, Mathf.CeilToInt((Mathf.Max(was, from) - from) / every)); from + i * every < Mathf.Min(s, to) && f.Dust.Count < 80; i++)
            {
                V2 go = V2.FromAngle(p.Aim + m.Bearing(from + i * every));
                f.Dust.Add(new HbPuffAt { At = p.Disp + go * (r * far), Go = go, T = fx.T, N = f.Dust.Count });
            }
        }

        /// KtTrails: the Halberd's effects; `glow`: the additive pass.
        void HbDraw(bool glow)
        {
            foreach (var fx in FxOf(FxKind.HalberdStep))
            {
                var m = fx.Kind == FxKind.HalberdStep ? HalberdMotion.Of(HbMoveOf(fx)) : null;
                if (m == null || fx.T >= fx.Dur)
                    continue;
                if (!hbFloors.TryGetValue(fx, out var f))
                    hbFloors[fx] = f = new HbFloor();
                if (!glow && game.Players.TryGetValue(HbOwnerOf(fx), out var p) && HbPlaying(p, out _) == fx)
                    HbStep(fx, m, p, f);
                if (!fxOn)
                    continue;
                float far = (fx.Pos2 - fx.Pos).Length / HalberdMotion.BaseReach;
                if (f.StabT >= 0f)
                {
                    float z = m.Id == HbMove.SecondThrust ? 30f : 27f;
                    HbStab(EfV(f.Stab + f.Dir * 70f, z), EfV(f.Stab + f.Dir * (m.Strike.Reach * far), z - 2f), fx.T - f.StabT, glow);
                }
                if (f.BurstT >= 0f)
                    HbBurst(f.Burst, f.BurstR, fx.T - f.BurstT, (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f) % 997, glow);
                if (!glow)
                    foreach (var d in f.Dust)
                        HbPuff(d, fx.T - d.T);
            }
            if (fxOn)
            {
                foreach (var fx in FxOf(FxKind.HalberdHaul))
                    if (fx.Kind == FxKind.HalberdHaul && fx.T < fx.Dur)
                        HbDrag(fx.Pos, fx.Pos2, fx.T, glow);
                foreach (var fx in FxOf(FxKind.HalberdHit))
                {
                    if (fx.Kind != FxKind.HalberdHit || fx.T >= fx.Dur)
                        continue;
                    int code = Mathf.RoundToInt(fx.Pos2.Y), kind = code % Game.HbHitMore;
                    float size = kind == Game.HbHitWheel || kind == Game.HbHitRend ? 1.3f : kind == (int)HbMove.Hook ? 0.8f : kind == (int)HbMove.Whirl ? 1.15f
                        : kind >= (int)HbMove.Thrust ? (code < Game.HbHitMore ? 1.1f : 0.85f) : 1f;
                    oaCol = HbEmber;
                    EfBegin(fx.Pos, 26f);
                    OaHit(EfV(fx.Pos, 26f), fx.Radius, size, fx.T, (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f) % 9973, glow);
                    EfEnd();
                }
            }
            if (!glow || hbFloors.Count == 0)
                return;
            hbGone.Clear();
            foreach (var f in hbFloors)
                if (f.Key.T >= f.Key.Dur || !game.Effects.Contains(f.Key))
                    hbGone.Add(f.Key);
            foreach (var fx in hbGone)
                hbFloors.Remove(fx);
        }

        /// A thrust's point of light, out and gone.
        void HbStab(Vector3 from, Vector3 to, float a, bool glow)
        {
            if (a < 0f || a > 0.24f)
                return;
            float u = KnUp(Mathf.Clamp01(a / 0.04f)), fade = 1f - Mathf.Clamp01((a - 0.07f) / 0.17f);
            Vector3 q = Vector3.Lerp(from, to, u), d = (to - from).normalized, s = new Vector3(-d.y, d.x, 0f);
            EfBegin(new V2(q.x, q.y), q.z);
            if (glow)
                EfBar(from, q, 6f, 26f * fade, HbEmber.WithAlpha(0f), HbEmber.WithAlpha(0.55f * fade));
            else
            {
                EfBar(from, q, 1f, 15f * fade, HbEmber.WithAlpha(0f), HbEmber.WithAlpha(0.8f * fade));
                EfBar(from, q, 0.5f, 6f * fade, HbHot.WithAlpha(0f), Rgba.White.WithAlpha(0.95f * fade));
                EfBar(q, q + d * 26f, 15f * fade, 0.3f, HbHot.WithAlpha(fade), HbEmber.WithAlpha(0f));
                for (int i = -1; i <= 1; i += 2)
                    EfBar(q - d * 74f + s * (9f * i), q - d * 8f + s * (13f * i), 0.4f, 3f * fade, HbHot.WithAlpha(0f), HbHot.WithAlpha(0.7f * fade));
            }
            EfEnd();
        }

        /// The floor struck: a low wave, dust and broken stone.
        void HbBurst(V2 c, float r, float a, int seed, bool glow)
        {
            if (a < 0f || a > 0.9f)
                return;
            float u = Mathf.Clamp01(a / 0.32f), fade = 1f - u;
            EfBegin(c, 6f);
            if (glow)
            {
                if (u < 1f)
                {
                    EfPuff(c, 8f, r * (0.35f + 0.3f * u), HbEmber.WithAlpha(0.55f * fade * fade));
                    EfWave(c, r * KnUp(u), 16f * fade + 2f, HbEmber.WithAlpha(0.35f * fade));
                }
                EfEnd();
                return;
            }
            if (u < 1f)
            {
                EfWave(c, r * KnUp(u), 13f * fade + 2f, HbDust.WithAlpha(0.75f * fade));
                EfWave(c, r * 0.95f * KnUp(u), 5f * fade + 1f, HbHot.WithAlpha(0.9f * fade));
            }
            for (int i = 0; i < 14; i++)
            {
                float g = i * MathX.Tau / 14f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / (0.6f + 0.2f * EfNoise(seed + i)));
                if (v < 1f)
                    EfPuff(c + V2.FromAngle(g) * (r * (0.3f + 0.75f * KnUp(v))), 4f + 15f * v, 6f + 11f * v, HbDust.WithAlpha(0.3f * (1f - v)));
            }
            for (int i = 0; i < 12; i++)
            {
                float g = i * 2.4f + seed, v = a / (0.5f + 0.15f * EfNoise(seed + i * 3));
                if (v < 1f)
                    EfBall(c + V2.FromAngle(g) * (r * (0.2f + 0.7f * v)), 3f + (52f + 30f * EfNoise(seed + i * 7)) * 4f * v * (1f - v), 2.6f * (1f - 0.5f * v), i % 4 == 0 ? HbEmber : HbStone, 6);
            }
            EfEnd();
        }

        /// Dust off the floor under the blade's end.
        void HbPuff(HbPuffAt d, float a)
        {
            if (a < 0f || a > 0.5f)
                return;
            float v = a / 0.5f;
            V2 c = d.At + d.Go * (22f * KnUp(v));
            EfBegin(c, 4f);
            EfPuff(c, 3f + 11f * v, 5f + 9f * v, HbDust.WithAlpha(0.28f * (1f - v)));
            if (d.N % 3 == 0 && a < 0.25f)
                EfBall(d.At + d.Go * (46f * v), 4f + 80f * v * (1f - v), 1.7f * (1f - a / 0.25f), HbEmber, 6);
            EfEnd();
        }

        /// The line someone is hauled along, and the floor scuffed under them.
        void HbDrag(V2 from, V2 to, float a, bool glow)
        {
            const float dur = HalberdMotion.HookPullTime;
            float u = KnUp(Mathf.Clamp01(a / dur)), fade = 1f - Mathf.Clamp01((a - dur) / 0.3f);
            V2 at = from + (to - from) * u;
            Vector3 p = EfV(from, 16f), q = EfV(at, 16f);
            EfBegin(at, 16f);
            if (glow)
                EfBar(p, q, 1f, 14f * fade, HbEmber.WithAlpha(0f), HbEmber.WithAlpha(0.4f * fade));
            else
            {
                EfBar(p, q, 0.5f, 7f * fade, HbEmber.WithAlpha(0f), HbEmber.WithAlpha(0.75f * fade));
                EfBar(p, q, 0.3f, 2.4f * fade, HbHot.WithAlpha(0f), HbHot.WithAlpha(0.9f * fade));
                for (int i = 0; i < 4 && (i + 0.5f) / 4f <= u; i++)
                    EfPuff(from + (to - from) * ((i + 0.5f) / 4f), 4f + 20f * a, 6f + 14f * a, HbDust.WithAlpha(0.3f * fade));
            }
            EfEnd();
        }

        // --- The feel --------------------------------------------------------------------------------------------------------------

        /// Your own move strikes the floor, or hauls: it shakes whether or not it hits.
        void HbFloorFeel(HbMove m, float was, float s)
        {
            float at = m == HbMove.Hook ? HalberdMotion.HookPullAt : HbBurstOf(m, out _, out _);
            if (at < 0f || was >= at || s < at)
                return;
            switch (m)
            {
                case HbMove.ReapingWheel: ClipBlow(0.03f, 9f); break;
                case HbMove.Whirl: ClipBlow(0.03f, 5f); break;
                default: ClipBlow(0.07f, m == HbMove.Hook ? 7f : 9f); break;
            }
        }

        /// FxKind.HalberdHit, your own: an enemy struck, the first of a cut harder than the rest.
        void HbBlow(int code)
        {
            bool first = code < Game.HbHitMore;
            switch (code % Game.HbHitMore)
            {
                case (int)HbMove.Thrust: ClipBlow(first ? 0.035f : 0.004f, first ? 4f : 0.5f); break;
                case (int)HbMove.SecondThrust: ClipBlow(first ? 0.04f : 0.004f, first ? 4.5f : 0.5f); break;
                case (int)HbMove.ButtStroke: ClipBlow(first ? 0.09f : 0.004f, first ? 7f : 0.5f); break;
                case (int)HbMove.GroundRend: break;  // (with the blow itself: HbFloorFeel)
                case (int)HbMove.Hook: ClipBlow(0.006f, 1.5f); break;
                case (int)HbMove.Whirl: ClipBlow(first ? 0.06f : 0.012f, first ? 6f : 1.5f); break;
                case Game.HbHitWheel: ClipBlow(first ? 0.07f : 0.016f, first ? 7f : 1.5f); break;
                case Game.HbHitRend: ClipBlow(first ? 0.05f : 0.014f, first ? 8f : 3f); break;
                default: ClipBlow(first ? 0.04f : 0.01f, first ? 4f : 1.5f); break;
            }
        }
    }
}
