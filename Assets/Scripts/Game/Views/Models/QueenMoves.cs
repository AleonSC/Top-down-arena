using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Where each number of the Hive Queen's poses is (Tools/Blender/queen_moves.py, CHANNELS; BossMoves.cs plays them). What's loose is her egg sac:
    /// rings round it from her waist to its tip, the first of each on top, then round by her left.
    static class QueenClips
    {
        public const int At = 0, Turn = 3, Up = 6, Head = 7, Jaw = 10, FeelerL = 12, FeelerR = 14, WingL = 16, HindL = 18, WingR = 20, HindR = 22, FootL = 24, FootR = 33, Buzz = 42, Span = 43, Walk = 44, Glow = 45;

        /// Null when the file isn't there (she's posed in code instead: BmQueen).
        public static BossClips Get() => BossClips.Get("QueenMoves");
    }

    /// Which of the Hive Queen's moves she is in and how far, from her fight's own clocks (Queen.cs): each one's shots, bombers, eggs or landing fall on the
    /// frame its clip has them on. In the 3D view.
    public partial class ArenaApp
    {
        sealed class QnMotion : BossMotion
        {
            public int Side = 1, NextSide = 1;  // which side her last bombers went out on, and the next ones will
        }

        // When each clip has what it's about (queen_moves.py)
        const float QnCallAt = 0.6f, QnCloudAt = 0.6f, QnLayAt = 0.9f, QnDiveAt = 0.35f, QnBreak = 1f, QnFace = MathX.Tau / 3f;

        /// Whether she plays Blender's moves, in the 3D view.
        static bool QnMoves => BossBlender && QueenClips.Get() != null && BmModel.Get("HiveQueen") != null;

        float MsQueenFacing(Enemy e, float t) => QnMoves ? QnMotionOf(e, t).Face : QueenFacing(e, e.Disp);

        /// Her motion this frame: worked out the first time it's asked for.
        QnMotion QnMotionOf(Enemy e, float t)
        {
            var s = BossMotionOf<QnMotion>(e, QueenClips.Get());
            if (!s.Tick(t))
                return s;
            var q = e.Queen;
            if (q != null)
            {
                if (s.Count(q, (int)q.Turn, q.Turn == QueenTurn.Rest))
                    s.Side = s.NextSide;
                s.NextSide = q.FlingSide < 0 ? -1 : 1;
            }
            string was = s.Clip, clip = QnClip(e, q, s, t, out float at, out float face, out float quick, out bool along);
            s.Look(face, quick, along);
            s.Play(clip, at, clip == "Break" ? 0.07f : clip == "Stand" ? 0.3f : clip == "Hide" || clip == "Herd" || clip == "Home" || was == "Stand" || was == "Break" ? 0.22f : 0.14f);
            return s;
        }

        /// What she's doing, as a clip and how far into it; which way she faces, how quickly she turns there, and whether she goes along with it as it moves.
        string QnClip(Enemy e, QueenState q, QnMotion s, float t, out float at, out float face, out float quick, out bool along)
        {
            face = QueenFacing(e, e.Disp); quick = 7f; along = false; at = t;
            string show = BossShowClip(e, ref at, ref face);  // (coming in, or falling: BossShow.cs)
            if (show != null)
                return show;
            if (q == null || game.IsSpawning(e))
                return s.Round("Stand", ref at);
            float tt = q.TurnT;
            if (q.TransT > 0f)
            {
                at = Game.QueenTransTime - q.TransT; quick = 3f;
                return q.TransTo == QueenStage.Honeycomb ? "ToHoneycomb" : "ToFrenzy";
            }
            switch (q.Turn)
            {
                case QueenTurn.Rest:
                    return QnBreather(q, s, ref at, ref quick);
                case QueenTurn.Drones:
                    if (tt + QnCallAt < s.Clips["Call"].Len)
                    {
                        at = tt + QnCallAt; quick = 4f;
                        return "Call";
                    }
                    return s.Round("Hide", ref at);
                case QueenTurn.Bombers:
                    return QnFling(q, s, out at, out _);
                case QueenTurn.Fan:
                    quick = 12f;
                    at = s.ShotAt(q, false, 0.46f, "Spit", out _);
                    return "Spit";
                case QueenTurn.Rings:
                    quick = 4f;
                    at = s.ShotAt(q, false, 0.70f, "Slam", out _);
                    return "Slam";
                case QueenTurn.Barrage:
                    at = s.ShotAt(q, false, 0.45f, "Mortar", out _);
                    return "Mortar";
                case QueenTurn.Eggs:
                    if (tt + QnLayAt < s.Clips["Lay"].Len)
                    {
                        at = tt + QnLayAt; quick = 2f;
                        return "Lay";
                    }
                    return s.Round("Stand", ref at);
                case QueenTurn.Cells:
                    quick = 3f;
                    at = MathX.Fmod(tt, Game.CellEvery);
                    return "Drum";
                case QueenTurn.Spray:
                    quick = 14f; along = s.Clip == "Spray";
                    if (tt < s.Clips["SprayUp"].Len)
                    {
                        at = tt;
                        return "SprayUp";
                    }
                    return s.Round("Spray", ref at);
                case QueenTurn.Cloud:
                {
                    V2 to = q.CloudDisp - e.Disp;
                    if (to.Length > 60f)
                        face = to.Angle;  // she watches it go
                    quick = 4f;
                    if (tt + QnCloudAt < s.Clips["Cloud"].Len)
                    {
                        at = tt + QnCloudAt;
                        return "Cloud";
                    }
                    return s.Round(q.CloudHome ? "Home" : "Herd", ref at);
                }
                case QueenTurn.Dive:
                    if (q.DiveT > Game.DiveTime - QnDiveAt && q.Dives < Game.Dives - 1)  // (down on her haunches for the next one)
                    {
                        at = q.DiveT - (Game.DiveTime - QnDiveAt);
                        return "Dive";
                    }
                    if (q.DiveT > Game.DiveLand - 0.25f)
                        quick = 0f;
                    at = Mathf.Min(q.DiveT + QnDiveAt, s.Clips["Dive"].Len);
                    return "Dive";
                case QueenTurn.LastStand:
                {
                    if (tt < QnBreak)
                    {
                        at = tt; quick = 2f;
                        return "Break";
                    }
                    if (msSteps.TryGetValue(e.Id, out var go) && go.Speed > 120f)  // still on her way to the middle
                        face = go.Dir.Angle;
                    else
                    {
                        // round with the spiral, along whichever of its three arms is nearest
                        face = q.Aux + Mathf.Round(MathX.WrapPi(s.Face - q.Aux) / QnFace) * QnFace;
                        quick = 8f;
                        along = s.Clip == "Reel" && Mathf.Abs(MathX.WrapPi(face - s.Aim)) < 0.7f;
                    }
                    at = s.ShotAt(q, false, 1f, "Reel", out _);
                    return "Reel";
                }
            }
            return s.Round("Stand", ref at);
        }

        /// Her bombers, flung to one side or the other.
        static string QnFling(QueenState q, QnMotion s, out float at, out bool winding)
        {
            at = s.ShotAt(q, q.Turn == QueenTurn.Rest, 0.45f, "FlingR", out winding);
            return (winding ? s.NextSide : s.Side) > 0 ? "FlingR" : "FlingL";
        }

        /// The breather between two turns: the last one's follow-through, then the next one's wind-up, just in time.
        static string QnBreather(QueenState q, QnMotion s, ref float at, ref float quick)
        {
            var was = Game.QueenTurnBeside(q, -1); var next = Game.QueenTurnBeside(q, 1);
            float left = Mathf.Max(0f, q.TurnLen - q.TurnT), a;
            switch (next)
            {
                case QueenTurn.Drones: if (left < QnCallAt) { at = QnCallAt - left; return "Call"; } break;
                case QueenTurn.Eggs: if (left < QnLayAt) { at = QnLayAt - left; return "Lay"; } break;
                case QueenTurn.Cloud: if (left < QnCloudAt) { at = QnCloudAt - left; return "Cloud"; } break;
                case QueenTurn.Dive: if (left < QnDiveAt) { at = QnDiveAt - left; return "Dive"; } break;
                case QueenTurn.Cells: if (left < 0.25f) { at = Game.CellEvery - left; return "Drum"; } break;
                case QueenTurn.Bombers: { string fling = QnFling(q, s, out a, out bool winding); if (winding) { at = a; return fling; } break; }
                case QueenTurn.Fan: { a = s.ShotAt(q, true, 0.46f, "Spit", out bool winding); if (winding) { at = a; return "Spit"; } break; }
                case QueenTurn.Rings: { a = s.ShotAt(q, true, 0.70f, "Slam", out bool winding); if (winding) { at = a; return "Slam"; } break; }
                case QueenTurn.Barrage: { a = s.ShotAt(q, true, 0.45f, "Mortar", out bool winding); if (winding) { at = a; return "Mortar"; } break; }
            }
            switch (was)
            {
                case QueenTurn.Spray:
                    if (q.TurnT < s.Clips["SprayOff"].Len) { at = q.TurnT; quick = 3f; return "SprayOff"; }
                    break;
                case QueenTurn.Bombers: if (s.Shot < 0.45f) { at = s.Shot; return s.Side > 0 ? "FlingR" : "FlingL"; } break;
                case QueenTurn.Fan: if (s.Shot < 0.46f) { at = s.Shot; return "Spit"; } break;
                case QueenTurn.Rings: if (s.Shot < 0.70f) { at = s.Shot; return "Slam"; } break;
                case QueenTurn.Barrage: if (s.Shot < 0.45f) { at = s.Shot; return "Mortar"; } break;
            }
            return s.Round("Stand", ref at);
        }

        // --- What she throws, on its way out of her -----------------------------------------------------------------------------

        // Her bombers just flung: when, and from where (on the floor, and how high)
        struct QnThrown
        {
            public float T, High;
            public V2 From;
        }

        readonly Dictionary<int, QnThrown> qnThrown = new Dictionary<int, QnThrown>();
        const float QnThrow = 0.32f;
        float queenTipHigh;  // how high the tip of her sac is this frame, in the arena's units (0: as it was modelled)

        /// A bomber she has just flung, from the tip of her sac out to where it flies: how far off its place it still is, in its figure's frame. False: it's
        /// on its way.
        bool QnSlung(Enemy e, float t, out Vector3 off, out float size)
        {
            off = Vector3.zero; size = 1f;
            if (!qnThrown.TryGetValue(e.Id, out var k))
            {
                var queen = QnMoves && game.IsSpawning(e) ? game.TheQueen() : null;
                if (queen == null || queen.Disp.FartherThan(e.Disp, 130f))
                    return false;
                if (qnThrown.Count > 64)
                    qnThrown.Clear();
                qnThrown[e.Id] = k = new QnThrown { T = t, High = queenTipHigh, From = queenTip };
            }
            float u = (t - k.T) / QnThrow;
            if (u < 0f || u >= 1f)
                return false;
            V2 back = (k.From - e.Disp) * ((1f - u) * (1f - u));
            size = 0.45f + 0.55f * Mathf.Sqrt(u);
            off = V3(back.X * mDir.X + back.Y * mDir.Y, back.X * mSide.X + back.Y * mSide.Y, k.High * (1f - u * u)) * (1f / (mU * size));
            return true;
        }
    }
}
