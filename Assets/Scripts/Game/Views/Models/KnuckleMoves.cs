using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Arc Knuckles' moves (Core/ArcKnuckles.cs, ArcKnucklesChain.cs): Sky Breaker's six, the Chain Fist and its Haymaker, the Counter Hammer,
    /// where the whole body throws the punch and goes up in the air with it (Docs/KnuckleMoves3D.md).
    /// A move is a few poses in time in the Katana's words (KtClip, KatanaMoves.cs) with two fists instead of a blade: h the right fist, l the left,
    /// b how much light each leaves behind it (right, left), g the coils' charge. Player.KnuckleCount starts one, each from the pose the last left
    /// you in. H tips its feet onto their toes, T turns them. Up in the air a move with no height of its own takes its legs from KnAirLegs. How high you are (KnBody.Lift) and where the right gauntlet is once it has flown off on its chain (KnBody.Fist) come from the game.
    /// The 3D view takes the pose in BmHero, HeroLean and KnFists; from above, ArcKnucklesLook.cs takes the fists alone.
    /// KnDraw draws what the blows leave in the air, from the effects' ages.
    public partial class ArenaApp
    {
        // --- The moves ---------------------------------------------------------------------------------------------------------

        /// The guard, then each by its KnuckleMove.
        static readonly string[] KnMoves =
        {
            "h 0 13 7 35|l 0 20 -6 34|b 0 0 0|g 0 0|c 0 4|n 0 11|w 0 20|R 0 -7 7|L 0 8 -6|H 0 8 0|T 0 28 0",
            // Jab
            "h 0 13 7 35|l 0 20 -6 34,.025 15 -8 33,.06 41 -1 33,.1 41 -1 33,.2 20 -6 34|b 0 0 0,.03 0 1,.09 0 1,.12 0 0|n 0 11,.06 20,.1 20,.2 12|w 0 20,.03 14,.06 40,.1 40,.2 20|c 0 4,.06 7,.2 5|R 0 -7 7,.06 -8 7,.2 -7 7|L 0 8 -6 0,.03 12 -5 2.2,.06 16 -5 0,.12 16 -5 0,.2 12 -6 0|H 0 8 0,.03 26 -12,.06 34 0,.1 32 0,.2 14 0|T 0 28 0,.06 20 4,.2 28 0",
            // Cross
            "h 0 13 7 35,.035 6 12 33,.08 42 2 33,.13 42 2 33,.24 13 7 35|l 0 20 -6 34,.08 13 -9 35|b 0 0 0,.045 1 0,.11 1 0,.14 0 0|n 0 12,.08 26,.13 26,.24 12|w 0 24,.035 34,.08 -42,.13 -42,.24 10|c 0 5,.08 8,.24 5|R 0 -8 7,.08 -4 5,.13 -4 5,.24 -7 7|L 0 12 -6,.08 15 -6,.24 12 -7|H 0 14 0,.035 24 0,.08 52 0,.13 50 0,.24 14 0|T 0 28 0,.035 18 0,.08 -14 6,.13 -14 6,.24 24 0",
            // Hook: the left, flat and round, the hips and the front foot turning under it
            "h 0 13 7 35,.09 9 9 36,.26 13 7 35|l 0 14 -9 35,.04 7 -18 31,.07 24 -15 34,.09 33 -4 35,.115 31 9 35,.15 24 14 35,.26 20 -6 34|b 0 0 0,.045 0 1,.12 0 1,.16 0 0|g 0 0,.08 .4,.2 0|n 0 14,.04 20,.09 15,.26 12|s 0 0,.04 -7,.1 7,.26 0"
                + "|w 0 -8,.04 -32,.09 40,.14 50,.26 16|c 0 6,.04 9,.09 5,.26 5|R 0 -7 7,.09 -9 8,.26 -7 7|L 0 12 -7,.09 11 -9,.15 11 -9,.26 10 -6|H 0 14 0,.04 6 8,.09 10 46,.15 8 44,.26 10 0|T 0 24 0,.04 28 -6,.09 34 48,.15 34 50,.26 28 0",
            // Rising Uppercut: from the floor, and up off it, turning
            "h 0 13 7 33,.1 6 13 13,.15 24 5 30,.2 13 5 58,.34 12 6 58,.42 14 8 44|l 0 16 -9 35,.12 14 -12 30,.24 4 -15 22,.42 16 -10 36|b 0 0 0,.11 1 0,.22 1 0,.28 0 0|g 0 0,.1 .8,.2 .8,.35 .2|c 0 5,.1 13,.15 6,.2 -2,.42 1|n 0 14,.1 30,.17 4,.24 -14,.42 6|w 0 14,.1 44,.17 -22,.24 -34,.42 0"
                + "|u 0 0,.13 0,.28 46,.42 52|y 0 0,.17 0,.4 -360|R 0 -6 7 0,.12 -5 8 0,.16 1 7 3,.22 11 6 9,.32 8 6 9,.42 -11 8 5|L 0 12 -6 0,.12 11 -7 0,.16 3 -6 0,.22 -9 -6 1,.32 -11 -8 5,.42 9 -7 7|H 0 12 0,.1 34 0,.16 55 40,.22 20 66,.32 24 70,.42 66 18|T 0 24 0,.12 10 10,.22 4 0,.42 4 -4",
            // Air Flurry: right, left, right, left, right
            "h 0 14 8 44,.04 40 3 40,.08 18 9 37,.13 8 11 36,.2 41 2 35,.25 18 9 37,.3 6 13 36,.36 43 0 36,.4 43 0 36|l 0 16 -10 36,.05 14 -10 36,.12 41 -2 37,.17 18 -9 36,.28 41 -3 34,.33 15 -10 36,.4 12 -12 36|b 0 1 0,.05 1 1,.13 1 1,.38 1 1,.4 1 0|g 0 .4,.4 .8"
                + "|u 0 52,.2 56,.4 55|n 0 8,.06 22,.4 26|w 0 0,.04 -34,.12 36,.2 -34,.28 36,.36 -44,.4 -44|c 0 1|p 0 4,.2 10,.4 6|R 0 -11 8 5,.05 -13 8 6,.12 -5 8 5,.2 -13 8 6,.28 -4 8 5,.36 -13.5 8 7,.4 -13.5 8 7|L 0 9 -7 7,.05 11 -7 8,.12 3 -7 7,.2 11 -7 8,.28 2 -7 7,.36 13 -7 9,.4 13 -7 9|H 0 66 18,.05 74 6,.12 54 30,.2 74 6,.28 50 32,.36 80 -8,.4 80 -8|T 0 10 -8",
            // Meteor Hammer: over in a flip, and both fists down
            "h 0 38 3 38,.1 -2 3 56,.15 2 3 55,.2 25 4 10,.4 25 4 10,.75 13 7 35|l 0 14 -10 38,.1 -2 -3 56,.15 2 -3 55,.2 25 -4 10,.4 25 -4 10,.75 20 -6 34|b 0 0 0,.13 1 1,.21 1 1,.24 0 0|g 0 .8,.12 1,.3 1,.5 0"
                + "|u 0 55,.1 69,.15 64,.2 0|p 0 6,.05 0,.15 360|n 0 20,.1 -18,.15 0,.2 52,.4 48,.75 11|c 0 1,.15 0,.2 14,.4 13,.75 4|w 0 -44,.1 0,.4 0,.75 20|R 0 -13 8 6,.05 1 6 11,.1 4 5 12,.15 -4 7 7,.2 -13 8 0,.4 -13 8 0,.75 -7 7 0|L 0 12 -7 8,.05 4 -5 12,.1 5 -5 12.5,.15 7 -7 6,.2 10 -8 0,.4 10 -8 0,.75 8 -6 0|H 0 60 10,.07 34 30,.12 20 16,.16 30 -10,.2 52 0,.4 50 0,.75 8 0|T 0 4 0,.2 18 -8,.4 18 -8,.75 28 0",
            // Chain Fist: wound back and fired, the arm held out behind it
            "h 0 13 7 35,.06 -4 15 33,.1 34 5 31,.6 34 5 31|l 0 20 -6 34,.06 25 -8 34,.12 8 -14 32|b 0 0 0,.08 1 0,.3 1 0,.34 0 0|g 0 0,.07 1,.4 .7|n 0 11,.06 2,.11 26,.6 24|w 0 20,.06 46,.11 -40,.6 -38|c 0 4,.06 6,.11 10|R 0 -7 7,.11 -10 8|L 0 8 -6 0,.06 7 -6 2.5,.11 15 -6 0|H 0 8 0,.06 0 -8,.11 34 0,.6 26 0|T 0 28 0,.06 34 0,.11 10 4",
            // reeling one in, wound up for the Haymaker with it
            "h 0 34 5 31,.05 30 6 31,.17 4 15 30,1.8 4 15 30|l 0 8 -14 32,.15 -6 -18 32|b 0 0 0,.04 1 0,.16 1 0,.2 0 0|g 0 .7,.18 1|n 0 24,.08 -6,.18 2|w 0 -38,.06 -20,.18 -46|c 0 10,.08 13,.18 9|R 0 -10 8,.15 -12 8|L 0 15 -6 0,.07 13 -6 2,.15 14 -7 0|H 0 26 0,.06 6 -10,.17 4 0|T 0 10 4,.17 36 -4",
            // pulled along to a heavy one (as far as .1 until you're there)
            "h 0 34 5 33,.1 40 3 33,.17 4 15 30,1.8 4 15 30|l 0 8 -14 32,.1 -4 -17 26,.2 -6 -18 32|b 0 1 0,.15 1 0,.2 0 0|g 0 .7,.2 1|n 0 24,.05 44,.1 44,.2 2|p 0 0,.05 22,.1 22,.18 0|w 0 -38,.1 -30,.2 -46|c 0 10,.05 0,.1 0,.18 10|R 0 -10 8 0,.06 -13 6 6,.1 -13 6 6,.14 0 7 5,.18 -12 8 0|L 0 14 -6 0,.06 -9 -6 4,.1 -5 -6 7,.14 10 -6 6,.18 14 -7 0|H 0 34 0,.05 72 64,.1 70 40,.18 6 0|T 0 10 0,.18 36 -4",
            // coming back empty
            "h 0 34 5 31,.12 24 7 33,.17 10 9 34,.3 13 7 35|l 0 8 -14 32,.25 20 -6 34|g 0 .7,.25 0|n 0 24,.16 4,.3 11|w 0 -38,.16 26,.3 20|c 0 10,.3 4|R 0 -10 8,.3 -7 7|L 0 14 -6 0,.2 11 -6 1.5,.3 8 -6 0|H 0 26 0,.16 4 -6,.3 8 0|T 0 10 0,.3 28 0",
            // Haymaker
            "l 0 -6 -18 32,.03 -5 -19 33,.075 38 0 34,.3 35 4 32,.7 20 -6 34|h 0 4 15 30,.075 4 14 32,.7 13 7 35|b 0 0 0,.03 0 1,.12 0 1,.16 0 0|g 0 1,.3 .9,.6 0|n 0 2,.075 30,.3 26,.7 11|w 0 -46,.075 46,.3 50,.7 20|c 0 9,.075 10,.7 4|R 0 -12 8,.075 -9 8,.3 -9 8,.7 -7 7|L 0 14 -7 0,.04 17 -6 2.5,.075 19 -6 0,.3 18 -6 0,.5 13 -6 1.5,.7 8 -6 0|H 0 4 0,.075 40 0,.3 36 0,.7 8 0|T 0 36 -4,.075 12 26,.3 12 26,.7 28 0",
            // Counter Hammer: a hop, and both fists down
            "h 0 13 7 35,.13 -3 4 56,.2 0 4 56,.26 25 4 8,.45 25 4 8,.75 13 7 35|l 0 20 -6 34,.13 -3 -4 56,.2 0 -4 56,.26 25 -4 8,.45 25 -4 8,.75 20 -6 34|b 0 0 0,.18 1 1,.27 1 1,.3 0 0|g 0 1,.45 1,.6 0|u 0 0,.07 0,.16 17,.21 15,.26 0"
                + "|n 0 14,.06 28,.16 -22,.26 54,.45 50,.75 11|w 0 10,.13 0,.45 0,.75 20|c 0 6,.06 13,.15 -1,.26 15,.45 14,.75 4|R 0 -7 7 0,.07 -8 8 0,.12 -10 7 3,.17 -8 6 9,.26 -14 8 0,.45 -14 8 0,.75 -7 7 0|L 0 8 -6 0,.07 10 -7 0,.12 3 -6 3,.17 5 -6 11,.26 11 -8 0,.45 11 -8 0,.75 8 -6 0|H 0 8 0,.07 30 6,.12 60 50,.18 50 14,.26 52 0,.45 48 0,.75 8 0|T 0 28 0,.16 4 0,.26 18 -8,.45 18 -8,.75 28 0",
        };
        static readonly KtClip[] knClips = new KtClip[KnMoves.Length];
        static KtClip KnClipOf(KnuckleMove m) => knClips[(int)m] ?? (knClips[(int)m] = new KtClip(KnMoves[(int)m]));

        const float KnHigh = 54f;                       // how high you hang, the figure's units
        const float KnFlySpeed = 1500f, KnWind = 0.1f;  // the gauntlet on its way out (Game.KnuckleChainWind; the host's lands when it touches, this at the middle)

        // --- A player's pose now ----------------------------------------------------------------------------------------------

        struct KnTrail { public Vector3 At; public float T, E; }

        sealed class KnBody
        {
            public readonly KtBody K = new KtBody();     // its pose, as the Katana's drawing asks for it
            public KnuckleMove Move;
            public int Count = -1;
            public float At = 0f, Clock = -99f, Pace = 1f, Trip = 0f;  // the move: since when, how fast; pulled along: for how long
            public float Lift = 0f, Fall = 0f, Feet = 0f;              // how high; falling how fast; how much its feet are the move's
            public float Legs = KnLegs, LegsV = 0f, Climb = 0f, LandAt = -9f, Hit = 0f;  // up there: its legs' scissor (1: the right knee up in front) and how fast it goes; the lift's speed; since it came down, and how hard
            public Vector3 Fist = Vector3.zero, Left = Vector3.zero;   // the right gauntlet in the arena, off on its chain; where it turned back
            public bool Off = false;
            public V2 Disp;
            public float LeapAt = -9f;
            public V2 LeapFrom;
            public readonly List<KnTrail>[] Trails = { new List<KnTrail>(), new List<KnTrail>() };
        }
        readonly Dictionary<int, KnBody> knBodies = new Dictionary<int, KnBody>();

        static readonly Rgba KnBlue = new Rgba(0.3f, 0.72f, 1f), KnHot = new Rgba(0.86f, 0.97f, 1f), KnSun = new Rgba(1f, 0.74f, 0.22f), KnSunHot = new Rgba(1f, 0.95f, 0.78f);

        bool KnHas(Player p) => fxOn && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.ArcKnuckles && !p.Downed;

        /// Moving this way, whole body: the 3D view.
        bool KnOn(Player p) => KnHas(p) && In3D && WpReady && pwSalt == 0;

        KnBody KnBodyOf(Player p) => knBodies.TryGetValue(unchecked(p.Id + pwSalt), out var b) && b.Clock == KnClock ? b : KnTick(p);

        KtBody KnOf(Player p) => KnBodyOf(p).K;

        float KnClock => pwSalt == 0 ? juiceClock : game.AnimT;  // (a menu preview has its own game's)

        /// The right gauntlet's goal: the one the Chain Fist flies at or holds, else as far ahead as it goes.
        Vector3 KnGoal(Player p, KnBody b)
        {
            if (p.KnuckleTarget != 0 && game.Enemies.TryGetValue(p.KnuckleTarget, out var e))
            {
                V2 d = e.Disp - p.Disp, at = e.Disp - (d.Length > 1f ? d.Normalized() : V2.FromAngle(p.Aim)) * (e.Radius * 0.7f);
                return new Vector3(at.X, at.Y, LiftOf(e) + Mathf.Max(12f, e.Radius * 0.95f));
            }
            V2 far = b.Move == KnuckleMove.Drag ? p.KnuckleDashTo + V2.FromAngle(p.Aim) * p.Def.BodyR : p.Disp + V2.FromAngle(p.Aim) * Game.KnuckleChainRange(p);
            return new Vector3(far.X, far.Y, 22f);
        }

        KnBody KnTick(Player p)
        {
            int id = unchecked(p.Id + pwSalt);
            if (!knBodies.TryGetValue(id, out var b))
                knBodies[id] = b = new KnBody();
            float now = KnClock, dt = now - b.Clock, u = p.Def.BodyR / 18f * MsHeroU;
            var v = b.K.Now;
            if (b.Count < 0 || dt > 0.3f || dt < 0f)
            {
                b.Move = KnuckleMove.None; b.Count = p.KnuckleCount; b.At = now - 9f; b.Pace = 1f;
                b.Lift = b.Fall = b.Feet = b.LegsV = b.Climb = 0f; b.Legs = KnLegs; b.LandAt = -9f; b.Disp = p.Disp; b.Off = false;
                foreach (var path in b.Trails)
                    path.Clear();
                for (int k = 0; k < KtN; k++)
                    v[k] = KnClipOf(KnuckleMove.None).At(k, 0f, 0f);
                dt = 0f;
            }
            if (p.KnuckleCount != b.Count || p.KnuckleMove == KnuckleMove.None && b.Move != KnuckleMove.None)
            {
                b.Count = p.KnuckleCount;
                b.Move = p.KnuckleMove;
                b.At = Mathf.Max(now - dt, now - 0.02f);
                b.Pace = b.Move <= KnuckleMove.Hammer || b.Move >= KnuckleMove.Haymaker ? game.KnucklePace(p) : 1f;
                b.Trip = Mathf.Max(Game.KnuckleDragMin, p.KnuckleDashTo.DistanceTo(p.Disp) / Game.KnuckleDragSpeed);
                b.Left = b.Fist;
                System.Array.Copy(v, b.K.From, KtN);
                foreach (int k in KtRound)
                    b.K.From[k] -= 360f * Mathf.Round(b.K.From[k] / 360f);
            }
            float s = now - b.At, t = s * b.Pace;
            var c = KnClipOf(b.Move);
            if (b.Move == KnuckleMove.Drag)
                t = s < b.Trip ? 0.1f * s / b.Trip : 0.1f + s - b.Trip;
            bool own = c.T[KtUp] != null && t <= c.End;

            // how high
            float liftWas = b.Lift;
            if (own)
            {
                b.Lift = c.At(KtUp, t, 0f);
                b.Fall = 0f;
            }
            else if (p.KnuckleAir)
            {
                b.Lift = Mathf.MoveTowards(b.Lift, KnHigh + 2f * Mathf.Sin(now * 3.4f), 340f * dt);  // (floating a little)
                b.Fall = 0f;
            }
            else if (b.Lift > 0f)
            {
                b.Fall += 1500f * dt;
                b.Lift = Mathf.Max(0f, b.Lift - b.Fall * dt);
                if (b.Lift <= 0f)
                {
                    b.LandAt = now;
                    b.Hit = Mathf.Clamp01(b.Fall / 400f);
                }
            }
            if (dt > 0f)
                b.Climb += ((b.Lift - liftWas) / dt - b.Climb) * (1f - Mathf.Exp(-18f * dt));

            // the pose: the move's, on to the guard once it's over, out of the one before
            float over = b.Move == KnuckleMove.None ? 1f : KtSoft((t - c.End) / 0.2f), into = KtSoft(s / 0.045f), late = Mathf.Clamp01(s / 0.12f), up = Mathf.Clamp01(b.Lift / KnHigh), breath = Mathf.Sin(now * 2.6f);
            var guard = KnClipOf(KnuckleMove.None);
            KnAirLegs(b, now, dt);
            // its legs in the air are the hang's where the move was made for the floor (pulled along: once it's there)
            float hang = up * (c.T[KtUp] != null ? 0f : b.Move == KnuckleMove.Drag ? KtSoft((t - 0.1f) / 0.1f) : 1f);
            float landed = (now - b.LandAt) / 0.3f, dip = landed < 0f || landed >= 1f ? 0f : b.Hit * (landed < 0.22f ? KtSoft(landed / 0.22f) : 1f - KtSoft((landed - 0.22f) / 0.78f));  // (its knees take the landing)
            for (int k = 0; k < KtN; k++)
            {
                float rest = guard.At(k, 0f, 0f);
                if (k == KtHand + 2 || k == KtCrouch)
                    rest += 0.35f * breath - 5f * up;
                else if (k == KtLeft + 2)
                    rest -= 0.35f * breath + 7f * up;
                else if (k == KtRoll)
                    rest += 4f * up * Mathf.Sin(now * 2.3f);
                else if (k == KtPitch)
                    rest += (20f + 3f * Mathf.Sin(now * 1.9f)) * up;  // (tipped into the dive to come, its legs out behind it)
                else if (k == KtLean)
                    rest -= 9f * up;  // (its chest up, off its legs)
                else if (k == KtHand + 1 || k == KtLeft + 1)
                    rest += (k == KtHand + 1 ? 6f : -8f) * up;  // (its fists apart)
                else if (KnLeg(k))
                    rest += (knAir[k] - rest) * up;
                else if (k == KtGrip && p.KnuckleArmed)
                    rest = 0.6f + 0.3f * Mathf.Sin(now * 12f);
                float at = c.At(k, t, rest);
                if (KnLeg(k))
                    at += (knAir[k] - at) * hang;
                bool round = k == KtYaw || k == KtPitch || k == KtRoll;
                if (round)
                    rest += 360f * Mathf.Round((at - rest) / 360f);
                at += (rest - at) * over;
                float by = c.T[k] == null && !round ? late : into;
                v[k] = k == KtUp ? b.Lift : by >= 1f ? at : b.K.From[k] + (at - b.K.From[k]) * by;
            }
            v[KtCrouch] += 8f * dip;
            v[KtLean] += 16f * dip;

            // the gauntlet out on its chain
            Vector3 hand = KtAt(v, p.Disp, p.Aim, u, KtV(v, KtHand));
            b.Off = false;
            if (b.Move == KnuckleMove.ChainFist && s > KnWind)
            {
                Vector3 goal = KnGoal(p, b);
                KnFly(b, hand, goal, Mathf.Clamp01((s - KnWind) * KnFlySpeed / Mathf.Max(1f, (goal - hand).magnitude)));
            }
            else if (b.Move == KnuckleMove.Reel && s < Game.KnuckleReelTime + 0.04f)
                KnFly(b, KnGoal(p, b), hand, KtSoft((s - Game.KnuckleReelTime + 0.03f) / 0.07f));
            else if (b.Move == KnuckleMove.Drag && s < b.Trip + 0.06f)
                KnFly(b, KnGoal(p, b), hand, KtSoft((s - b.Trip) / 0.06f));
            else if (b.Move == KnuckleMove.Return && s < 0.17f)
                KnFly(b, b.Left, hand, KtSoft(s / 0.17f));
            else
                b.Fist = hand;

            // its feet: the move's own, unless you're walking and it's a punch you can throw on the way
            if (dt > 0f)
            {
                bool walks = p.Disp.DistanceTo(b.Disp) > 40f * dt, rooted = b.Lift > 1f || own || b.Move == KnuckleMove.Drag && s < b.Trip + 0.1f;
                float feet = b.Move == KnuckleMove.None && !rooted || t > c.End && !rooted ? 0f : rooted || !walks ? 1f : 0f;
                b.Feet = Mathf.MoveTowards(b.Feet, feet, dt / 0.09f);
                if (b.Move == KnuckleMove.Uppercut && t >= 0.15f && t - dt * b.Pace < 0.15f)
                {
                    b.LeapAt = now;
                    b.LeapFrom = p.Disp;
                }
            }
            b.K.Stepped = true;
            b.K.At = juiceClock - 0.45f - 0.12f * (1f - b.Feet);  // (BmHero lets the feet go from .45 s on)
            b.Clock = now; b.Disp = p.Disp;
            foreach (var path in b.Trails)
                while (path.Count > 0 && now - path[0].T > KnTrailLife)
                    path.RemoveAt(0);
            return b;
        }

        const float KnLegs = -0.9f;                   // the scissor its legs hang in
        readonly float[] knAir = new float[KtN];

        static bool KnLeg(int k) => k >= KtFootR && k < KtFootL + 3 || k >= KtHeel && k < KtToes + 2;

        /// Its legs hanging in the air, into knAir: one leg reaching ahead, the other kicked back, spread wide enough to be seen past the body
        /// from the game's camera. They swing against the shoulders and
        /// a moment after them (a spring), pedal a little, trail straight on the way up and come up under it on the way down.
        void KnAirLegs(KnBody b, float now, float dt)
        {
            float to = Mathf.Clamp(KnLegs + (b.K.Now[KtTwist] - 20f) / 45f, -1f, 1f);
            for (float left = Mathf.Min(dt, 0.1f); left > 0f; left -= 0.008f)
            {
                float h = Mathf.Min(left, 0.008f);
                b.LegsV += ((to - b.Legs) * 260f - b.LegsV * 19f) * h;
                b.Legs = Mathf.Clamp(b.Legs + b.LegsV * h, -1.25f, 1.25f);
            }
            float rise = Mathf.Clamp01(b.Climb / 300f), drop = Mathf.Clamp01(-b.Climb / 260f);
            for (int s = 1; s >= -1; s -= 2)
            {
                float a = Mathf.Clamp(s * (b.Legs + 0.36f * Mathf.Sin(now * 4.6f)), -1.1f, 1.1f), f = 0.5f + 0.5f * a;
                int k = s > 0 ? KtFootR : KtFootL, i = s > 0 ? 0 : 1;
                knAir[k] = Mathf.Lerp(-14f, 9f, f);
                knAir[k + 1] = s * Mathf.Lerp(8.2f, 7f, f);
                knAir[k + 2] = Mathf.Lerp(6f, 10f, f) + 0.6f * Mathf.Sin(now * 3.4f + 1.3f * s) - 3f * rise * (1f - f) + 1.5f * drop;
                knAir[KtHeel + i] = Mathf.Lerp(70f, 8f, f) + 5f * Mathf.Sin(now * 3.4f + 0.8f * s) - 25f * drop;
                knAir[KtToes + i] = 9f * s;
            }
        }

        static void KnFly(KnBody b, Vector3 from, Vector3 to, float u)
        {
            b.Off = u < 1f || b.Move == KnuckleMove.ChainFist;
            b.Fist = Vector3.Lerp(from, to, u);
        }

        void KnTrailAdd(KnBody b, int i, Vector3 at, float lit)
        {
            var path = b.Trails[i];
            if (path.Count > 0 && path[path.Count - 1].T > b.Clock)
                path.Clear();
            if (path.Count == 0 || path[path.Count - 1].T < b.Clock)
                path.Add(new KnTrail { At = at, T = b.Clock, E = lit });
        }

        // --- The gauntlets ----------------------------------------------------------------------------------------------------

        /// Where a fist is in the figure's frame, as far as its arm lets it, and the way it points.
        Vector3 KnFist(Player p, float[] v, int s, out Vector3 way)
        {
            Vector3 at = KtV(v, s > 0 ? KtHand : KtLeft), sh;
            if (wpBodies.TryGetValue(p.Id, out var b))
                sh = s > 0 ? b.R : b.L;
            else
                sh = new Vector3(0f, 10.4f * s, 31.5f);
            Vector3 d = at - sh;
            if (d.magnitude > 27f)
                at = sh + d.normalized * 27f;
            // (the forearm's way: from about where the elbow is)
            Vector3 elbow = Vector3.Lerp(sh, at, 0.45f) + new Vector3(-3f, 3f * s, -4f) * Mathf.Clamp01(1.3f - d.magnitude / 27f) * 2f;
            way = (at - elbow).normalized;
            return at;
        }

        /// A place in the arena, in the figure's frame (KtAt, back).
        static Vector3 KnLocal(float[] v, V2 at, float aim, float u, Vector3 p)
        {
            V2.Axes(aim, out V2 dir, out V2 side);
            V2 d = new V2(p.x - at.X, p.y - at.Y);
            return KtUnturn(v, new Vector3(d.Dot(dir) / u, d.Dot(side) / u, p.z / u - KtHips - v[KtUp])) + new Vector3(0f, 0f, KtHips);
        }

        /// Both arms and gauntlets in the move's pose, and the paths their fists leave. False: drawn as from above.
        bool KnFists(Player p)
        {
            if (!KnOn(p) || !WpPose(p.Disp, 1f, "Gauntlet", p))
                return false;
            var b = KnBodyOf(p);
            var v = b.K.Now;
            float u = p.Def.BodyR / 18f * MsHeroU, charge = Mathf.Clamp01(v[KtGrip]);
            bool gold = p.KnuckleArmed || p.KnuckleHooked || b.Move >= KnuckleMove.Haymaker || b.Move == KnuckleMove.Hammer;
            V2.Axes(p.Aim, out V2 dir, out V2 side);
            for (int s = 1; s >= -1; s -= 2)
            {
                Vector3 at = KnFist(p, v, s, out Vector3 way);
                Vector3 thumb = Vector3.Cross(way, Vector3.forward);
                thumb = thumb.magnitude < 0.2f ? new Vector3(0f, -s, 0f) : thumb.normalized;
                if (thumb.y * s > 0f)
                    thumb = -thumb;
                KtArm(s, at, thumb, u, dir, side);
                float lit = Mathf.Clamp01(v[s > 0 ? KtBlade : KtBlade + 1]), hot = Mathf.Max(charge, lit * 0.8f);
                Vector3 fist = at, trail = KtAt(v, p.Disp, p.Aim, u, at + way * 7f);
                if (s > 0 && b.Off)  // fired off on its chain
                {
                    fist = KnLocal(v, p.Disp, p.Aim, u, b.Fist);
                    trail = b.Fist;
                    Vector3 on = fist - at;
                    if (on.magnitude > 2f)
                        way = on.normalized;
                    Vector3 a = KtArena(new Vector3(at.x, at.y, at.z - MsHeldZ), dir, side) * u, e = fist - way * 9f, z = KtArena(new Vector3(e.x, e.y, e.z - MsHeldZ), dir, side) * u;
                    if (on.magnitude > 12f)
                    {
                        wpZ = a.z;
                        WpChain(p.Disp + new V2(a.x, a.y), p.Disp + new V2(z.x, z.y), 1.5f, 6.4f, 1f, "ChainLink", z.z - a.z);
                        wpZ = 0f;
                    }
                }
                wpHot = hot > 0.02f ? (gold ? KnSun : KnBlue).Mix(Rgba.White, (gold ? 0.4f : 0.75f) * hot).WithAlpha(1f) : default(Rgba);
                var g = WpFind("Gauntlet", wpP.Kit);
                if (g != null)
                    wpItems.Add(new WpItem { G = g, At = KtArena(new Vector3(fist.x, fist.y, fist.z - MsHeldZ), dir, side) * u, X = KtArena(way, dir, side), Roll = -0.6f * s, Px = u * KnBig, Sx = 1f, A = 1f, Mirror = s < 0, Tint = Rgba.White, Hot = wpHot });
                wpHot = default(Rgba);
                KnTrailAdd(b, s > 0 ? 0 : 1, trail, lit);
            }
            WpDone();
            return true;
        }
        const float KnTrailLife = 0.13f, KnBig = 0.92f;

        // --- What a blow leaves in the air ------------------------------------------------------------------------------------

        /// One effect of a move, drawn from its age.
        struct KnMark
        {
            public Vector3 At, To;   // arena px, z up (To: where a link goes; how far up a hit's spikes point)
            public float Size, Dir;
            public int Seed;
            public bool Gold;
        }

        /// With the Katana's trails: the fists' paths and what the blows left, the world's pass (what covers), then the glow's (what shines).
        void KnDraw(bool glow)
        {
            foreach (var p in game.Players.Values)
            {
                if (!KnOn(p))
                    continue;
                var b = KnBodyOf(p);
                float charge = b.K.Now[KtGrip];
                EfBegin(p.Disp);
                for (int i = 0; i < 2; i++)
                {
                    KnRibbon(b.Trails[i], glow, b.Move == KnuckleMove.Hammer || b.Move == KnuckleMove.Counter || b.Move == KnuckleMove.Haymaker);
                    if (charge > 0.05f && b.Trails[i].Count > 0)
                        KnCrackle(b.Trails[i][b.Trails[i].Count - 1].At, 9f + 8f * charge, charge, 3, i * 31 + p.Id, glow, p.KnuckleArmed || p.KnuckleHooked);
                }
                EfEnd();
                if (b.Clock - b.LeapAt < 0.4f)
                {
                    var m = new KnMark { At = new Vector3(b.LeapFrom.X, b.LeapFrom.Y, 0f), Size = 64f, Seed = b.Count * 7 };
                    EfBegin(b.LeapFrom);
                    KnLeap(m, b.Clock - b.LeapAt, glow);
                    EfEnd();
                }
            }
            foreach (var fx in FxOf(FxKind.KnuckleHit))
                if (fx.Kind == FxKind.KnuckleHit)
                    KnHitFx(fx, glow);
            foreach (var fx in FxOf(FxKind.KnuckleSlam))
                if (fx.Kind == FxKind.KnuckleSlam)
                {
                    var m = new KnMark { At = new Vector3(fx.Pos.X, fx.Pos.Y, 0f), Size = fx.Radius, Seed = KnSeed(fx), Gold = true };
                    EfBegin(fx.Pos);
                    KnWave(m, fx.T, glow);
                    m.At.z = 8f; m.Size = 1.6f; m.To.z = 1f;
                    KnHit(m, fx.T, glow);
                    EfEnd();
                }
            foreach (var fx in FxOf(FxKind.KnuckleArc))
                if (fx.Kind == FxKind.KnuckleArc)
                {
                    EfBegin((fx.Pos + fx.Pos2) * 0.5f, 18f);
                    KnLinkBolt(new KnMark { At = new Vector3(fx.Pos.X, fx.Pos.Y, 19f), To = new Vector3(fx.Pos2.X, fx.Pos2.Y, 12f), Size = 1f, Seed = KnSeed(fx) }, fx.T, glow);
                    EfEnd();
                }
        }

        static int KnSeed(Effect fx) => (int)(fx.Pos.X * 3.1f + fx.Pos.Y * 7.7f + fx.Pos2.Y * 13f) & 0xffff;

        /// A blow that connected (Game.KnuckleHitCue).
        void KnHitFx(Effect fx, bool glow)
        {
            int code = (int)fx.Pos2.Y;
            var move = (KnuckleMove)(code % 100);
            bool air = code >= 100 && move != KnuckleMove.Uppercut;  // (that one starts on the floor)
            if (move == KnuckleMove.Hammer || move == KnuckleMove.Counter)
                return;  // (its shockwave is its look)
            game.Players.TryGetValue((int)fx.Pos2.X, out var p);
            V2 d = p != null ? fx.Pos - p.Disp : V2.Zero, way = d.Length > 1f ? d.Normalized() : new V2(1f, 0f), at = move == KnuckleMove.Thrown ? fx.Pos : fx.Pos - way * 9f;
            float size = move == KnuckleMove.Jab ? 0.75f : move == KnuckleMove.Cross ? 1f : move == KnuckleMove.Hook ? 1.1f : move == KnuckleMove.Uppercut ? 1.35f : move == KnuckleMove.Flurry ? 0.65f : move == KnuckleMove.Haymaker ? 1.9f : 1.1f;
            var m = new KnMark { At = new Vector3(at.X, at.Y, air ? 58f : 23f), Size = size, Dir = way.Angle, Seed = KnSeed(fx), Gold = fx.Color.R > 0.8f, To = new Vector3(0f, 0f, move == KnuckleMove.Uppercut ? 2.2f : 0f) };
            EfBegin(at, m.At.z);
            KnHit(m, fx.T, glow);
            if (move == KnuckleMove.ChainFist)
                KnShock(new KnMark { At = m.At, To = new Vector3(22f, 0f, 0f), Size = 0.4f, Seed = m.Seed }, fx.T, glow);
            else if (move == KnuckleMove.Haymaker)
            {
                m.Size = 90f;
                KnClap(m, fx.T, glow);
            }
            EfEnd();
        }

        static int KnTick(float a, float per = 24f) => Mathf.FloorToInt(a * per);
        static Rgba KnCol(KnMark m) => m.Gold ? KnSun : KnBlue;
        static Rgba KnCore(KnMark m) => m.Gold ? KnSunHot : KnHot;
        static float KnUp(float u) { u = Mathf.Clamp01(u); return 1f - (1f - u) * (1f - u) * (1f - u); }

        /// A fist's path, rounded between the frames: a broad streak (gold behind the big ones), a white core.
        void KnRibbon(List<KnTrail> path, bool glow, bool gold)
        {
            const int sub = 4;
            int n = path.Count;
            if (n < 2)
                return;
            knSmooth.Clear();
            for (int i = 0; i + 1 < n; i++)
            {
                Vector3 p0 = path[Mathf.Max(0, i - 1)].At, p1 = path[i].At, p2 = path[i + 1].At, p3 = path[Mathf.Min(n - 1, i + 2)].At;
                for (int k = 0; k < (i + 2 == n ? sub + 1 : sub); k++)
                {
                    float u = (float)k / sub, u2 = u * u, u3 = u2 * u;
                    knSmooth.Add(new KnTrail
                    {
                        At = (p1 * 2f + (p2 - p0) * u + (p0 * 2f - p1 * 5f + p2 * 4f - p3) * u2 + (p1 * 3f - p0 - p2 * 3f + p3) * u3) * 0.5f,
                        T = Mathf.Lerp(path[i].T, path[i + 1].T, u), E = Mathf.Lerp(path[i].E, path[i + 1].E, u),
                    });
                }
            }
            if (glow)
                KnStrip(26f, gold ? KnSun : KnBlue, 0.3f);
            else
            {
                KnStrip(15f, gold ? KnSun : KnBlue, 0.6f);
                KnStrip(6f, gold ? KnSunHot : KnHot, 0.95f);
            }
        }
        readonly List<KnTrail> knSmooth = new List<KnTrail>();

        /// The smoothed path as one strip facing the camera, `wide` at the fist and thinner to its tail.
        void KnStrip(float wide, Rgba col, float alpha)
        {
            Vector3 l = Vector3.zero, r = Vector3.zero, side = Vector3.zero;
            float was = 0f;
            for (int i = 0; i < knSmooth.Count; i++)
            {
                KnTrail q = knSmooth[i];
                Vector3 d = knSmooth[Mathf.Min(knSmooth.Count - 1, i + 1)].At - knSmooth[Mathf.Max(0, i - 1)].At;
                float left = Mathf.Clamp01(1f - (juiceClock - q.T) / KnTrailLife), a = alpha * q.E * left;
                if (d.sqrMagnitude > 0.02f)
                {
                    Vector3 s = EfAcross(d);
                    side = Vector3.Dot(s, side) < 0f ? -s : s;
                }
                Vector3 c = EfCam(q.At), h = side * (wide * 0.5f * left);
                if (i > 0 && a + was > 0.01f)
                {
                    EfSliceAt(new V2(q.At.x, q.At.y));
                    Color ca = EfInk(col.WithAlpha(was)), cb = EfInk(col.WithAlpha(a));
                    EfQuadCam(l, c + h, c - h, r, ca, cb, cb, ca);
                }
                l = c + h; r = c - h; was = a;
            }
        }

        /// Small arcs jumping about a point.
        void KnCrackle(Vector3 at, float r, float a, int n, int seed, bool glow, bool gold = false)
        {
            int s = seed + KnTick(juiceClock, 30f) * 17;
            Rgba c = gold ? KnSun : KnBlue, h = gold ? KnSunHot : KnHot;
            if (glow)
            {
                EfPuff(new V2(at.x, at.y), at.z, r * 1.3f, c.WithAlpha(0.22f * a));
                return;
            }
            for (int i = 0; i < n; i++)
            {
                Vector3 d = new Vector3(EfNoise(s + i * 5), EfNoise(s + i * 11 + 3), EfNoise(s + i * 23 + 7) * 0.8f).normalized, q = at + d * r;
                q.z = Mathf.Max(1f, q.z);
                EfBolt(at + d * r * 0.25f, q, 0.9f, r * 0.28f, c.WithAlpha(0.5f * a), h.WithAlpha(a), s + i * 3, 4);
            }
        }

        /// A fist landing: a white core, spikes thrown the way it went, a ring square to it, arcs.
        void KnHit(KnMark m, float a, bool glow)
        {
            float life = 0.2f + 0.08f * m.Size, u = a / life;
            if (u >= 1f)
                return;
            float fade = (1f - u) * (1f - u), out_ = KnUp(u * 1.4f), k = m.Size;
            V2 at = new V2(m.At.x, m.At.y);
            Vector3 way = new Vector3(Mathf.Cos(m.Dir), Mathf.Sin(m.Dir), m.To.z).normalized, across = Vector3.Cross(way, Vector3.forward).normalized, up = Vector3.Cross(across, way);
            Rgba c = KnCol(m), h = KnCore(m);
            if (glow)
            {
                EfPuff(at, m.At.z, (16f + 26f * out_) * k, c.WithAlpha(0.6f * fade));
                return;
            }
            EfPuff(at, m.At.z, (13f - 6f * u) * k, h.WithAlpha(0.95f * fade));
            int seed = m.Seed;
            for (int i = 0; i < 9; i++)
            {
                float ang = i * MathX.Tau / 9f + EfNoise(seed + i), wide = 0.55f + 0.5f * EfNoise(seed + i * 3);
                Vector3 d = (way * (1.1f + 0.4f * EfNoise(seed + i * 7)) + (across * Mathf.Cos(ang) + up * Mathf.Sin(ang)) * wide * 1.3f).normalized;
                float l0 = (6f + 30f * out_) * k, l1 = l0 + (20f + 9f * EfNoise(seed + i * 13)) * k * (1f - u);
                Vector3 p = m.At + d * l0, q = m.At + d * l1;
                if (p.z > 0f && q.z > 0f)
                    EfBar(p, q, 3.4f * k * (1f - u), 0.4f, h.WithAlpha(fade), c.WithAlpha(fade));
            }
            KnRing(m.At, (across * 0.72f + way * 0.7f).normalized, up, (8f + 26f * out_) * k, 3.4f * k * (1f - u), c.WithAlpha(0.95f * fade), h.WithAlpha(fade));
            KnCrackle(m.At, 30f * k * (0.5f + 0.5f * out_), fade, 4, seed, false, m.Gold);
        }

        /// A ring in the air, across any two ways.
        void KnRing(Vector3 at, Vector3 x, Vector3 y, float r, float w, Rgba c, Rgba h)
        {
            const int n = 36;
            Vector3 was = x;
            for (int i = 1; i <= n; i++)
            {
                float g = i * MathX.Tau / n;
                Vector3 now = x * Mathf.Cos(g) + y * Mathf.Sin(g);
                if ((at + was * r).z > 0.5f && (at + now * r).z > 0.5f)
                {
                    EfSliceAt(new V2(at.x + now.x * r, at.y + now.y * r));
                    KnRingBand(at, was, now, r, w * 1.1f, c);
                    KnRingBand(at, was, now, r, w * 0.38f, h);
                }
                was = now;
            }
        }

        void KnRingBand(Vector3 at, Vector3 a, Vector3 b, float r, float half, Rgba col)
        {
            Color k = EfInk(col);
            EfQuadCam(EfCam(at + a * (r - half)), EfCam(at + b * (r - half)), EfCam(at + b * (r + half)), EfCam(at + a * (r + half)), k, k, k, k);
        }

        /// The floor struck: a flash, a wave standing on it, a burn, slabs and grit thrown up, dust.
        void KnWave(KnMark m, float a, bool glow)
        {
            V2 at = new V2(m.At.x, m.At.y);
            float r = m.Size, u = Mathf.Clamp01(a / 0.34f), grow = KnUp(u), fade = 1f - u, cool = Mathf.Clamp01(1f - (a - 0.35f) / 0.9f);
            Rgba c = KnCol(m), h = KnCore(m);
            int seed = m.Seed;
            if (glow)
            {
                EfPuff(at, 6f, r * (0.35f + 0.4f * grow), c.WithAlpha(0.75f * fade * fade));
                EfWave(at, r * grow, 26f * fade + 4f, c.WithAlpha(0.5f * fade));
                return;
            }
            EfDown();
            Circle(at, r * 0.42f * KnUp(a / 0.08f), new Rgba(0.02f, 0.03f, 0.05f, 0.5f * cool), 28);
            EfUp();
            if (u < 1f)
            {
                EfWave(at, r * grow, 30f * fade + 5f, c.WithAlpha(0.9f * fade));
                EfWave(at, r * grow * 0.97f, 12f * fade + 3f, h.WithAlpha(fade));
                EfWave(at, r * KnUp((a - 0.05f) / 0.34f) * 0.7f, 16f * fade, c.WithAlpha(0.5f * fade));
            }
            for (int i = 0; i < 10; i++)  // dust rolling out
            {
                float g = i * MathX.Tau / 10f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / 0.75f);
                if (v < 1f)
                    EfPuff(at + V2.FromAngle(g) * (r * (0.35f + 0.6f * KnUp(v))), 5f + 13f * v, r * (0.13f + 0.13f * v), new Rgba(0.52f, 0.54f, 0.6f, 0.3f * (1f - v)));
            }
            for (int i = 0; i < 13; i++)  // stones
            {
                float g = i * MathX.Tau / 13f + 0.4f * EfNoise(seed + i * 7), sp = 0.75f + 0.35f * EfNoise(seed + i * 11), z = (150f * a - 330f * a * a) * (0.8f + 0.35f * EfNoise(seed + i * 17)) * Mathf.Min(1.4f, r / 85f);
                if (z < 0f || a > 0.7f)
                    continue;
                V2 q = at + V2.FromAngle(g) * (r * (0.2f + 1.3f * a) * sp);
                EfUp(z + 3f);
                EfRock(q, 3f + 2f * sp, seed + i, new Rgba(0.09f, 0.1f, 0.14f), new Rgba(0.27f, 0.3f, 0.37f), new Rgba(0.55f, 0.6f, 0.7f), c.WithAlpha(0.7f), 1f);
            }
            if (a < 0.25f)
                KnCrackle(new Vector3(at.X, at.Y, 8f), r * 0.75f, 1f - a / 0.25f, 7, seed, false, m.Gold);
        }

        /// Two gauntlets meeting: rings running ahead one inside the other, standing up.
        void KnClap(KnMark m, float a, bool glow)
        {
            const float life = 0.4f;
            if (a > life)
                return;
            float fade = 1f - a / life;
            Vector3 way = new Vector3(Mathf.Cos(m.Dir), Mathf.Sin(m.Dir), 0f), across = new Vector3(-way.y, way.x, 0f), up = Vector3.forward;
            Rgba c = KnCol(m), h = KnCore(m);
            V2 at = new V2(m.At.x, m.At.y);
            if (glow)
            {
                EfPuff(at, m.At.z, 50f * fade + 14f, c.WithAlpha(0.8f * fade * fade));
                return;
            }
            for (int k = 0; k < 4; k++)
            {
                float g = KnUp((a - 0.035f * k) / 0.3f);
                if (g > 0.01f)
                    KnRing(m.At + way * (m.Size * g), (across * 0.8f + way * 0.6f).normalized, up, 10f + m.Size * 0.36f * g, 5f * fade, c.WithAlpha(0.75f * fade), h.WithAlpha(0.95f * fade));
            }
            EfPuff(at, m.At.z, 22f * fade, h.WithAlpha(fade));
            KnCrackle(m.At, 44f, fade, 6, m.Seed, false, m.Gold);
        }

        /// Arcs left crawling over something hit, Size s long, `To.x` px round.
        void KnShock(KnMark m, float a, bool glow)
        {
            if (a < m.Size)
                KnCrackle(m.At, m.To.x, 0.9f * (1f - a / m.Size), 4, (int)(m.At.x * 3f + m.At.y), glow, m.Gold);
        }

        /// The jet of a leap: a scorch, a column of arcs up from where it left the floor.
        void KnLeap(KnMark m, float a, bool glow)
        {
            const float life = 0.4f;
            if (a > life)
                return;
            float fade = 1f - a / life;
            V2 at = new V2(m.At.x, m.At.y);
            int seed = m.Seed + KnTick(a, 24f) * 7;
            if (glow)
            {
                EfPillar(at, 44f * fade, m.Size, KnBlue.WithAlpha(0.6f * fade), 0f);
                return;
            }
            for (int i = 0; i < 3; i++)
                EfBolt(new Vector3(at.X, at.Y, 0f), new Vector3(at.X + 14f * EfNoise(seed + i), at.Y + 14f * EfNoise(seed + i * 3), m.Size * KnUp(a / 0.1f)), 2f * fade, 10f, KnBlue.WithAlpha(0.5f * fade), KnHot.WithAlpha(fade), seed + i * 5, 7);
            EfWave(at, 46f * KnUp(a / 0.3f), 14f * fade, KnBlue.WithAlpha(0.8f * fade));
            for (int i = 0; i < 7; i++)
                EfPuff(at + V2.FromAngle(i * MathX.Tau / 7f) * (12f + 34f * KnUp(a / life)), 5f + 14f * a, 9f + 12f * a, new Rgba(0.55f, 0.57f, 0.63f, 0.4f * fade));
        }

        /// Lightning from one body to the next.
        void KnLinkBolt(KnMark m, float a, bool glow)
        {
            const float life = 0.3f;
            if (a > life)
                return;
            float fade = 1f - a / life;
            int seed = m.Seed + (int)m.To.y + KnTick(a, 24f) * 7;
            if (glow)
            {
                EfBar(m.At, m.To, 20f, 20f, KnCol(m).WithAlpha(0.35f * fade), KnCol(m).WithAlpha(0.35f * fade));
                EfPuff(new V2(m.To.x, m.To.y), m.To.z, 26f, KnCol(m).WithAlpha(0.6f * fade));
                return;
            }
            EfBolt(m.At, m.To, 2.6f * fade + 0.3f, 9f, KnCol(m).WithAlpha(0.6f * fade), KnCore(m).WithAlpha(Mathf.Min(1f, fade * 1.6f)), seed, 8);
            KnCrackle(m.To, 24f, fade, 4, seed, false, m.Gold);
        }
    }
}
