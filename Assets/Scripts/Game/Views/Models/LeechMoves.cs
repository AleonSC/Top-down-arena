using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Leech Tendrils in the 3D view: the Thresher and Swallow Whole (rules: Core/Thresher.cs, Core/SwallowWhole.cs; what was picked: Docs/LeechTendrilsRework.md).
    ///   - The body's moves are HemoClips.cs's (Thresher, SwallowWhole; SwallowRip, once it's latched on somebody too big), begun by LtSee as their effects come in (HmSee).
    ///   - LtTick, once a frame: what each move's effects have said so far (LtRun), whoever it has hold of put where the tendrils swing them (the host works
    ///     out the same way: Game.ThreshAt) and how high (LtHolds, for LiftOf), and how your own blows feel.
    ///   - DrawLeeches: tubes of wet flesh (LtTube) with mouths (LtMaw), wound round whoever they hold; the slams; the giant leech, the lumps in its throat,
    ///     and the ball it spits. The tendrils in the hand are put away meanwhile (LtAway).
    /// With Visual effects off: the tendrils, the leech and plain rings. The view from above (retired) gets lines.
    public partial class ArenaApp
    {
        static readonly Rgba LtInk = new Rgba(0.13f, 0.004f, 0.02f), LtDark = new Rgba(0.34f, 0.015f, 0.05f), LtWet = new Rgba(0.84f, 0.06f, 0.12f), LtRose = new Rgba(1f, 0.5f, 0.48f), LtHot = new Rgba(1f, 0.16f, 0.2f),
            LtPale = new Rgba(1f, 0.8f, 0.76f), LtBone = new Rgba(0.97f, 0.91f, 0.8f), LtPool = new Rgba(0.3f, 0.005f, 0.03f), LtStone = new Rgba(0.12f, 0.07f, 0.055f), LtCrust = new Rgba(0.33f, 0.2f, 0.15f), LtGrit = new Rgba(0.6f, 0.4f, 0.28f);
        const float LtOut = 0.15f, LtGone = 1.72f;  // s: the tendrils leave the hand; they're back in it
        const float LtBraid = 0.1f, LtBack = 1.9f;  // ...the great leech's

        sealed class LtGrip
        {
            public int Id, K;
            public bool Lifts, Set;
            public V2 From;
        }

        /// One Thresher or Swallow Whole, from what its effects have said.
        sealed class LtRun
        {
            public Effect Fx;  // its press
            public Player P;
            public bool Swallow, Live;
            public float T, Pace = 1f, Cut = -1f;  // how far in, in its own time; how fast that runs; when it was broken off
            public int Beat, Lifted, Fed, Latch, Sips;  // (Latch: who the great leech is latched on, too big to swallow; Sips: mouthfuls seen going down)
            public V2 You, Wound;  // ... and where
            public readonly V2[] Spots = new V2[3];
            public readonly float[] R = new float[3];
            public readonly bool[] Known = new bool[3];
            public readonly List<LtGrip> Grips = new List<LtGrip>();
            public bool Done(float at) => T >= at && (Cut < 0f || at < Cut);
            public float Since(float at) => (T - at) / Pace;
        }
        readonly List<LtRun> ltRuns = new List<LtRun>();
        readonly Dictionary<int, float> ltHeld = new Dictionary<int, float>();

        /// Whether the tendrils `p` holds are out of the hand.
        bool LtAway(Player p)
        {
            foreach (var s in ltRuns)
                if (s.P == p && s.Cut < 0f && s.T > (s.Swallow ? LtBraid : LtOut) && s.T < (s.Swallow ? LtBack : LtGone))
                    return true;
            return false;
        }

        /// How high the tendrils (or a cannonball of them) have it.
        bool LtHolds(Enemy e, out float z) => ltHeld.TryGetValue(e.Id, out z);

        // --- What goes on --------------------------------------------------------------------------------------------------------

        /// HmSee: a move begun, or broken off.
        void LtSee(Effect fx)
        {
            var p = BlbOwner((int)fx.Pos2.X);
            int code = (int)fx.Pos2.Y;
            bool gulp = fx.Kind == FxKind.SwallowWhole;
            if (code == (gulp ? Game.SwallowFxCut : Game.ThreshFxCut))
                HmPlay(p, HmMove.None);
            else if (code == 0)
            {
                float pace = gulp ? 1f : (Game.ThreshTime + Game.ThreshFxTail) / Mathf.Max(0.1f, fx.Dur);
                HmPlay(p, gulp ? HmMove.SwallowWhole : HmMove.Thresher, fx.T * pace, pace);
            }
            else if (gulp && code == Game.SwallowFxLatch)
                HmPlay(p, HmMove.SwallowRip, fx.T);
        }

        /// Once a frame, before the bodies.
        void LtTick()
        {
            ltHeld.Clear();
            foreach (var s in ltRuns)
                s.Live = false;
            LtHear(FxKind.Thresh);
            LtHear(FxKind.SwallowWhole);
            ltRuns.RemoveAll(s => !s.Live);
            foreach (var s in ltRuns)
            {
                s.T = s.Fx.T * s.Pace;
                s.You = s.P.Disp;
                if (s.Latch != 0)
                    LtLatched(s);
                if (s.Swallow)
                    LtSpat(s);
                else
                    LtSwings(s);
                LtFeel(s);
            }
        }

        /// What the effects of one kind say: the presses first, then what came of them.
        void LtHear(FxKind kind)
        {
            bool gulp = kind == FxKind.SwallowWhole;
            foreach (var fx in FxOf(kind))
            {
                if ((int)fx.Pos2.Y != 0 || fx.T >= fx.Dur || !game.Players.TryGetValue((int)fx.Pos2.X, out var p))
                    continue;
                LtRun run = null;
                foreach (var s in ltRuns)
                    if (s.Fx == fx)
                        run = s;
                if (run == null)
                {
                    run = new LtRun { Fx = fx, Swallow = gulp, Pace = gulp ? 1f : (Game.ThreshTime + Game.ThreshFxTail) / Mathf.Max(0.1f, fx.Dur) };
                    V2 dir = V2.FromAngle(p.Aim);
                    for (int i = 0; i < 3; i++)  // (until it's told)
                    {
                        run.Spots[i] = p.Disp + dir * 150f + dir.Orthogonal() * (gulp ? 0f : i == 0 ? -44f : i == 1 ? 44f : 0f);
                        run.R[i] = gulp ? i == 0 ? Game.SwallowR : Game.SwallowSpitR : i == 2 ? Game.ThreshDriveR : Game.ThreshR;
                    }
                    ltRuns.Add(run);
                }
                run.P = p;
                run.Live = true;
            }
            foreach (var fx in FxOf(kind))
            {
                int code = (int)fx.Pos2.Y;
                if (code == 0)
                    continue;
                LtRun run = null;  // (the last one pressed before it)
                foreach (var s in ltRuns)
                    if (s.Live && s.Swallow == gulp && s.P.Id == (int)fx.Pos2.X && s.Fx.T >= fx.T - 0.03f && (run == null || s.Fx.T < run.Fx.T))
                        run = s;
                if (run == null)
                    continue;
                int spot = code - (gulp ? Game.SwallowFxLunge : Game.ThreshFxSpot);
                if (code == (gulp ? Game.SwallowFxCut : Game.ThreshFxCut))
                {
                    if (run.Cut < 0f)
                        run.Cut = run.Fx.T * run.Pace;
                }
                else if (spot >= 0 && spot < (gulp ? 2 : 3))
                {
                    if (gulp && spot == 1 && !run.Known[1] && run.Latch > 0 && fx.Pos.FartherThan(run.Wound, 60f))
                        run.Latch = -1;  // (they got away: it spits at the cursor after all)
                    run.Spots[spot] = fx.Pos;
                    run.R[spot] = fx.Radius;
                    run.Known[spot] = true;
                }
                else if (gulp && code == Game.SwallowFxFed)
                    run.Fed = (int)fx.Radius;
                else if (gulp && code == Game.SwallowFxLatch)
                {
                    if (run.Latch == 0)
                    {
                        run.Wound = fx.Pos;
                        run.Latch = (int)fx.Radius;
                    }
                }
                else
                {
                    int id = (int)fx.Radius;
                    if (run.Grips.Exists(g => g.Id == id))
                        continue;
                    bool lifts = gulp || code < Game.ThreshFxLatch;
                    run.Grips.Add(new LtGrip { Id = id, Lifts = lifts, K = gulp ? code - Game.SwallowFxIn : code % 10, From = fx.Pos });
                    if (lifts)
                        run.Lifted = gulp ? run.Lifted + 1 : (code - Game.ThreshFxHold) / 10;
                }
            }
        }

        /// Whoever a Thresher has hold of is drawn where it swings them.
        void LtSwings(LtRun s)
        {
            if (s.T < Game.ThreshSeize || s.T >= Game.ThreshDrive || s.Cut >= 0f)
                return;
            foreach (var g in s.Grips)
            {
                if (!g.Lifts || !game.Enemies.TryGetValue(g.Id, out var e) || e.Hp <= 0f)
                    continue;
                if (!g.Set)
                {
                    g.Set = true;
                    g.From = e.Disp;
                }
                Vector3 at = LtFlail(s, g.K, s.Lifted, g.From, s.T);
                e.Disp = OrbXY(at);
                ltHeld[e.Id] = at.z;
            }
        }

        static Vector3 LtFlail(LtRun s, int k, int n, V2 from, float t)
        {
            V2 at = Game.ThreshAt(k, n, t, from, s.You, s.Spots, out float z);
            return new Vector3(at.X, at.Y, z);
        }

        /// Latched on somebody: its mouth goes where they go, and each mouthful tugs at them. If they're gone before it rips, it's as if it never was.
        void LtLatched(LtRun s)
        {
            if (s.T >= Game.SwallowSpit)
                return;
            if (!game.Enemies.TryGetValue(s.Latch, out var e) || e.Hp <= 0f)
            {
                if (s.T < Game.SwallowSpit - 0.1f)
                    s.Latch = -1;
                return;
            }
            V2 way = (e.Disp - s.You).Normalized();
            s.Wound = e.Disp - way * (e.Radius * 0.6f);
            if (s.Sips >= s.Fed || s.T < LtSipAt(s.Sips) - 0.12f)
                return;
            s.Sips++;
            if (seenEnemies.TryGetValue(e.Id, out var foe))
                foe.RockV += way * (-0.3f - 0.14f * s.Sips);  // (RockBackLook.cs)
            if (s.P.Id == game.MyId)
                Shake(0.03f + 0.02f * s.Sips);
        }

        /// When mouthful `i` out of somebody it's latched on is down.
        static float LtSipAt(int i) => Game.SwallowGulp + Game.SwallowSip * i;

        /// Whoever is in the ball it spat flies with it.
        void LtSpat(LtRun s)
        {
            if (s.T < Game.SwallowSpit || s.T >= Game.SwallowLand || s.Cut >= 0f)
                return;
            Vector3 b = LtBall(s, s.T);
            foreach (var g in s.Grips)
                if (game.Enemies.TryGetValue(g.Id, out var e) && e.Hp > 0f)
                {
                    float an = g.K * MathX.Tau / Mathf.Max(1, s.Grips.Count) + s.T * 14f;
                    e.Disp = OrbXY(b) + (s.Grips.Count > 1 ? V2.FromAngle(an) * 11f : V2.Zero);
                    ltHeld[e.Id] = Mathf.Max(0f, b.z - 18f + 9f * (g.K % 3));
                }
        }

        // --- How it feels ------------------------------------------------------------------------------------------------------

        static readonly float[] LtThreshAt = { Game.ThreshSeize, Game.ThreshSlam1, Game.ThreshSlam2, Game.ThreshCrack, Game.ThreshDrive }, LtThreshHold = { 0f, 0.05f, 0.05f, 0.03f, 0.09f }, LtThreshPx = { 2f, 8f, 8f, 5f, 13f },
            LtSwallowAt = { Game.SwallowBite, Game.SwallowSpit, Game.SwallowLand }, LtSwallowHold = { 0.07f, 0f, 0.09f }, LtSwallowPx = { 10f, 6f, 13f };

        /// Each blow as it lands: the picture held and shaken for your own, bodies and props knocked about by any.
        void LtFeel(LtRun s)
        {
            var at = s.Swallow ? LtSwallowAt : LtThreshAt;
            while (s.Beat < at.Length && s.T >= at[s.Beat])
            {
                int b = s.Beat++;
                if (s.Cut >= 0f || s.Since(at[b]) > 0.2f)
                    continue;
                if (s.Latch > 0 && b == 2)
                    continue;  // (it all came at once, as it ripped)
                int spot = s.Latch > 0 && b == 1 ? 1 : s.Swallow ? b == 0 ? 0 : b == 2 ? 1 : -1 : b == 1 ? 0 : b == 2 ? 1 : b == 4 ? 2 : -1;
                if (spot >= 0 && In3D)
                    blasts.Add(new BlastSeen { At = s.Latch > 0 && spot == 1 ? s.Wound : s.Spots[spot], R = s.R[spot], T = juiceClock });  // BodyBlows.cs
                if (s.P.Id == game.MyId)
                    OrbBlow((s.Swallow ? LtSwallowHold : LtThreshHold)[s.Latch > 0 && b == 1 ? 2 : b], (s.Swallow ? LtSwallowPx : LtThreshPx)[s.Latch > 0 && b == 1 ? 2 : b]);  // ClipFeel.cs
                else if (spot >= 0 && b == at.Length - 1 && trauma < 0.3f && game.Me != null && game.Me.Pos.DistanceTo(s.Spots[spot]) < 500f)
                    Shake(0.08f);
            }
        }

        // --- Drawn ---------------------------------------------------------------------------------------------------------------

        /// DrawArenaOver: everything of the Leech Tendrils'.
        void DrawLeeches()
        {
            foreach (var s in ltRuns)
                if (!Ef3D)
                    LtFlat(s);
                else if (s.P.VanishT > 0f)
                    continue;
                else if (s.Swallow)
                    LtSwallow(s);
                else
                    LtThresh(s);
        }

        /// The view from above: lines to whoever is held, and rings.
        void LtFlat(LtRun s)
        {
            if (s.Cut < 0f && s.T < Game.ThreshDrive)
                foreach (var g in s.Grips)
                    if (game.Enemies.TryGetValue(g.Id, out var e) && e.GulpBy == 0)
                        Line(s.You, e.Disp, 5f, LtWet);
            for (int i = 0; i < (s.Swallow ? 2 : 3); i++)
            {
                float hit = s.Swallow ? i == 0 ? Game.SwallowBite : Game.SwallowLand : Game.ThreshHit[i];
                if (s.Done(hit) && s.Since(hit) < 0.4f)
                    Arc(s.Spots[i], s.R[i] * OrbEase(s.Since(hit), 0f, 0.3f), 5f, LtHot.WithAlpha(1f - s.Since(hit) / 0.4f), 48);
            }
        }

        Vector3 LtHand(Player p, int side, float ahead) => HmPosed(p) ? HmHand(p, HmBodyOf(p), side, ahead) : Orb3(p.Disp + V2.FromAngle(p.Aim) * (p.Def.BodyR + ahead), 28f);

        void LtThresh(LtRun s)
        {
            float t = s.T, off = s.Cut >= 0f ? OrbLin(t, s.Cut, s.Cut + 0.2f) : OrbLin(t, 1.5f, LtGone), charge = s.Cut >= 0f ? 0f : OrbSoft(t, 0.98f, 1.3f) * (1f - OrbLin(t, 1.46f, 1.5f));
            bool over = t >= Game.ThreshDrive;
            Vector3 hand = LtHand(s.P, 1, 8f);
            V2 ahead = V2.FromAngle(s.P.Aim), side = ahead.Orthogonal();
            if (off < 1f && t > LtOut && !s.P.Downed)
            {
                int i = 0;
                foreach (var g in s.Grips)
                {
                    bool there = game.Enemies.TryGetValue(g.Id, out var e) && e.Hp > 0f;
                    if (!there && (!g.Lifts || over))
                        continue;
                    Vector3 foot = there ? new Vector3(e.Disp.X, e.Disp.Y, LiftOf(e)) : LtFlail(s, g.K, s.Lifted, g.From, Mathf.Max(t, Game.ThreshSeize));
                    LtGrab(s, hand, foot, there ? e.Radius : 14f, i, i, 0.4f + 0.5f * charge, 0.75f * charge, 1f - off);
                    LtPop(foot + new Vector3(0f, 0f, 20f), 17f, s.Since(Game.ThreshSeize), g.K);
                    i++;
                }
                for (int spare = 0; i < Game.ThreshTendrils; i++, spare++)
                {
                    if (s.Lifted == 0)  // nobody to swing: a tendril does it itself
                    {
                        V2 from = s.You + ahead * 92f + side * (i == 0 ? -34f : i == 1 ? 34f : 0f);
                        float u = OrbEase(t, LtOut, Game.ThreshSeize);
                        Vector3 up = new Vector3(0f, 0f, 9f), tip = t < Game.ThreshSeize ? Vector3.Lerp(hand, Orb3(from, 24f), u) : LtFlail(s, i, 3, from, t) + up, was = t < Game.ThreshSeize ? hand : LtFlail(s, i, 3, from, t - 0.02f) + up;
                        tip.z += 14f * (1f - OrbLin(t, 0.28f, 0.4f)) * OrbLin(t, 0.24f, 0.26f);
                        Vector3 go = tip - was;
                        LtWhip(hand, tip, go.sqrMagnitude > 4f ? go.normalized : new Vector3(ahead.X, ahead.Y, -0.1f), i, t, 0.75f * charge, 1f - off);
                    }
                    else  // a second one round whoever is held
                    {
                        var g = s.Grips.Find(x => x.Lifts && x.K == spare % s.Lifted);
                        if (g != null && game.Enemies.TryGetValue(g.Id, out var e) && e.Hp > 0f)
                            LtGrab(s, hand, new Vector3(e.Disp.X, e.Disp.Y, LiftOf(e)), e.Radius, i, i, 0.4f + 0.5f * charge, 0.75f * charge, 1f - off);
                    }
                }
            }
            if (fxOn && s.Cut < 0f)
                LtStreaks(s);
            for (int i = 0; i < 3; i++)
                if (s.Done(Game.ThreshHit[i]))
                    LtSlam(s.Spots[i], s.R[i], s.Since(Game.ThreshHit[i]), 3 + 14 * i, t, i == 2 ? 1.35f : 1f);
            if (s.Cut >= 0f)
                return;
            V2 c = s.Spots[2];
            if (fxOn && t > Game.ThreshCrack)
            {
                LtPop(Orb3(c, 126f), 46f, s.Since(Game.ThreshCrack), 9);
                LtSpray(Orb3(c, 126f), new Vector3(0f, 0f, 0.2f), s.Since(Game.ThreshCrack), 26, 210f, 77, 1f);
            }
            if (t > Game.ThreshLock[2] && !over)
                LtMark(c, s.R[2], OrbLin(t, Game.ThreshLock[2], Game.ThreshDrive));
            if (s.Grips.Count > 0 && t > 1.56f)
                OrbMended(s.P.Disp, s.Since(1.56f), 4);  // (OrbMoves.cs)
            if (fxOn && charge > 0f)
                LtGlow(OrbXY(hand), 50f, LtHot.WithAlpha(0.35f * charge));
        }

        /// Where something will come down: the floor darkening under it, and its edge.
        void LtMark(V2 c, float r, float k)
        {
            EfBegin(c);
            EfDown();
            FanGradient(c, r, new Rgba(0f, 0f, 0f, 0.5f * k), new Rgba(0f, 0f, 0f, 0f), 36);
            Arc(c, r, 2.4f, LtHot.WithAlpha(0.9f * k), 56);
            EfUp();
            EfEnd();
        }

        void LtStreaks(LtRun s)
        {
            V2 ahead = V2.FromAngle(s.P.Aim), side = ahead.Orthogonal();
            int n = s.Lifted == 0 ? 3 : s.Lifted;
            for (int k = 0; k < Mathf.Min(3, n); k++)
            {
                int which = k;
                V2 from = s.You + ahead * 92f + side * (k == 0 ? -34f : k == 1 ? 34f : 0f);
                foreach (var g in s.Grips)
                    if (g.Lifts && g.K == k)
                        from = g.From;
                Func<float, Vector3> way = q => LtFlail(s, which, n, from, q) + new Vector3(0f, 0f, 18f);
                for (int i = 0; i < 2; i++)
                    if (Game.ThreshFlail(k, n, i))
                        LtStreak(way, s.T, Game.ThreshHit[i] - 0.11f, Game.ThreshHit[i], 30f, LtHot);
                LtStreak(way, s.T, Game.ThreshCrack - 0.14f, Game.ThreshCrack, 20f, LtWet);
                LtStreak(way, s.T, Game.ThreshDrive - 0.09f, Game.ThreshDrive, 34f, LtHot);
            }
        }

        // --- Swallow Whole -------------------------------------------------------------------------------------------------------

        /// Which way it faces at `t`: after the cursor, but for the lunge and the spit, which are settled.
        static float LtHeading(LtRun s, float t)
        {
            float aim = s.P.Aim, lunge = (s.Spots[0] - s.You).Angle, spit = (s.Spots[1] - s.You).Angle;
            if (s.Latch > 0 && t >= Game.SwallowBite)
                return aim + MathX.WrapPi((s.Wound - s.You).Angle - aim) * (1f - OrbSoft(t, 1.5f, 1.85f));
            if (t < 0.9f)
                return !s.Known[0] ? aim : aim + MathX.WrapPi(lunge - aim) * OrbSoft(t, Game.SwallowLock, 0.42f) * (1f - OrbSoft(t, 0.62f, 0.9f));
            return !s.Known[1] ? aim : aim + MathX.WrapPi(spit - aim) * OrbSoft(t, Game.SwallowAim, 1.27f) * (1f - OrbSoft(t, 1.6f, 1.85f));
        }

        static Vector3 LtAhead(LtRun s, float h, float x, float y, float z)
        {
            V2 d = V2.FromAngle(h), p = s.You + d * x - d.Orthogonal() * y;
            return new Vector3(p.X, p.Y, z);
        }

        /// How far out its lips are as it spits.
        static float LtLip(LtRun s) => Mathf.Min(Game.SwallowLip, 0.8f * s.Spots[1].DistanceTo(s.You));

        static readonly float[] ltNeck = new float[70];

        /// The great leech's mouth: where, which way, how wide.
        static Vector3 LtGiant(LtRun s, float t, out Vector3 dir, out float open, out float r)
        {
            float far = s.Spots[0].DistanceTo(s.You), lip = LtLip(s), near = Mathf.Min(1f, far / 200f), h = LtHeading(s, t), big = 24f * Mathf.Min(1.5f, s.R[0] / Game.SwallowR);
            int n = 0;
            Action<float, float, float, float, float> K = (at, x, y, z, how) => { ltNeck[n++] = at; ltNeck[n++] = x; ltNeck[n++] = y; ltNeck[n++] = z; ltNeck[n++] = how; };
            bool latched = s.Latch > 0 && t >= Game.SwallowBite;
            if (latched)  // on them till it rips, pulling back with each mouthful; then off, up and over with its mouth full
            {
                far = s.Wound.DistanceTo(s.You);
                K(Game.SwallowBite, far, 0f, 26f, 2f); K(0.62f, far + 5f, 0f, 36f, 0f); K(0.74f, far - 5f, 5f, 42f, 0f); K(0.84f, far + 4f, 0f, 35f, 0f); K(0.91f, far - 7f, -6f, 43f, 0f); K(1f, far + 4f, 0f, 35f, 0f);
                K(1.07f, far - 9f, 6f, 45f, 0f); K(1.15f, far + 3f, 0f, 36f, 0f); K(Game.SwallowSpit, far - 16f, 0f, 48f, 0f); K(1.38f, far * 0.55f, -12f, 118f, 0f); K(1.52f, 46f, -6f, 104f, 0f); K(1.85f, 40f, 0f, 30f, 0f);
            }
            else
            {
            K(0.1f, 34f, 0f, 34f, 0f); K(0.34f, 52f, -8f, 84f, 0f); K(Game.SwallowBite, far, 0f, 24f, 2f); K(0.6f, far - 4f, 0f, 26f, 0f); K(0.84f, 104f * near, 0f, 74f, 0f); K(1.02f, 100f * near, 4f, 78f, 0f);
            K(1.19f, 72f, 0f, 86f, 0f); K(Game.SwallowSpit, lip + 10f, 0f, 46f, 2f); K(1.5f, lip + 4f, 0f, 48f, 0f); K(1.85f, 40f, 0f, 30f, 0f);
            }
            V2 p = Game.KeyedWay(ltNeck, n / 5, t, out float z0);
            r = big * OrbSoft(t, 0.1f, 0.3f) * (1f - OrbSoft(t, 1.62f, 1.85f));
            open = t < 0.34f ? 0.3f * OrbLin(t, 0.2f, 0.34f) : t < 0.5f ? 0.3f + 0.95f * OrbLin(t, 0.34f, 0.42f) : t < 0.54f ? 1.25f * (1f - OrbLin(t, 0.5f, 0.54f)) : t < 1.2f ? 0f
                : t < 1.6f ? 1.05f * OrbLin(t, 1.22f, 1.28f) * (1f - 0.7f * OrbLin(t, 1.38f, 1.6f)) : 0.3f;
            dir = Vector3.Lerp(new Vector3(1f, 0f, 0.5f), new Vector3(1f, 0f, -0.28f), OrbSoft(t, 0.3f, 0.42f));
            dir = Vector3.Lerp(dir, new Vector3(0.75f, 0.1f, 0.65f), OrbSoft(t, 0.6f, 0.84f));
            dir = Vector3.Lerp(dir, new Vector3(1f, 0f, -0.1f), OrbSoft(t, 1.16f, 1.27f)).normalized;
            if (latched)
            {
                open = t < Game.SwallowSpit ? 0.42f - 0.2f * Mathf.Abs(Mathf.Sin((t - Game.SwallowBite) * MathX.Pi / Game.SwallowSip)) : 1.25f * (1f - OrbLin(t, 1.3f, 1.46f));
                dir = Vector3.Lerp(new Vector3(1f, 0f, -0.05f), new Vector3(0.35f, -0.1f, 0.95f), OrbSoft(t, Game.SwallowSpit, 1.42f));
                dir = Vector3.Lerp(dir, new Vector3(1f, 0f, 0.1f), OrbSoft(t, 1.55f, 1.8f)).normalized;
            }
            V2 d = V2.FromAngle(h), w = d * dir.x - d.Orthogonal() * dir.y;
            dir = new Vector3(w.X, w.Y, dir.z);
            return LtAhead(s, h, p.X, p.Y, z0 + (!latched && t > 0.9f && t < 1.2f ? 1.5f * Mathf.Sin(t * 60f) : 0f));
        }

        /// The cannonball on its way.
        static Vector3 LtBall(LtRun s, float t)
        {
            float u = OrbLin(t, Game.SwallowSpit, Game.SwallowLand);
            V2 to = s.Spots[1], from = s.You + (to - s.You).LimitLength(LtLip(s)), at = V2.Lerp(from, to, u);
            return new Vector3(at.X, at.Y, Mathf.Lerp(50f, 24f, u) + 34f * u * (1f - u));
        }

        void LtSwallow(LtRun s)
        {
            float t = s.T, spit = s.Since(Game.SwallowSpit);
            if (t > 0.06f && t < LtBack && !s.P.Downed && (s.Cut < 0f || t < s.Cut + 0.25f))
                LtLeech(s, s.Cut < 0f ? 1f - OrbLin(t, 1.75f, LtBack) : 1f - OrbLin(t, s.Cut, s.Cut + 0.25f));
            if (s.Done(Game.SwallowBite))
                LtSlam(s.Spots[0], s.R[0], s.Since(Game.SwallowBite), 13, t, 1f);
            if (s.Cut >= 0f)
                return;
            for (int i = 0; i < s.Fed; i++)
            {
                float at = s.Latch > 0 ? LtSipAt(i) : Game.SwallowGulp + Game.SwallowGap * i;
                if (t > at)
                    OrbMended(s.P.Disp, t - at, 6 + i * 9);
            }
            if (s.Latch > 0)
            {
                LtRipped(s, spit);
                return;
            }
            if (t > Game.SwallowAim && t < Game.SwallowLand)
                LtMark(s.Spots[1], s.R[1], OrbLin(t, Game.SwallowAim, Game.SwallowLand));
            if (spit > 0f && t < Game.SwallowLand)
            {
                Vector3 b = LtBall(s, t);
                for (int i = 0; i < 16; i++)  // what it wrapped them in
                {
                    float an = OrbRnd(i) * MathX.Tau + t * 14f, q = OrbRnd(i + 20) * 2f - 1f, k = s.Grips.Count == 0 ? 0.55f : 1f;
                    Vector3 o = b + new Vector3(Mathf.Cos(an) * 19f, q * 23f, Mathf.Sin(an) * 20f) * k;
                    EfBall(OrbXY(o), Mathf.Max(3f, o.z), 5f + 5f * OrbRnd(i + 9), LtWet.Mix(LtDark, OrbRnd(i + 4) * 0.5f).WithAlpha(0.92f), 10);
                }
            }
            if (fxOn && spit > 0f)
            {
                LtStreak(q => LtBall(s, q), t, Game.SwallowSpit + 0.01f, Game.SwallowLand, 58f, LtHot);
                V2 dir = (s.Spots[1] - s.You).Normalized();
                Vector3 lip = Orb3(s.You + dir * (LtLip(s) + 16f), 44f);
                LtPop(lip, 46f, spit, 3);
                LtSpray(lip, new Vector3(dir.X, dir.Y, 0.1f), spit, 34, 420f, 71, 0.35f, 3.2f);
            }
            if (s.Done(Game.SwallowLand))
                LtSlam(s.Spots[1], s.R[1], s.Since(Game.SwallowLand), 37, t, 1.35f);
        }

        /// Latched on somebody, and off them again: what runs out of them.
        void LtRipped(LtRun s, float rip)
        {
            V2 way = (s.Wound - s.You).Normalized();
            Vector3 w = Orb3(s.Wound, 38f), back = new Vector3(-way.X, -way.Y, 0.35f);
            if (s.T > Game.SwallowBite && rip < 0f)
            {
                LtGlow(s.Wound, 40f, LtHot.WithAlpha(0.25f + 0.1f * s.Sips));
                if (fxOn)
                    for (int i = 0; i < s.Sips; i++)
                        LtSpray(w, back, s.T - LtSipAt(i) + 0.12f, 9 + 4 * i, 190f, 300 + i * 31, 0.9f, 2.4f);
            }
            if (rip < 0f)
                return;
            LtSlam(s.Wound, s.R[1], rip, 37, s.T, 1.1f);
            if (!fxOn)
                return;
            LtPop(w, 52f, rip, 5);
            LtSpray(w, back, rip, 46, 430f, 401, 0.55f, 3.4f);
            LtSpray(w, new Vector3(back.x * 0.4f, back.y * 0.4f, 1f), rip, 22, 300f, 463, 0.6f, 2.8f);
            LtStreak(q => LtGiant(s, q, out _, out _, out _), s.T, Game.SwallowSpit, 1.46f, 52f, LtWet);
        }

        /// The tendrils winding into one, its lunge, and what goes down its throat and up again.
        void LtLeech(LtRun s, float a)
        {
            float t = s.T, braid = OrbSoft(t, 0.08f, 0.3f);
            Vector3 m = LtGiant(s, t, out Vector3 dir, out float open, out float r), h = Vector3.Lerp(LtHand(s.P, 1, 4f), LtHand(s.P, -1, 4f), 0.5f);
            float len = (m - h).magnitude;
            V2 d = V2.FromAngle(LtHeading(s, t)), sd2 = d.Orthogonal();
            float rise = 26f * (1f - OrbSoft(t, 0.36f, 0.5f)) + 12f;
            var way = LtBez(h, new Vector3(d.X * (30f + 0.1f * len), d.Y * (30f + 0.1f * len), rise), m, dir * (30f + 0.28f * len), 7f, t * 9f);
            if (braid < 1f)
                for (int k = 0; k < 3; k++)
                {
                    float w = 24f * (1f - braid), turn = t * 26f + k * MathX.Tau / 3f;
                    LtTube(u =>
                    {
                        float an = u * 7f + turn, c = Mathf.Cos(an), o = w * Mathf.Sin(MathX.Pi * Mathf.Min(1f, u + 0.12f)) + 5f;
                        return way(u) + new Vector3(sd2.X * c, sd2.Y * c, Mathf.Sin(an)) * o;
                    }, u => 6f + 7f * braid * u, 20, a, 0.5f * braid);
                }
            if (braid <= 0.45f)
                return;
            int lumps = Mathf.Min(3, s.Grips.Count);
            Func<float, float> meal = u =>
            {
                float g = 0f;
                if (s.Latch > 0)
                {
                    for (int i = 0; i <= s.Fed; i++)  // (each mouthful down to you; the last is what it tore off)
                    {
                        float to = i < s.Fed ? LtSipAt(i) : 1.74f;
                        if (t > to - 0.24f && t < to + 0.02f)
                            g += LtGulp(u, Mathf.Lerp(0.97f, 0.12f, OrbSoft(t, to - 0.24f, to)), 0.2f) * (i < s.Fed ? 0.7f : 1f);
                    }
                }
                else if (t > 0.54f && t < 1.3f)
                    for (int i = 0; i < 3; i++)
                    {
                        if (t < 0.94f && i >= lumps || i > 0 && i >= lumps)
                            continue;  // (nobody swallowed: only its own blood comes up)
                        float at = t < 0.94f ? Mathf.Lerp(0.97f, 0.2f, OrbSoft(t, 0.55f + 0.06f * i, 0.82f + 0.05f * i)) : Mathf.Lerp(0.2f, 0.98f - 0.07f * i, OrbSoft(t, 0.97f + 0.03f * (2 - i), 1.18f + 0.02f * i));
                        g += LtGulp(u, at, 0.2f) * 0.75f;
                    }
                return 1f - Mathf.Exp(-1.3f * g);
            };
            float fat = OrbSoft(t, 0.17f, 0.32f), cheek = s.Latch > 0 ? 0.6f * OrbSoft(t, 1.4f, 1.48f) * (1f - OrbSoft(t, 1.5f, 1.6f)) : OrbSoft(t, 1.08f, 1.2f) * (1f - OrbLin(t, 1.26f, 1.3f));
            LtTube(way, u => r * Mathf.Lerp(0.42f, 0.92f, OrbSoft(u, 0f, 0.55f)) * fat * (1f + 0.85f * meal(u)), 36, a, 0.25f * OrbLin(t, 1.05f, 1.2f) * (1f - OrbLin(t, 1.28f, 1.4f)), 0.6f, 16);
            LtMaw(m, dir, r * 1.06f * (1f + 0.35f * cheek) * fat, open, a, 0f, 15);
            Vector3 sd = Vector3.Cross(dir, new Vector3(0f, 0f, 1f)).normalized, top = Vector3.Cross(sd, dir);
            if (r > 4f)
                for (int k = -1; k <= 1; k += 2)  // its eyes
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 e = m - dir * (r * (0.45f + 0.42f * i)) + (sd * (k * 0.68f) + top * 0.72f) * (r * (1f + 0.35f * cheek));
                        EfBall(OrbXY(e), e.z, r * 0.1f, new Rgba(0.05f, 0f, 0.01f, a), 10);
                        EfBall(OrbXY(e), e.z + r * 0.03f, r * 0.05f, LtHot.WithAlpha(a), 8);
                    }
            if (!fxOn || s.Cut >= 0f)
                return;
            LtStreak(q => LtGiant(s, q, out _, out _, out _), t, 0.37f, Game.SwallowBite, 78f, LtWet);
            if (t > Game.SwallowSuck && t < 0.53f)  // the air it breathes in
                for (int i = 0; i < 18; i++)
                {
                    float u = MathX.Fmod(OrbRnd(i) + t * 6f, 1f), an = OrbRnd(i + 20) * MathX.Tau;
                    Vector3 c = m + dir * 30f, o = (dir * 40f + sd * (Mathf.Cos(an) * 46f) + top * (Mathf.Sin(an) * 34f)) * (1f - u);
                    EfStick(c + o, c + o * 0.7f, 0.5f, 3f, LtPale.WithAlpha(0f), LtPale.WithAlpha(0.8f));
                }
        }

        // --- Flesh ---------------------------------------------------------------------------------------------------------------

        /// How a wet hide looks at `p`, its side facing `n`: pale below (`belly`: how much it faces that way), dark at its edges, a shine where the light catches it.
        Color LtSkin(Vector3 p, Vector3 n, float belly, float band, float hot, float a)
        {
            Vector3 v = (pvCam - p).normalized;
            float w = Mathf.Max(0f, Vector3.Dot(n, EfToLight)), f = 1f - Mathf.Abs(Vector3.Dot(n, v)), s = Mathf.Max(0f, Vector3.Dot(n, (v + EfToLight).normalized));
            s *= s; s *= s; s *= s;
            float s2 = s * s;
            s2 *= s2;
            return EfInk(LtDark.Mix(LtWet, Mathf.Clamp01(0.18f + 0.85f * w) * band).Mix(LtRose, Mathf.Clamp01(belly * 1.7f - 0.55f) * (0.35f + 0.5f * w)).Mix(LtHot, hot * (0.45f + 0.35f * band))
                .Mix(LtInk, 0.85f * f * f * f).Mix(LtPale, 0.28f * s + 0.72f * s2).WithAlpha(a));
        }

        static readonly Vector3[] ltMid = new Vector3[49], ltTan = new Vector3[49], ltDown = new Vector3[49];
        static readonly float[] ltRad = new float[49];
        static readonly Vector3[,] ltRing = new Vector3[49, 16], ltNorm = new Vector3[49, 16];
        static readonly Color[,] ltSkinAt = new Color[49, 16];

        /// A limb of it along `way` (0 to 1) in `n` lengths (48 at most), `rad` thick: ringed like a worm, glossy, pale below. `thorns`: along its back.
        void LtTube(Func<float, Vector3> way, Func<float, float> rad, int n, float a = 1f, float hot = 0f, float thorns = 0f, int sides = 10)
        {
            if (a <= 0.01f)
                return;
            if (!fxOn)
            {
                n = Mathf.Max(4, n / 2);
                sides = 6;
                thorns = 0f;
            }
            n = Mathf.Min(48, n);
            Vector3[] p = ltMid, tan = ltTan, down = ltDown;
            var r = ltRad;
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n;
                p[i] = way(u);
                r[i] = Mathf.Max(0.3f, rad(u)) * (i % 2 == 0 ? 1f : 0.9f);
            }
            for (int i = 0; i <= n; i++)
            {
                Vector3 d = p[Mathf.Min(n, i + 1)] - p[Mathf.Max(0, i - 1)];
                tan[i] = d.sqrMagnitude < 1e-5f ? i > 0 ? tan[i - 1] : new Vector3(1f, 0f, 0f) : d.normalized;
            }
            Vector3 low = new Vector3(0f, 0f, -1f), was = low;
            for (int i = 0; i <= n; i++)
            {
                Vector3 y = low - tan[i] * Vector3.Dot(low, tan[i]);
                if (y.sqrMagnitude < 0.05f)
                    y = was - tan[i] * Vector3.Dot(was, tan[i]);
                y = y.normalized;
                was = down[i] = y;
                Vector3 x = Vector3.Cross(tan[i], y);
                for (int s = 0; s < sides; s++)
                {
                    float an = s * MathX.Tau / sides, c = Mathf.Cos(an);
                    Vector3 m = y * c + x * Mathf.Sin(an), q = p[i] + m * r[i];
                    q.z = Mathf.Max(0.4f, q.z);
                    ltRing[i, s] = EfCam(q);
                    ltNorm[i, s] = m;
                    ltSkinAt[i, s] = LtSkin(q, m, c, i % 2 == 0 ? 1f : 0.42f, hot, a);
                }
            }
            for (int i = 0; i < n; i++)
            {
                if (p[i].z < -0.6f * r[i] && p[i + 1].z < -0.6f * r[i + 1])
                    continue;
                Vector3 mid = (p[i] + p[i + 1]) * 0.5f, eye = mid - pvCam;
                float edge = 0.05f * eye.magnitude;
                EfSolidAt(OrbXY(mid));
                for (int s = 0; s < sides; s++)
                {
                    int z = (s + 1) % sides;
                    if (Vector3.Dot(ltNorm[i, s] + ltNorm[i, z], eye) <= edge)
                        EfQuadCam(ltRing[i, s], ltRing[i + 1, s], ltRing[i + 1, z], ltRing[i, z], ltSkinAt[i, s], ltSkinAt[i + 1, s], ltSkinAt[i + 1, z], ltSkinAt[i, z]);
                }
                EfSolidDone();
                if (thorns <= 0f || i % 3 != 1 || i >= n - 1 || r[i] <= 1.6f)
                    continue;
                Vector3 b = p[i] - down[i] * (r[i] * 0.85f);
                if (b.z > 2f)
                    EfCrystal(b, b - down[i] * (r[i] * 0.95f * thorns) + tan[i] * (r[i] * 0.8f * thorns), r[i] * 0.24f, LtBone.Mix(LtWet, 0.55f).WithAlpha(a), LtBone.WithAlpha(a), 0.15f, 1f, 0.5f, 5);
            }
        }

        /// A leech's mouth, its lips round `at`, opening along `dir`: `open` 0 shut to 1; rings of bone teeth.
        void LtMaw(Vector3 at, Vector3 dir, float r, float open, float a = 1f, float hot = 0f, int teeth = 11)
        {
            if (a <= 0.01f || r < 0.6f)
                return;
            dir = dir.normalized;
            Vector3 x = Vector3.Cross(dir, Mathf.Abs(dir.z) > 0.9f ? new Vector3(1f, 0f, 0f) : new Vector3(0f, 0f, 1f)).normalized, y = Vector3.Cross(x, dir);
            float R = r * (0.55f + 0.75f * open);
            Vector3 lip = at + dir * (r * 0.5f);
            bool toward = Vector3.Dot(dir, (at - pvCam).normalized) < 0.15f;
            if (!toward)
                LtFangs(lip, dir, x, y, r, R, open, a, teeth);
            LtTube(u => at + dir * (r * (-0.9f + 1.4f * u)), u => r * Mathf.Lerp(0.95f, 1.06f, OrbSoft(u, 0f, 0.5f)) * Mathf.Lerp(1f, R / r, OrbSoft(u, 0.35f, 1f)), 6, a, hot, 0f, 14);
            if (!toward)
                return;
            EfSolidAt(OrbXY(lip));
            const int n = 16;
            Color rim = EfInk(LtRose.WithAlpha(a)), wet = EfInk(LtWet.Mix(LtHot, hot).WithAlpha(a)), deep = EfInk(LtInk.WithAlpha(a));
            Vector3 m = EfCam(lip - dir * (r * 0.35f * open));
            for (int i = 0; i < n; i++)
            {
                float p = i * MathX.Tau / n, q = (i + 1) * MathX.Tau / n;
                Vector3 u3 = x * Mathf.Cos(p) + y * Mathf.Sin(p), v3 = x * Mathf.Cos(q) + y * Mathf.Sin(q);
                Vector3 u = EfCam(lip + u3 * (R * 1.1f)), v = EfCam(lip + v3 * (R * 1.1f)), ui = EfCam(lip + u3 * (R * 0.8f)), vi = EfCam(lip + v3 * (R * 0.8f));
                EfQuadCam(ui, u, v, vi, wet, rim, rim, wet);
                EfQuadCam(m, ui, vi, m, deep, wet, wet, deep);
            }
            EfSolidDone();
            LtFangs(lip, dir, x, y, r, R, open, a, teeth);
        }

        void LtFangs(Vector3 lip, Vector3 dir, Vector3 x, Vector3 y, float r, float R, float open, float a, int teeth)
        {
            for (int k = 0; k < (fxOn ? 2 : 1); k++)
                for (int i = 0; i < teeth - k * 3; i++)
                {
                    float an = (i + 0.5f * k) * MathX.Tau / (teeth - k * 3);
                    Vector3 d = x * Mathf.Cos(an) + y * Mathf.Sin(an), b = lip + d * (R * (k == 0 ? 0.98f : 0.62f)) - dir * (k * r * 0.2f);
                    Vector3 e = b + dir * (r * (k == 0 ? 0.3f + 0.36f * Mathf.Min(1f, open) : 0.3f)) - d * (R * (0.75f - 0.55f * open) * (k == 0 ? 1f : 0.5f));
                    EfCrystal(b, e, r * (k == 0 ? 0.13f : 0.09f), LtBone.Mix(LtWet, 0.35f).WithAlpha(a), LtBone.WithAlpha(a), 0.12f, 1f, 0.5f, 5);
                }
        }

        /// From `a` setting off along `da` to `b`, coming in along `db`, squirming by `wig`.
        static Func<float, Vector3> LtBez(Vector3 a, Vector3 da, Vector3 b, Vector3 db, float wig = 0f, float ph = 0f)
        {
            Vector3 c = a + da, d = b - db;
            V2 s = (OrbXY(b) - OrbXY(a)).Orthogonal();
            s = s.Length < 1f ? new V2(0f, 1f) : s.Normalized();
            return u =>
            {
                float v = 1f - u, mid = wig * Mathf.Sin(MathX.Pi * u), w = mid * Mathf.Sin(u * 8f + ph), h = 0.6f * mid * Mathf.Sin(u * 6.5f + ph * 1.3f + 1f);
                Vector3 p = a * (v * v * v) + c * (3f * v * v * u) + d * (3f * v * u * u) + b * (u * u * u);
                return new Vector3(p.x + s.X * w, p.y + s.Y * w, p.z + h);
            };
        }

        /// Blood running back down a limb: bumps of it on their way home.
        static float LtGulp(float u, float at, float wide = 0.07f)
        {
            float d = (u - at) / wide;
            return d * d > 1f ? 0f : (1f - d * d) * (1f - d * d);
        }

        /// A tendril from the hand (`a`) to somebody `body` wide at `foot`, and round them. `i`: which of its tendrils.
        void LtGrab(LtRun s, Vector3 a, Vector3 foot, float body, int i, int seed, float squeeze, float hot, float a1)
        {
            float t = s.T, t0 = LtOut + 0.012f * i, reach = OrbEase(t, t0, t0 + 0.11f), side = i % 3 == 0 ? -1f : i % 3 == 1 ? 1f : 0f, r = 6.4f, k = Mathf.Clamp(body / 14f, 0.85f, 3f);
            if (reach <= 0f)
                return;
            V2 d = OrbXY(a) - OrbXY(foot), to = d.LengthSq > 1f ? -d.Normalized() : V2.FromAngle(s.P.Aim), ss = to.Orthogonal();
            float an = d.Angle + (i >= s.Grips.Count ? 2.2f : 0f), lift = 10f + 0.35f * Mathf.Max(0f, foot.z - 10f);
            Vector3 da = new Vector3(to.X * 40f + ss.X * side * 26f, to.Y * 40f + ss.Y * side * 26f, lift);
            Vector3 on = new Vector3(foot.x + Mathf.Cos(an) * 16f * k, foot.y + Mathf.Sin(an) * 16f * k, foot.z + 5f), tip = Vector3.Lerp(a, on, reach);
            float far = (on - a).magnitude;
            Vector3 arc = new Vector3(0f, 0f, Mathf.Min(60f, 0.3f * Mathf.Abs(foot.z)));
            LtTube(LtBez(a, da * Mathf.Min(1f, far / 110f) * reach, tip, (on - a).normalized * (far * 0.25f) - arc, (5f + 0.03f * far) * (1f - 0.5f * squeeze), t * 13f + seed * 2f),
                u => Mathf.Lerp(r * 0.85f, r, u) * (1f + 0.55f * (LtGulp(u, 1f - MathX.Fmod(t * 1.7f + seed * 0.33f, 1f)) + LtGulp(u, 1f - MathX.Fmod(t * 1.7f + seed * 0.33f + 0.5f, 1f))) * OrbLin(t, t0 + 0.15f, t0 + 0.3f)),
                (int)Mathf.Clamp(far / 5.5f, 8f, 46f), a1, hot, 0.7f);
            float wound = OrbSoft(t, t0 + 0.08f, t0 + 0.2f);
            if (wound > 0.03f)
                LtTube(u =>
                {
                    float q = u * wound, turn = an + q * 2f * MathX.Tau, R = (17.5f - 4f * squeeze + 1.2f * Mathf.Sin(t * 9f + q * 9f)) * k;
                    return new Vector3(foot.x + Mathf.Cos(turn) * R, foot.y + Mathf.Sin(turn) * R, foot.z + Mathf.Lerp(5f, 31f * Mathf.Min(1.6f, k), q));
                }, u => r * 0.68f * (1f - 0.62f * u * wound) * (1f + 0.35f * squeeze * Mathf.Max(0f, Mathf.Sin(u * 16f - t * 15f))), (int)(44f * wound) + 4, a1, hot, 0.8f, 8);
            if (reach < 1f)
                LtMaw(tip, on - a, r * 1.5f, 0.9f, a1);
        }

        /// A tendril with nobody in it, its mouth at `tip`, facing `dir`.
        void LtWhip(Vector3 a, Vector3 tip, Vector3 dir, int i, float t, float hot, float a1)
        {
            V2 to = OrbXY(tip) - OrbXY(a), d = to.LengthSq > 1f ? to.Normalized() : new V2(1f, 0f), ss = d.Orthogonal() * (i == 0 ? -26f : i == 1 ? 26f : 0f);
            float far = (tip - a).magnitude, k = Mathf.Min(1f, far / 110f);
            LtTube(LtBez(a, new Vector3(d.X * 40f + ss.X, d.Y * 40f + ss.Y, 10f + 0.35f * Mathf.Max(0f, tip.z - 20f)) * k, tip, dir * (far * 0.2f), 5f + 0.03f * far, t * 13f + i * 2f), u => Mathf.Lerp(5.4f, 8.2f, OrbSoft(u, 0.3f, 1f)),
                (int)Mathf.Clamp(far / 5.5f, 8f, 46f), a1, hot, 0.7f);
            LtMaw(tip, dir, 11f, 0.7f, a1, hot);
        }

        // --- Blood ---------------------------------------------------------------------------------------------------------------

        /// Thrown out of `p` along `dir` (or all round): drops with weight, and the spots they leave.
        void LtSpray(Vector3 p, Vector3 dir, float age, int n, float speed, int seed, float wide = 0.7f, float size = 2.4f)
        {
            const float g = 620f;
            if (age < 0f || age > 1.5f || !fxOn)
                return;
            for (int i = 0; i < n; i++)
            {
                float a = OrbRnd(i + seed) * MathX.Tau;
                Vector3 d = (dir + new Vector3(Mathf.Cos(a), Mathf.Sin(a), OrbRnd(i + seed + 31) - 0.3f) * wide).normalized * (speed * (0.45f + 0.75f * OrbRnd(i + seed + 63)));
                float vz = d.z + 60f, air = (vz + Mathf.Sqrt(vz * vz + 2f * g * Mathf.Max(0f, p.z))) / g, s = size * (0.5f + 0.9f * OrbRnd(i + seed + 91));
                if (age < air)
                {
                    Vector3 at = new Vector3(p.x + d.x * age, p.y + d.y * age, p.z + vz * age - 0.5f * g * age * age), v = new Vector3(d.x, d.y, vz - g * age) * 0.022f;
                    if (at.z < 0f)
                        continue;
                    EfStick(at - v, at, 0.3f, s * 1.5f, LtWet.WithAlpha(0f), LtWet);
                    EfBall(OrbXY(at), at.z, s, LtWet, 8);
                }
                else if (i % 2 == 0)
                {
                    V2 q = new V2(p.x + d.x * air, p.y + d.y * air);
                    float f = 1f - OrbLin(age, air + 0.3f, air + 0.9f);
                    if (f <= 0f)
                        continue;
                    EfBegin(q);
                    EfDown();
                    Circle(q, s * 1.9f, LtPool.Mix(LtWet, 0.35f).WithAlpha(0.9f * f), 10);
                    EfUp();
                    EfEnd();
                }
            }
        }

        /// A pool of it, its edge never still, light on it.
        void LtPuddle(V2 c, float R, float t, float a, int seed)
        {
            if (a <= 0.01f || R < 1f)
                return;
            const int n = 44;
            Func<float, float> e = an => R * (1f + 0.07f * Mathf.Sin(an * 3f + seed + t * 2f) + 0.05f * Mathf.Sin(an * 7f - t * 3f + seed * 2f) + 0.04f * Mathf.Sin(an * 11f + seed));
            Rgba mid = LtPool.Mix(LtWet, 0.3f).WithAlpha(0.96f * a), deep = LtPool.WithAlpha(0.97f * a), rim = LtWet.WithAlpha(0.95f * a);
            EfBegin(c);
            EfDown();
            for (int i = 0; i < n; i++)
            {
                float p = i * MathX.Tau / n, q = (i + 1) * MathX.Tau / n;
                V2 u = V2.FromAngle(p) * e(p), v = V2.FromAngle(q) * e(q);
                VTri(c, deep, c + u * 0.8f, mid, c + v * 0.8f, mid);
                VQuad(c + u * 0.8f, mid, c + v * 0.8f, mid, c + v, rim, c + u, rim);
                Line(c + u, c + v, 1.6f, LtInk.WithAlpha(0.9f * a));
            }
            for (int i = 0; i < 9; i++)
            {
                float an = 3.6f + 1.9f * i / 9f;
                Line(c + V2.FromAngle(an) * (R * 0.84f), c + V2.FromAngle(an + 0.2f) * (R * 0.84f), 2.6f * Mathf.Sin(MathX.Pi * (i + 0.5f) / 9f), LtPale.WithAlpha(0.65f * a));
            }
            EfUp();
            EfEnd();
        }

        void LtCracks(V2 c, float R, float open, float a, int seed, float glow)
        {
            if (a <= 0.01f || open <= 0.01f)
                return;
            const int n = 11;
            EfBegin(c);
            EfDown();
            for (int i = 0; i < n; i++)
            {
                float an = (i + 0.7f * OrbRnd(i + seed)) * MathX.Tau / n, len = R * (0.7f + 0.45f * OrbRnd(i + seed + 20)) * open;
                V2 q = c;
                for (int j = 1; j <= 6; j++)
                {
                    float u = j / 6f, w = (R * 0.05f + 1.4f) * (1.08f - u);
                    V2 e = c + V2.FromAngle(an + 0.3f * (OrbRnd(i * 9 + j + seed) - 0.5f)) * (len * u);
                    Line(q, e, w + 2.4f, LtInk.WithAlpha(0.9f * a));
                    Line(q, e, w, LtWet.Mix(LtHot, glow).WithAlpha(a * (1f - 0.3f * u)));
                    if (glow > 0.1f)
                        Line(q, e, w * 0.4f, LtPale.WithAlpha(a * glow * (1f - u)));
                    q = e;
                }
            }
            EfUp();
            EfEnd();
        }

        /// Something lands hard: a shock, a crown of blood, the floor split and stones flung, a pool left.
        void LtSlam(V2 c, float R, float age, int seed, float t, float power)
        {
            if (age < 0f || age > 1.1f)
                return;
            float e = OrbEase(age, 0f, 0.26f), k = OrbLin(age, 0f, 0.38f);
            if (k < 1f)
            {
                EfBegin(c);
                EfDown();
                if (fxOn)
                    FanGradient(c, R * 1.2f, LtPale.WithAlpha(0.75f * (1f - k) * (1f - k)), LtWet.WithAlpha(0f), 44);
                Arc(c, R * e, 7f * (1f - k) + 1f, LtPale.WithAlpha(1f - k), 56);
                EfUp();
                EfEnd();
            }
            if (!fxOn)
                return;
            LtCracks(c, R * 1.02f, OrbEase(age, 0f, 0.1f), 1f - OrbLin(age, 0.3f, 0.75f), seed, Mathf.Exp(-age * 5f));
            LtPuddle(c, R * 0.5f * OrbEase(age, 0f, 0.2f), t, 0.92f * (1f - OrbLin(age, 0.55f, 1.05f)), seed);
            if (k < 1f)
            {
                EfWave(c, R * e, (18f + 0.3f * R) * (1f - k), LtHot.WithAlpha(0.85f * (1f - k)), 50);
                EfWave(c, R * 0.62f * e, (26f + 0.5f * R) * (1f - k), LtWet.WithAlpha(0.8f * (1f - k)), 44);
            }
            if (age < 0.13f)
                EfPuff(c, 14f, R * (0.42f + 0.3f * age / 0.13f), LtPale.WithAlpha(0.95f * (1f - age / 0.13f)));
            float up = OrbEase(age, 0f, 0.09f) * (1f - OrbSoft(age, 0.14f, 0.42f));
            if (up > 0.03f)
                for (int i = 0; i < 15; i++)  // the crown: it stands for a blink, as a splash does
                {
                    float an = (i + 0.8f * OrbRnd(i + seed + 5)) * MathX.Tau / 15f, h = R * (0.34f + 0.42f * OrbRnd(i + seed + 11)) * power * up;
                    V2 d = V2.FromAngle(an);
                    EfCrystal(Orb3(c + d * (R * 0.34f * (0.5f + 0.5f * e)), 0f), Orb3(c + d * (R * 0.34f + h * 0.55f), h), R * 0.055f * (0.6f + 0.7f * OrbRnd(i + seed + 17)), LtDark, LtWet, 0.3f, 1f, 0.9f, 6);
                }
            LtSpray(Orb3(c, 6f), new Vector3(0f, 0f, 0.9f), age, (int)(26 * power), R * 2.6f + 90f, seed + 40, 1f, 2.7f);
            float fade = 1f - OrbLin(age, 0.55f, 1.05f);
            for (int i = 0; i < 11; i++)
            {
                float vz = 110f + 170f * OrbRnd(i + seed + 60), air = 2f * vz / 620f, far = R * (0.7f + 0.6f * OrbRnd(i + seed + 70)) / air, q = Mathf.Min(age, air), s = 2.4f + 3.6f * OrbRnd(i + seed + 80) * power;
                V2 at = c + V2.FromAngle(OrbRnd(i + seed + 50) * MathX.Tau) * (R * 0.15f + far * q);
                EfBegin(at, Mathf.Max(0f, vz * q - 310f * q * q) + s * 0.5f);
                EfRock(at, s, i + seed + 0.37f * (age < air ? (int)(age * 24f) : 0), LtStone, LtCrust, LtGrit, LtWet.WithAlpha(0.3f), fade);
                EfEnd();
            }
            for (int i = 0; i < 12; i++)
            {
                float an = (i + OrbRnd(i + seed + 2)) * MathX.Tau / 12f, u = OrbLin(age, 0f, 0.5f + 0.2f * OrbRnd(i + seed + 3));
                if (u < 1f)
                    EfPuff(c + V2.FromAngle(an) * (R * (0.35f + 0.55f * OrbEase(u, 0f, 1f))), 6f + 16f * u, R * (0.1f + 0.09f * u), LtWet.Mix(LtDark, 0.4f).WithAlpha(0.45f * (1f - u)));
            }
        }

        /// A bite, a hit.
        void LtPop(Vector3 p, float r, float age, int seed)
        {
            if (age < 0f || age > 0.9f || !fxOn)
                return;
            if (age < 0.18f)
            {
                float k = age / 0.18f;
                EfPuff(OrbXY(p), p.z, r * 0.75f * (1f - k), LtPale.WithAlpha(0.95f));
                OrbHoop(p, r * (0.4f + 1.2f * OrbEase(k, 0f, 1f)), 0f, MathX.Pi / 2f - 0.64f, 3f * (1f - k) + 0.4f, LtHot.WithAlpha(1f - k), 20);
                for (int i = 0; i < 8; i++)
                {
                    Vector3 d = OrbFace(i * MathX.Tau / 8f + seed);
                    EfStick(p + d * (r * (0.5f + 1.2f * k)), p + d * (r * (0.9f + 1.8f * OrbEase(k, 0f, 1f))), 3f * (1f - k), 0.4f, LtPale.WithAlpha(1f - k), LtHot.WithAlpha(1f - k));
                }
            }
            LtSpray(p, new Vector3(0.2f, 0f, 0.5f), age, 9, 130f + 3f * r, seed * 13, 1f, 2f);
        }

        void LtGlow(V2 c, float r, Rgba col)
        {
            EfBegin(c);
            EfDown();
            FanGradient(c, r, col, col.WithAlpha(0f), 32);
            EfUp();
            EfEnd();
        }

        /// The streak behind something swung fast along `way`, from `t0` to `t1`.
        void LtStreak(Func<float, Vector3> way, float t, float t0, float t1, float w, Rgba col)
        {
            const int n = 14;
            float fade = 1f - OrbLin(t, t1, t1 + 0.12f), now = Mathf.Min(t, t1);
            if (t < t0 || fade <= 0f)
                return;
            for (int k = 0; k < 7; k++)
            {
                Vector3 o = OrbFace(k * 2.4f) * (w * 0.5f * Mathf.Sqrt((k + 0.3f) / 7f)), q = way(now) + o;
                float len = 0.008f + 0.005f * OrbRnd(k + 3), fat = w * (0.1f + 0.14f * OrbRnd(k + 11));
                Rgba c = col.Mix(LtPale, 0.5f * OrbRnd(k + 5));
                for (int i = 1; i <= n; i++)
                {
                    Vector3 p = way(Mathf.Max(t0, now - len * i)) + o;
                    float u = Mathf.Min((i - 1f) / 3f, 1f) * (1f - (i - 1f) / n), v = Mathf.Min(i / 3f, 1f) * (1f - i / (float)n);
                    if ((p - q).sqrMagnitude > 0.5f)
                        EfStick(q, p, fat * u, fat * v, c.WithAlpha(0.7f * fade * u), c.WithAlpha(0.7f * fade * v));
                    q = p;
                }
            }
        }
    }
}
