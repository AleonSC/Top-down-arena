using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Quarterstaff's moves on the figure (Docs/QuarterstaffRework.md), and the light they throw. Each move's poses are Core/QuarterstaffMotion.cs's, the ones the
    /// host times the hits from, laid on from wherever the last move left off (KnightMoves.cs KmLay). The staff itself: Game/QuarterstaffLook.cs.
    ///   - QlStep, once a frame: what each move has done to the floor, and who Gathering Light has hold of (QlMark; what belongs to a place stays there).
    ///   - QlDraw (KtTrails): the circle Halo draws flaring as it closes, the Lantern Slam, a mark on each enemy struck (FxKind.StaffHit), the motes out to the
    ///     allies it heals (StaffMote), and Gathering Light: a thread from every enemy near up into the lantern, one on to every ally, and all of it let go.
    ///   - QlFloorFeel, QlBlow: your own moves' hit-stop and shake (ClipFeel.cs).
    public partial class ArenaApp
    {
        static KmSet QlSet()
        {
            var clips = new string[1 + QuarterstaffMotion.Count];
            clips[0] = QuarterstaffMotion.Guard;
            for (int i = 1; i <= QuarterstaffMotion.Count; i++)
                clips[i] = QuarterstaffMotion.Of(i).Body;
            return new KmSet(clips) { Laid = true, Slip = 16f, Wide = 46f, Light = LbWarm, Deep = new Rgba(0.95f, 0.62f, 0.18f), Rare = LbSun };
        }

        void KmStaff(Player p, ref KmMove o)
        {
            var fx = StaffPlaying(p, out var m);
            if (fx == null)
                return;
            o.Clip = StaffMoveOf(fx); o.T = StaffShown(fx, m); o.By = fx;
        }

        // --- What each move has done so far -----------------------------------------------------------------------------------------

        sealed class QlMark
        {
            public float Shown = -1f;                                   // how far into the move it has got
            public float RingT = -1f, ShutT = -1f, RingR, From, Turn;   // Halo's circle: begun and closed when (the effect's age), how big, from which bearing, how far round
            public float BlowT = -1f, BlowR;                            // the Slam's landing
            public float BurstT = -1f, Reach;                           // Gathering Light let go; how much of its ring shows
            public V2 Ring, Blow;
            public Vector3 Lamp, MoteFrom;                              // the lantern; where a mote set out
            public readonly Dictionary<int, float> Foes = new Dictionary<int, float>(), Friends = new Dictionary<int, float>();  // who it has a thread to, and how far that has got (0 to 1)
        }

        readonly Dictionary<Effect, QlMark> qlMarks = new Dictionary<Effect, QlMark>();
        readonly List<Effect> qlGone = new List<Effect>();
        const int QlThreads = 14;  // at most this many to enemies

        /// Where `p`'s lantern is now (arena x, y; z up).
        Vector3 QlLamp(Player p)
        {
            if (KmOn(p))
            {
                var b = KmOf(p);
                if (b.Seen && (b.Disp - p.Disp).Length < 60f)
                    return b.Tip;
            }
            return EfV(p.Disp + V2.FromAngle(p.Aim) * 60f, 40f);
        }

        void QlStep()
        {
            qlGone.Clear();
            foreach (var f in qlMarks)
                if (f.Key.T >= f.Key.Dur || !game.Effects.Contains(f.Key))
                    qlGone.Add(f.Key);
            foreach (var fx in qlGone)
                qlMarks.Remove(fx);
            foreach (var fx in FxOf(FxKind.StaffStep))
                if (fx.Kind == FxKind.StaffStep && fx.T < fx.Dur && game.Players.TryGetValue(StaffOwnerOf(fx), out var p) && StaffPlaying(p, out var m) == fx)
                    QlStep(fx, m, p, QlMarkOf(fx));
            foreach (var fx in FxOf(FxKind.StaffGather))
                if (fx.Kind == FxKind.StaffGather && fx.T < fx.Dur && game.Players.TryGetValue(StaffOwnerOf(fx), out var p))
                    QlGather(fx, p, QlMarkOf(fx), StaffPlaying(p, out _) == fx);
            foreach (var fx in FxOf(FxKind.StaffMote))
                if (fx.Kind == FxKind.StaffMote && fx.T < fx.Dur && !qlMarks.ContainsKey(fx))
                    QlMarkOf(fx).MoteFrom = game.Players.TryGetValue(Mathf.RoundToInt(fx.Radius), out var p) && KmOn(p) ? QlLamp(p) : EfV(fx.Pos, 30f);
        }

        QlMark QlMarkOf(Effect fx)
        {
            if (!qlMarks.TryGetValue(fx, out var f))
                qlMarks[fx] = f = new QlMark();
            return f;
        }

        void QlStep(Effect fx, QuarterstaffMotion.Move m, Player p, QlMark f)
        {
            float was = f.Shown, s = f.Shown = StaffShown(fx, m), far = Game.StaffFar(p);
            if (m.Land > 0f && was < m.Land && s >= m.Land)
            {
                f.Blow = p.Disp + V2.FromAngle(p.Aim) * (Game.StaffSlamAt * far); f.BlowT = StaffAgeAt(fx, m, m.Land); f.BlowR = game.SlamRadiusOf(p);
                if (p.Id == game.MyId)
                    ClipBlow(0.09f, 11f);  // your own Slam: it shakes whether or not it hits
            }
            if (StaffMoveOf(fx) != QuarterstaffMotion.Halo || s < m.CutFrom || f.ShutT >= 0f)
                return;
            if (f.RingT < 0f)
            {
                f.RingT = fx.T; f.From = p.Aim + m.Bearing(m.CutFrom);
            }
            f.Ring = p.Disp; f.RingR = game.HaloRadiusOf(p) * far;
            f.Turn = MathX.Tau * Mathf.Clamp01((m.Bearing(Mathf.Min(s, m.CutTo)) - m.Bearing(m.CutFrom)) / (m.Bearing(m.CutTo) - m.Bearing(m.CutFrom)));  // (the last of it closes as the lantern stops)
            if (s >= m.CutTo)
                f.ShutT = StaffAgeAt(fx, m, m.CutTo);
        }

        /// Gathering Light: who is near enough, each thread growing out or letting go; `on`: it hasn't been broken off.
        void QlGather(Effect fx, Player p, QlMark f, bool on)
        {
            float was = f.Shown, t = f.Shown = fx.T, dt = Mathf.Clamp(was < 0f ? 0f : t - was, 0f, 0.1f);
            bool pulls = on && t >= Game.GatherFrom && t < Game.GatherBurst;
            f.Ring = p.Disp; f.Lamp = QlLamp(p);
            f.Reach = Mathf.Clamp01(f.Reach + (pulls ? dt / 0.15f : -dt / 0.15f));
            foreach (var e in game.Enemies.Values)
                QlHold(f.Foes, e.Id, pulls && e.Hp > 0f && e.SpawnT <= 0f && (e.Disp - p.Disp).Length < Game.GatherReach + e.Radius, dt, QlThreads);
            foreach (var q in game.Players.Values)
                if (q.Id != p.Id)
                    QlHold(f.Friends, q.Id, pulls && t > Game.GatherFrom + 0.2f && !q.Downed && (q.Disp - p.Disp).Length < Game.GatherReach + q.Def.BodyR, dt, 8);
            if (on && f.BurstT < 0f && t >= Game.GatherBurst && was >= 0f && was < Game.GatherBurst)
            {
                f.BurstT = Game.GatherBurst;
                if (p.Id == game.MyId)
                    ClipBlow(0.07f, 8f);
            }
        }

        static void QlHold(Dictionary<int, float> held, int id, bool on, float dt, int most)
        {
            bool had = held.TryGetValue(id, out float k);
            if (!had && (!on || held.Count >= most))
                return;
            k = Mathf.Clamp01(k + (on ? dt / 0.14f : -dt / 0.12f));
            if (on || k > 0f)
                held[id] = k;
            else
                held.Remove(id);
        }

        // --- The light --------------------------------------------------------------------------------------------------------------

        /// KtTrails: the Quarterstaff's effects; `glow`: the additive pass.
        void QlDraw(bool glow)
        {
            if (!fxOn)
                return;
            foreach (var kv in qlMarks)
            {
                var fx = kv.Key;
                var f = kv.Value;
                switch (fx.Kind)
                {
                    case FxKind.StaffStep: QlStepDraw(fx, f, glow); break;
                    case FxKind.StaffGather: QlGatherDraw(fx, f, glow); break;
                    case FxKind.StaffMote:
                        if (!game.Players.TryGetValue(Mathf.RoundToInt(fx.Pos2.X), out var q))
                            break;
                        int size = Mathf.RoundToInt(fx.Pos2.Y);
                        for (int k = 0; k < Mathf.Min(size, 3); k++)
                            QlSpark(f.MoteFrom, EfV(q.Disp, 30f), (fx.T - 0.03f * k) / Game.StaffMoteTime, size > 2 ? 1.3f : 1f, (k + fx.Pos2.X) % 2f < 1f ? 1f : -1f, glow);
                        break;
                }
            }
            foreach (var fx in FxOf(FxKind.StaffHit))
            {
                if (fx.Kind != FxKind.StaffHit || fx.T >= fx.Dur)
                    continue;
                int move = Mathf.RoundToInt(fx.Pos2.Y) % Game.StaffHitMore;
                oaCol = LbSun;
                EfBegin(fx.Pos, 26f);
                OaHit(EfV(fx.Pos, 26f), fx.Radius, move == QuarterstaffMotion.Gather ? 1.2f : move >= QuarterstaffMotion.Halo ? 1.1f : 1f, fx.T, LbSeed(fx.Pos), glow);
                EfEnd();
            }
        }

        void QlStepDraw(Effect fx, QlMark f, bool glow)
        {
            if (f.ShutT >= 0f)
                QlFlareUp(f.Ring, f.RingR, fx.T - f.ShutT, glow);
            int move = StaffMoveOf(fx);
            var m = QuarterstaffMotion.Of(move);
            if (m.Land <= 0f || !game.Players.TryGetValue(StaffOwnerOf(fx), out var p))
                return;
            if (f.BlowT >= 0f)
            {
                float a = fx.T - f.BlowT;
                EfBegin(f.Blow, 6f);
                LbSlam(f.Blow, f.BlowR, a, LbSeed(f.Blow), glow);  // (LightbringerFxLook.cs)
                EfEnd();
                QlGlare(EfV(f.Blow, 14f), 58f, 1f - a / 0.24f, glow);
            }
            else if (!glow && f.Shown > 0.05f && StaffPlaying(p, out _) == fx)  // where it will come down
            {
                float u = (f.Shown - 0.05f) / (m.Land - 0.05f), r = game.SlamRadiusOf(p);
                V2 c = p.Disp + V2.FromAngle(p.Aim) * (Game.StaffSlamAt * Game.StaffFar(p));
                EfBegin(c, 3f);
                EfWave(c, r, 5f, LbSun.WithAlpha(0.35f + 0.4f * u));
                EfWave(c, r * u, 8f, LbWarm.WithAlpha(0.55f));
                EfEnd();
            }
        }

        void QlGatherDraw(Effect fx, QlMark f, bool glow)
        {
            foreach (var h in f.Foes)
                if (game.Enemies.TryGetValue(h.Key, out var e))
                    QlThread(EfV(e.Disp, 26f + LiftOf(e)), f.Lamp, h.Value, 1f, e.Id, glow);
            foreach (var h in f.Friends)
                if (game.Players.TryGetValue(h.Key, out var q))
                    QlThread(f.Lamp, EfV(q.Disp, 40f), h.Value, 2f, q.Id, glow);
            if (f.Reach > 0f && f.BurstT < 0f)  // the lantern filling up
            {
                float u = Mathf.Clamp01((fx.T - Game.GatherFrom) / (Game.GatherBurst - Game.GatherFrom));
                QlBall(f.Lamp, (8f + 10f * u + 1.2f * Mathf.Sin(fx.T * 40f)) * f.Reach, glow);
                QlGlare(f.Lamp, 22f + 30f * u, (0.5f + 0.4f * u) * f.Reach, glow);
            }
            if (f.BurstT < 0f)
                return;
            float a = fx.T - f.BurstT, k = a / 0.4f;
            QlGlare(f.Lamp, 60f, 1f - a / 0.28f, glow);
            if (k >= 1f)
                return;
            EfBegin(f.Ring, 12f);
            EfWave(f.Ring, Game.GatherReach * (0.15f + 0.85f * KnUp(k)), (glow ? 34f : 18f) * (1f - k), LbSun.WithAlpha((glow ? 0.4f : 0.65f) * (1f - k)));
            if (!glow)
                EfWave(f.Ring, Game.GatherReach * (0.15f + 0.83f * KnUp(k)), 7f * (1f - k), LbWhite.WithAlpha(0.9f * (1f - k)));
            EfEnd();
        }

        /// A star of light, `k` of it left (1 to 0).
        void QlGlare(Vector3 w, float r, float k, bool glow)
        {
            if (k <= 0f)
                return;
            V2 c = new V2(w.x, w.y);
            EfBegin(c, w.z);
            if (glow)
                EfPuff(c, w.z, r * 1.5f * k, LbSun.WithAlpha(0.6f * k));
            else
                for (int i = 0; i < 6; i++)
                {
                    float g = i * MathX.Pi / 3f + 0.3f, l = r * (i % 2 == 0 ? 1f : 0.6f) * (1.25f - 0.25f * k);
                    Vector3 d = new Vector3(Mathf.Cos(g), 0f, Mathf.Sin(g));
                    EfBar(w + d * (l * 0.15f), w + d * l, 5f * k, 0.3f, LbWhite.WithAlpha(0.9f * k), LbSun.WithAlpha(0f));
                }
            EfEnd();
        }

        void QlBall(Vector3 w, float r, bool glow)
        {
            V2 c = new V2(w.x, w.y);
            EfBegin(c, w.z);
            if (glow)
                EfPuff(c, w.z, r * 3.6f, LbSun.WithAlpha(0.6f));
            else
            {
                EfBall(c, w.z, r, LbSun, 14);
                EfBall(c, w.z + 0.8f, r * 0.62f, LbWhite, 12);
            }
            EfEnd();
        }

        /// A mote of light on its way, `u` of the way there (0 to 1), swaying to one `side`, its tail after it.
        void QlSpark(Vector3 from, Vector3 to, float u, float size, float side, bool glow)
        {
            if (u < 0f || u >= 1f)
                return;
            Vector3 d = to - from, sway = new Vector3(-d.y, d.x, 0f).normalized * (26f * side), head = QlSparkAt(from, to, sway, u);
            V2 c = new V2(head.x, head.y);
            EfBegin(c, head.z);
            if (glow)
                EfPuff(c, head.z, 12f * size, LbSun.WithAlpha(0.6f));
            else
            {
                Vector3 was = head;
                for (int i = 1; i <= 9 && u - 0.028f * i >= 0f; i++)
                {
                    Vector3 q = QlSparkAt(from, to, sway, u - 0.028f * i);
                    float k = 1f - i / 10f;
                    EfBar(was, q, 3.6f * size * k, 2.8f * size * k, LbSun.WithAlpha(0.85f * k), LbSun.WithAlpha(0.7f * k));
                    was = q;
                }
                EfBall(c, head.z, 3.6f * size, LbSun, 10);
                EfBall(c, head.z + 0.5f, 1.9f * size, LbWhite, 8);
            }
            EfEnd();
        }

        static Vector3 QlSparkAt(Vector3 from, Vector3 to, Vector3 sway, float v) =>
            Vector3.Lerp(from, to, v * v * (3f - 2f * v)) + (sway + new Vector3(0f, 0f, 56f)) * Mathf.Sin(MathX.Pi * v);

        /// A thread of light from one to the other, slack and swaying, beads of it running along to the end; `k`: how much of it there is.
        void QlThread(Vector3 from, Vector3 to, float k, float size, int seed, bool glow)
        {
            if (k <= 0f)
                return;
            const int N = 12;
            float grow = KnUp(k), t = game.AnimT;
            Vector3 d = to - from, s = new Vector3(-d.y, d.x, 0f).normalized, was = from;
            EfBegin(new V2(from.x, from.y), from.z);
            for (int i = 1; i <= N * grow; i++)
            {
                Vector3 w = QlThreadAt(from, to, s, i / (float)N, t, seed);
                if (glow)
                    EfBar(was, w, 9f * size, 9f * size, LbSun.WithAlpha(0.22f * k), LbSun.WithAlpha(0.22f * k));
                else
                {
                    EfBar(was, w, 3.4f * size, 3.4f * size, LbSun.WithAlpha(0.6f * k), LbSun.WithAlpha(0.6f * k));
                    EfBar(was, w, 1.2f * size, 1.2f * size, LbWhite.WithAlpha(0.9f * k), LbWhite.WithAlpha(0.9f * k));
                }
                was = w;
            }
            if (!glow)
                for (int i = 0; i < 3; i++)
                {
                    float u = Mathf.Repeat(t * 2.2f + i / 3f + seed * 0.37f, 1f);
                    if (u > grow)
                        continue;
                    Vector3 w = QlThreadAt(from, to, s, u, t, seed);
                    EfBall(new V2(w.x, w.y), w.z, 2.4f + 1.1f * size, LbWarm.WithAlpha(k), 8);
                }
            EfEnd();
        }

        static Vector3 QlThreadAt(Vector3 from, Vector3 to, Vector3 side, float u, float t, int seed) =>
            Vector3.Lerp(from, to, u) + (new Vector3(0f, 0f, -14f) + side * (9f * Mathf.Sin(t * 9f + seed * 1.7f + u * 5f))) * Mathf.Sin(MathX.Pi * u);

        /// Halo's line on the floor, as far round as the lantern has been; `shut` s since it closed (less than 0: not yet).
        void QlCircle(V2 c, float r, float from, float turn, float shut)
        {
            float fade = shut < 0f ? 1f : 1f - shut / 0.55f;
            if (fade <= 0f || turn < 0.02f)
                return;
            int n = Mathf.Max(1, Mathf.CeilToInt(turn / 0.13f));
            V2 was = c + V2.FromAngle(from) * r;
            for (int i = 1; i <= n; i++)
            {
                V2 q = c + V2.FromAngle(from + turn * i / n) * r;
                Line(was, q, 13f, StaffAmber.WithAlpha(0.35f * fade));
                Line(was, q, 6f, LbSun.WithAlpha(0.85f * fade));
                Line(was, q, 2.4f, LbWhite.WithAlpha(0.95f * fade));
                was = q;
            }
            if (shut >= 0f)
                GradDisc(c, r, LbSun.WithAlpha(0.1f * fade), LbSun.WithAlpha(0.34f * fade), 40);
        }

        /// ... and the light that stands up off it once it meets itself.
        void QlFlareUp(V2 c, float r, float a, bool glow)
        {
            if (a < 0f || a > 0.5f)
                return;
            float u = a / 0.5f, k = 1f - u;
            EfBegin(c, 10f);
            EfWave(c, r, (glow ? 30f : 14f) * k, LbSun.WithAlpha((glow ? 0.5f : 0.7f) * k));
            if (!glow)
                for (int i = 0; i < 40; i++)
                {
                    V2 q = c + V2.FromAngle(i * MathX.Tau / 40f) * r;
                    EfBar(EfV(q, 2f), EfV(q, 2f + (34f + 20f * EfNoise(i * 7)) * KnUp(u)), 5f * k, 0.4f, LbSun.WithAlpha(0.75f * k), LbWarm.WithAlpha(0f));
                }
            EfEnd();
        }

        // --- The feel --------------------------------------------------------------------------------------------------------------

        /// FxKind.StaffHit, your own: an enemy struck, the first of a step harder than the rest. (The Slam and Gathering Light: with the blow itself, QlStep.)
        void QlBlow(int code)
        {
            bool first = code < Game.StaffHitMore;
            switch (code % Game.StaffHitMore)
            {
                case QuarterstaffMotion.Slam: case QuarterstaffMotion.Gather: break;
                case QuarterstaffMotion.Halo: ClipBlow(first ? 0.05f : 0.01f, first ? 5f : 1.5f); break;
                default: ClipBlow(first ? 0.035f : 0.008f, first ? 3.5f : 1f); break;
            }
        }
    }
}
