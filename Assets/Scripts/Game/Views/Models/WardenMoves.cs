using UnityEngine;

namespace Arena
{
    /// Where each number of the Warden's poses is (Tools/Blender/warden_moves.py, CHANNELS; BossMoves.cs plays them): places and ways in the figure's
    /// frame. What's loose is his coat, on his hips.
    static class WardenClips
    {
        public const int Hips = 0, Yaw = 3, Roll = 4, Lean = 5, Head = 6, R = 9, RRod = 12, RElbow = 15, L = 18, LRod = 21, LElbow = 24, FootR = 27, FootL = 32, Gun = 37, Aim = 40, GunUp = 43,
            Baton = 46, BatonWay = 49, Prop = 52, PropWay = 55, Pump = 58, Glow = 59, Walk = 60, Lift = 61;
        public const byte OpenR = 1, OpenL = 2, InHand = 28, Radio = 1 << 2, Cans = 2 << 2, Net = 3 << 2, Keys = 4 << 2;  // (a frame's bits: palms open, and what he holds)

        /// Null when the file isn't there (he's posed in code instead: BmWarden).
        public static BossClips Get() => BossClips.Get("WardenMoves");
    }

    public partial class ArenaApp
    {
        /// The Warden's motion (his volleys: every other ring is stamped out with the other foot).
        sealed class WdMotion : BossMotion
        {
            public float Skid = 99f, SpinFrom;   // seconds since the baton charge ended; which way he faced as the spiral's clip began
            public bool Arrived;                 // the cross: at its next plant before the dash is over
        }

        const float WdChargeWind = 0.9f, WdChargeEnd = WdChargeWind + 620f / 700f;  // (Game.ChargeWarn, ChargeLength / ChargeSpeed)
        const float WdSkidTime = 0.8f, WdThrowAt = 0.45f, WdLeapAt = 0.66f, WdHaulAt = 0.44f;         // (warden_moves.py)

        /// Whether he plays Blender's moves, in the 3D view.
        static bool WdMoves => WardenBlender && WardenClips.Get() != null && BmModel.Get("Warden") != null;

        /// His motion this frame: worked out the first time it's asked for.
        WdMotion WdMotionOf(Enemy e, float t)
        {
            var s = BossMotionOf<WdMotion>(e, WardenClips.Get());
            if (!s.Tick(t))
                return s;
            var w = e.Warden;
            if (w != null)
                s.Count(w, (int)w.Turn, w.Turn == WardenTurn.Rest);
            string clip = WdClip(e, w, s, t, out float at, out float face, out float quick, out bool along);
            s.Look(face, quick, along);
            if (clip == "Spin")  // a step for as far as he has turned
                at = MathX.Fmod(s.Face - s.SpinFrom + MathX.Tau * 64f, MathX.Tau) / MathX.Tau * s.Clips[clip].Len;
            s.Play(clip, at, clip == "ChargeRun" || clip == "Skid" ? 0.07f : clip == "Stand" ? 0.24f : 0.14f);
            return s;
        }

        /// What he's doing, as a clip and how far into it; which way he faces, how quickly he turns there, and whether he goes along with it as it moves.
        string WdClip(Enemy e, WardenState w, WdMotion s, float t, out float at, out float face, out float quick, out bool along)
        {
            face = e.Facing; quick = 9f; along = false; at = t;
            string show = BossShowClip(e, ref at, ref face);  // (coming in, or falling: BossShow.cs)
            if (show != null)
                return show;
            if (w == null || game.IsSpawning(e))
                return s.Round("Stand", ref at);
            float tt = w.TurnT, light = (w.LightDisp - e.Disp).Angle;
            s.Skid = Mathf.Min(99f, s.Skid + s.Dt);
            if (w.TransT > 0f)
            {
                at = Game.WardenTransTime - w.TransT;
                if (w.TransTo == WardenStage.Riot)  // the baton round the cell doors: left, ahead, right
                    face += -1.4f * WdBump(at, 1.95f, 2.3f) + 1.4f * WdBump(at, 2.75f, 3.2f);
                return w.TransTo == WardenStage.Lockdown ? "ToLockdown" : w.TransTo == WardenStage.Riot ? "ToRiot" : "ToLastStand";
            }
            if (w.StunT > 0f)
            {
                quick = 0f;
                return s.Round("Dazed", ref at);
            }
            if (w.CallT > 0f)  // the baton slam of a cross's plant: the iron balls come down (WardenBall.cs)
            {
                at = WdLeapAt + Game.IronCall - w.CallT;
                return "Cross";
            }
            if (w.ExposedT > 0f)
            {
                at = Game.ExposeTime - w.ExposedT;
                face = light;
                return "Blind";
            }
            switch (w.Turn)
            {
                case WardenTurn.Rest:
                    return WdBreather(w, s, ref at, ref quick);
                case WardenTurn.Rings:
                    return WdRing(w, s, out at);
                case WardenTurn.Fan:
                    face = w.FanAim; quick = 14f;
                    if (s.Shots == 0 && w.FanWarn <= 0f && s.Shot > 9f)
                        face = e.Facing;
                    at = s.ShotAt(w, false, 0.54f, "Fan", out _);
                    return "Fan";
                case WardenTurn.Spiral:
                {
                    // his shotgun along one arm of the spiral, the baton along the one across from it: whichever of the four is nearest
                    face = w.Aux - MathX.Pi / 2f;
                    if (s.Clip != "Spin")
                        s.SpinFrom = s.Face;
                    face += Mathf.Round(MathX.WrapPi(s.Face - face) / (MathX.Pi / 2f)) * (MathX.Pi / 2f);
                    quick = 10f;
                    along = s.Clip == "Spin" && Mathf.Abs(MathX.WrapPi(face - s.Aim)) < 0.7f;
                    return "Spin";
                }
                case WardenTurn.Light:
                    face = light;
                    if (w.LightMode == WardenLight.Lock)
                    {
                        at = Mathf.Min(0.599f, w.LightT);
                        return "NetWind";
                    }
                    if (w.LightMode == WardenLight.Net)
                    {
                        if (w.Net != null)
                            face = (w.Net.At - e.Disp).Angle;
                        // (the clip's haul starts WdHaulAt in: he holds the throw's end until the net is down)
                        float held = w.LightT - Mathf.Max(0f, Game.NetFlight - WdHaulAt);
                        at = Mathf.Max(held, Mathf.Min(w.LightT, WdHaulAt));
                        if (at < 0.9f)
                            return "NetThrow";
                        return s.Round("Stand", ref at);
                    }
                    if (w.LightT < 1.2f)
                    {
                        at = w.LightT;
                        return "Radio";
                    }
                    return s.Round("Point", ref at);
                case WardenTurn.Cross:
                {
                    at = MathX.Fmod(tt, 3f);
                    bool step = msSteps.TryGetValue(e.Id, out var go);
                    if (at < 0.15f)
                        s.Arrived = false;
                    else if (w.Dashing && step && go.Speed < 70f)
                        s.Arrived = true;  // (a short dash: he gathers himself until it's time to leap)
                    if (at < WdLeapAt && s.Arrived)
                        at = WdLeapAt;
                    else if (at < WdLeapAt && step && go.Speed > 70f)
                    {
                        face = go.Dir.Angle; quick = 16f;
                    }
                    if (at >= WdLeapAt && at < 2.6f)
                        quick = 0f;
                    return "Cross";
                }
                case WardenTurn.Gas:
                    at = tt - (tt < 2f ? Game.GasVolley1 : Game.GasVolley2) + WdThrowAt;
                    if (at >= 0f && at < 0.99f)
                        return "GasThrow";
                    at = s.ShotAt(w, false, 0.54f, "Fan", out _);
                    return "Fan";
                case WardenTurn.Cage:  // radios the cages down, then the shotgun
                    if (tt < 1.95f)
                    {
                        at = tt < 1.2f ? tt : tt - 1.2f;
                        return tt < 1.2f ? "Radio" : "GunOut";
                    }
                    at = s.ShotAt(w, false, 0.54f, "Fan", out _);
                    return "Fan";
                case WardenTurn.Rioters:
                    face = w.Aux; quick = 14f; along = true;
                    if (Game.WardenShieldCrack(w) >= 4)  // his shield's gone: from the shoulder
                    {
                        at = s.ShotAt(w, false, 0.54f, "Fan", out _);
                        return "Fan";
                    }
                    if (tt < 0.6f)
                    {
                        at = tt;
                        return "ShieldUp";
                    }
                    at = s.ShotAt(w, false, 0.95f, "Guard", out _);
                    return "Guard";
                case WardenTurn.Charge:
                    face = w.Aux; quick = 12f;
                    if (tt < WdChargeWind)
                    {
                        s.Skid = 99f;
                        at = tt;
                        return "ChargeUp";
                    }
                    if (s.Skid > 9f && tt < WdChargeEnd && !(tt > WdChargeWind + 0.2f && msSteps.TryGetValue(e.Id, out var run) && run.Speed < 150f))
                    {
                        at = MathX.Fmod(tt - WdChargeWind, 0.44f);
                        return "ChargeRun";
                    }
                    if (s.Skid > 9f)
                        s.Skid = 0f;  // (its end, or a wall)
                    at = Mathf.Min(s.Skid, WdSkidTime);
                    return "Skid";
                case WardenTurn.LastStand:
                {
                    at = MathX.Fmod(tt, Game.LastStandCycle);
                    face = ((int)(tt / Game.LastStandCycle) + 1) * MathX.Pi / 4f;  // between two of the streams, each burst an eighth of a turn on (Game.LastStandFacing)
                    quick = at < 0.36f && tt > 1f ? 0f : 9f;
                    return "LastStand";
                }
            }
            return s.Round("Stand", ref at);
        }

        static float WdBump(float at, float from, float to) => Mathf.SmoothStep(0f, 1f, (at - from + 0.2f) / 0.2f) * (1f - Mathf.SmoothStep(0f, 1f, (at - to) / 0.2f));

        /// A ring's stamp, one foot then the other.
        static string WdRing(WardenState w, WdMotion s, out float at)
        {
            at = s.ShotAt(w, w.Turn == WardenTurn.Rest, 0.45f, "RingR", out bool winding);
            return (s.Shots + (winding ? 1 : 0)) % 2 == 0 ? "RingR" : "RingL";
        }

        /// The breather between two turns: the last one's weapons away, a stroll, the next one's out just in time.
        static string WdBreather(WardenState w, WdMotion s, ref float at, ref float quick)
        {
            var was = Game.WardenTurnBeside(w, -1); var next = Game.WardenTurnBeside(w, 1);
            float left = Mathf.Max(0f, w.TurnLen - w.TurnT), tt = w.TurnT;
            if (was == WardenTurn.Charge && s.Skid < WdSkidTime)
            {
                at = s.Skid;
                return "Skid";
            }
            switch (next)
            {
                case WardenTurn.Rings:
                {
                    string ring = WdRing(w, s, out float r);
                    if (r > 0.45f)
                    {
                        at = r;
                        return ring;
                    }
                    break;
                }
                case WardenTurn.Fan: case WardenTurn.Gas: case WardenTurn.Rioters:
                {
                    const float draw = 0.75f;
                    float early = next == WardenTurn.Gas ? WdThrowAt - Game.GasVolley1 : 0f, time = was == WardenTurn.Charge ? Mathf.Min(draw, w.TurnLen - 0.5f) : draw;
                    if (left < early)  // (a hand already going for the gas)
                    {
                        at = early - left;
                        return "GasThrow";
                    }
                    if (left - early < time)
                    {
                        at = draw * (1f - (left - early) / Mathf.Max(0.1f, time));
                        return "GunOut";
                    }
                    break;
                }
                case WardenTurn.Spiral:
                    if (left < 0.7f)
                    {
                        at = 0.7f - left;
                        return "BothOut";
                    }
                    break;
            }
            switch (was)
            {
                case WardenTurn.Fan: case WardenTurn.Gas: case WardenTurn.Cage: case WardenTurn.Rioters:
                    if (tt < 0.75f)
                    {
                        at = tt;
                        return "GunAway";
                    }
                    break;
                case WardenTurn.Spiral:
                    if (tt < 0.7f)
                    {
                        at = tt;
                        return "BothAway";
                    }
                    break;
                case WardenTurn.Rings:
                    if (s.Shot < 0.45f)
                        return WdRing(w, s, out at);
                    break;
            }
            return s.Round("Stand", ref at);
        }
    }
}
