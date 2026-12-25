using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Warden's moves, animated in Blender (Tools/Blender/warden_moves.py writes Resources/Models/WardenMoves.bytes; Docs/BlenderModels.md, "The
    /// Warden's moves"): 60 poses a second for each clip, and his coat at 30.
    public sealed class WardenClips
    {
        // Where each control's numbers are in a pose (moves_kit.py, CHANNELS): places and ways in the figure's frame
        public const int Hips = 0, Yaw = 3, Roll = 4, Lean = 5, Head = 6, R = 9, RRod = 12, RElbow = 15, L = 18, LRod = 21, LElbow = 24, FootR = 27, FootL = 32, Gun = 37, Aim = 40, GunUp = 43,
            Baton = 46, BatonWay = 49, Prop = 52, PropWay = 55, Pump = 58, Glow = 59, Walk = 60, Lift = 61;
        public const byte OpenR = 1, OpenL = 2, InHand = 28, Radio = 1 << 2, Cans = 2 << 2, Net = 3 << 2, Keys = 4 << 2;  // (a frame's bits: palms open, and what he holds)

        public sealed class Clip
        {
            public string Name;
            public float Len;
            public bool Loops;
            public int Frames, CoatFrames;
            public float[] V;     // Frames x Numbers
            public byte[] Bits;
            public float[] Coat;  // CoatFrames x rows x columns x 3: how far each spot of the coat is from where it hangs, on his hips
        }

        public readonly int Numbers, Columns, Rows;
        readonly Dictionary<string, Clip> clips = new Dictionary<string, Clip>();
        static WardenClips loaded;
        static bool looked;

        /// Null when the file isn't there (he's posed in code instead: BmWarden).
        public static WardenClips Get()
        {
            if (!looked)
            {
                looked = true;
                var file = Resources.Load<TextAsset>("Models/WardenMoves");
                loaded = file == null ? null : new WardenClips(file.bytes);
            }
            return loaded;
        }

        public Clip this[string name] => clips[name];

        WardenClips(byte[] file)
        {
            var r = new System.IO.BinaryReader(new System.IO.MemoryStream(file));
            r.ReadBytes(4);  // ("WMV1")
            Numbers = r.ReadByte(); Columns = r.ReadByte(); Rows = r.ReadByte();
            for (int n = r.ReadByte(); n > 0; n--)
            {
                var c = new Clip { Name = System.Text.Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte())), Len = r.ReadSingle(), Loops = r.ReadByte() != 0, Frames = r.ReadUInt16(), CoatFrames = r.ReadUInt16() };
                c.V = Read(r, c.Frames * Numbers);
                c.Bits = r.ReadBytes(c.Frames);
                c.Coat = Read(r, c.CoatFrames * Rows * Columns * 3);
                clips[c.Name] = c;
            }
        }

        static float[] Read(System.IO.BinaryReader r, int n)
        {
            var v = new float[n];
            for (int i = 0; i < n; i++)
                v[i] = r.ReadInt16() / 256f;
            return v;
        }

        /// The pose `at` seconds into a clip.
        public void Pose(Clip c, float at, float[] v, float[] coat, out byte bits)
        {
            Mix(c.V, c.Frames, Numbers, at * 60f, c.Loops, v);
            Mix(c.Coat, c.CoatFrames, Rows * Columns * 3, at * 30f, c.Loops, coat);
            bits = c.Bits[Mathf.Clamp((int)(at * 60f), 0, c.Frames - 1)];
        }

        static void Mix(float[] from, int frames, int n, float f, bool loops, float[] to)
        {
            f = Mathf.Clamp(f, 0f, loops ? frames - 0.001f : frames - 1f);
            int a = (int)f, b = a + 1 < frames ? a + 1 : loops ? 0 : a;
            float k = f - a;
            a *= n; b *= n;
            for (int i = 0; i < n; i++)
                to[i] = from[a + i] + (from[b + i] - from[a + i]) * k;
        }
    }

    public partial class ArenaApp
    {
        /// One Warden's motion: the clip he's in, the pose it gives, and the one it takes over from.
        sealed class WdMotion
        {
            public string Clip;
            public float At, Fade, FadeLen = 1f;
            public readonly float[] V, Coat, FromV, FromCoat;
            public byte Bits, FromBits;
            public float T = -1f, Face, Aim;     // (Aim: which way he was to face last frame)
            public int Frame = -1, Shots;        // (his volleys: every other ring is stamped out with the other foot)
            public float Shot = 99f, ShotIn;     // seconds since his last volley; to the next, last frame
            public float Skid = 99f, SpinFrom;   // seconds since the baton charge ended; which way he faced as the spiral's clip began
            public bool Arrived;                 // the cross: at its next plant before the dash is over
            public WardenTurn Turn;

            public WdMotion(WardenClips c)
            {
                V = new float[c.Numbers]; FromV = new float[c.Numbers];
                Coat = new float[c.Rows * c.Columns * 3]; FromCoat = new float[Coat.Length];
            }

            public Vector3 this[int i] => new Vector3(V[i], V[i + 1], V[i + 2]);
        }

        readonly Dictionary<int, WdMotion> wdMotions = new Dictionary<int, WdMotion>();
        const float WdChargeWind = 0.9f, WdChargeEnd = WdChargeWind + 620f / 700f;  // (Game.ChargeWarn, ChargeLength / ChargeSpeed)
        const float WdSkidTime = 0.8f, WdThrowAt = 0.45f, WdLeapAt = 0.66f;         // (warden_moves.py)

        /// Whether he plays Blender's moves, in the 3D view.
        static bool WdMoves => WardenBlender && WardenClips.Get() != null && BmModel.Get("Warden") != null;

        /// His motion this frame: worked out the first time it's asked for.
        WdMotion WdMotionOf(Enemy e, float t)
        {
            var c = WardenClips.Get();
            if (!wdMotions.TryGetValue(e.Id, out var s))
            {
                if (wdMotions.Count > 8)
                    wdMotions.Clear();
                wdMotions[e.Id] = s = new WdMotion(c);
            }
            if (s.Frame == Time.frameCount)
                return s;
            s.Frame = Time.frameCount;
            float dt = s.T < 0f ? 1f : Mathf.Max(0f, t - s.T);
            bool cut = dt > 0.4f;  // (first seen, or not for a while: straight into it)
            s.T = t;
            dt = Mathf.Min(dt, 0.4f);
            var w = e.Warden;
            if (w != null)
                WdShots(w, s, dt);
            string clip = WdClip(e, w, s, t, dt, out float at, out float face, out float quick, out bool along);
            if (cut)
                s.Face = face;
            else
            {
                if (along)  // (goes round with what he aims at)
                    s.Face += MathX.WrapPi(face - s.Aim);
                s.Face += MathX.WrapPi(face - s.Face) * (1f - Mathf.Exp(-quick * dt));
            }
            s.Aim = face;
            if (clip == "Spin")  // a step for as far as he has turned
                at = MathX.Fmod(s.Face - s.SpinFrom + MathX.Tau * 64f, MathX.Tau) / MathX.Tau * c[clip].Len;
            var to = c[clip];
            float jump = at - s.At;
            if (to.Loops)
                jump -= Mathf.Round(jump / to.Len) * to.Len;
            if (cut)
                s.Fade = s.FadeLen;
            else if (clip != s.Clip || Mathf.Abs(jump) > 0.12f + dt * 2f)
            {
                s.V.CopyTo(s.FromV, 0); s.Coat.CopyTo(s.FromCoat, 0); s.FromBits = s.Bits;
                s.Fade = 0f;
                s.FadeLen = clip == "ChargeRun" || clip == "Skid" ? 0.07f : clip == "Stand" ? 0.24f : 0.14f;
            }
            s.Clip = clip; s.At = at;
            c.Pose(to, at, s.V, s.Coat, out s.Bits);
            s.Fade += dt;
            if (s.Fade < s.FadeLen)
            {
                float k = Mathf.SmoothStep(0f, 1f, s.Fade / s.FadeLen);
                for (int i = 0; i < s.V.Length; i++)
                    s.V[i] = Mathf.Lerp(s.FromV[i], s.V[i], k);
                for (int i = 0; i < s.Coat.Length; i++)
                    s.Coat[i] = Mathf.Lerp(s.FromCoat[i], s.Coat[i], k);
                if (k < 0.5f)
                    s.Bits = s.FromBits;
            }
            return s;
        }

        /// Counts his volleys, from the fight's countdown to the next one starting again.
        static void WdShots(WardenState w, WdMotion s, float dt)
        {
            if (w.Turn != s.Turn)
            {
                if (w.Turn != WardenTurn.Rest)
                    s.Shot = 99f;
                s.Turn = w.Turn;
            }
            else if (w.ShotEvery > 0f && w.Turn != WardenTurn.Rest && w.ShotIn > s.ShotIn + w.ShotEvery * 0.3f && s.Shot > w.ShotEvery * 0.4f)
            {
                s.Shot = Mathf.Max(0f, w.ShotEvery - w.ShotIn);
                s.Shots++;
                s.ShotIn = w.ShotIn;
                return;
            }
            s.ShotIn = w.ShotIn;
            s.Shot += dt;
        }

        /// How far into a clip that goes round with his volleys he is, a volley at 0 and at its end: what follows a shot runs from the last one, what leads up
        /// to one ends on the next, quicker when they come faster than the clip; between the two he waits at `settled`.
        static float WdShotAt(WardenState w, WdMotion s, float len, float settled, out bool winding)
        {
            float quick = w.ShotEvery > 0f ? Mathf.Max(1f, len / w.ShotEvery) : 1f;
            bool more = w.ShotEvery > 0f && (w.Turn == WardenTurn.Rest || w.TurnT + w.ShotIn < w.TurnLen);  // (the turn may be over before the next)
            winding = more && w.ShotIn * quick <= len - settled;
            return winding ? len - w.ShotIn * quick - 0.0001f : Mathf.Min(settled, s.Shot * quick);
        }

        /// What he's doing, as a clip and how far into it; which way he faces, how quickly he turns there, and whether he goes along with it as it moves.
        string WdClip(Enemy e, WardenState w, WdMotion s, float t, float dt, out float at, out float face, out float quick, out bool along)
        {
            face = e.Facing; quick = 9f; along = false; at = t;
            if (w == null || game.IsSpawning(e))
                return WdLoop("Stand", ref at);
            float tt = w.TurnT, light = (w.LightDisp - e.Disp).Angle;
            s.Skid = Mathf.Min(99f, s.Skid + dt);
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
                return WdLoop("Dazed", ref at);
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
                    at = WdShotAt(w, s, 0.8f, 0.54f, out _);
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
                        if (w.NetId != 0 && game.Players.TryGetValue(w.NetId, out var caught))
                            face = (caught.Disp - e.Disp).Angle;
                        if (w.LightT < 0.9f)
                        {
                            at = w.LightT;
                            return "NetThrow";
                        }
                        return WdLoop("Stand", ref at);
                    }
                    if (w.LightT < 1.2f)
                    {
                        at = w.LightT;
                        return "Radio";
                    }
                    return WdLoop("Point", ref at);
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
                    at = WdShotAt(w, s, 0.8f, 0.54f, out _);
                    return "Fan";
                case WardenTurn.Rioters:
                    face = w.Aux; quick = 14f; along = true;
                    if (Game.WardenShieldCrack(w) >= 4)  // his shield's gone: from the shoulder
                    {
                        at = WdShotAt(w, s, 0.8f, 0.54f, out _);
                        return "Fan";
                    }
                    if (tt < 0.6f)
                    {
                        at = tt;
                        return "ShieldUp";
                    }
                    at = WdShotAt(w, s, 1.4f, 0.95f, out _);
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
            return WdLoop("Stand", ref at);
        }

        static string WdLoop(string clip, ref float at)
        {
            at = MathX.Fmod(at, WardenClips.Get()[clip].Len);
            return clip;
        }

        static float WdBump(float at, float from, float to) => Mathf.SmoothStep(0f, 1f, (at - from + 0.2f) / 0.2f) * (1f - Mathf.SmoothStep(0f, 1f, (at - to) / 0.2f));

        /// A ring's stamp, one foot then the other.
        static string WdRing(WardenState w, WdMotion s, out float at)
        {
            at = WdShotAt(w, s, 0.9f, 0.45f, out bool winding);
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
                case WardenTurn.Fan: case WardenTurn.Gas: case WardenTurn.Rioters:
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
            return WdLoop("Stand", ref at);
        }
    }
}
