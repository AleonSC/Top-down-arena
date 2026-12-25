using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Where each number of the Colossus's poses is (Tools/Blender/colossus_moves.py, CHANNELS; BossMoves.cs plays them), in the figure's own frame. What's
    /// loose is the floor it breaks: clips of nothing but rubble ("bSlam", ...), where each piece is and two of its axes, and how big each is.
    static class ColClips
    {
        public const int Hips = 0, Hip = 3, Chest = 6, Head = 9, Jaw = 12, R = 13, ElbowR = 16, WristR = 19, L = 20, ElbowL = 23, WristL = 26, FootR = 27, FootL = 32, Rock = 37, Big = 40, HotR = 41, HotL = 42,
            Heart = 43, Heat = 44, Walk = 45, Slab = 46;  // (four slabs: how far each is off its bed, how far it's tipped)
        public const byte OpenR = 1, OpenL = 2;  // (a frame's bits: its hands open)

        /// Null when the file isn't there (it's posed in code instead: BmColossus).
        public static BossClips Get() => BossClips.Get("ColossusMoves");
    }

    public partial class ArenaApp
    {
        /// The Colossus's motion, its feet on the floor, and the floor it broke.
        sealed class CoMotion : BossMotion
        {
            public ColTurn Turn;
            public float Down = 99f, Crash = 99f, Flick = 99f, Spit = 99f, Ran;  // seconds since it was staggered; since a charge ended; into a backhand; since rocks left it otherwise; how far it has run
            public int Flicks;
            public bool Running, Warned;
            public V2 Last;
            public readonly Foot[] Feet = { new Foot(), new Foot() };  // (right, left)
            public float Tread, Sway;             // its own steps: how much it walks, and which foot is ahead (-1 to 1)
            public readonly List<CoBurst> Bursts = new List<CoBurst>();
        }

        /// A foot: it stays where it stands on the floor, and takes a step once the body has left it behind.
        sealed class Foot
        {
            public V2 At, From;      // on the floor
            public float Face, FromFace, Step = 1f, Up;
        }

        /// The floor broken by a blow: which clip of rubble, where, how big it was then.
        struct CoBurst
        {
            public string Clip;
            public V2 At;
            public float Face, Unit, T;
            public int Side;
            public bool Hot;
        }

        /// The blows of each clip: when, what they throw up, and on which side (-1: the clip's rubble the other way round).
        struct CoBlow
        {
            public string Clip, Burst;
            public float At;
            public int Side;
            public CoBlow(string clip, float at, string burst, int side = 1) { Clip = clip; At = at; Burst = burst; Side = side; }
        }

        static readonly CoBlow[] CoBlows =
        {
            new CoBlow("FootR", 0f, "bFoot"), new CoBlow("FootL", 0f, "bFoot", -1), new CoBlow("Slam", 0f, "bSlam"), new CoBlow("Leap", 0f, "bLeap"),
            new CoBlow("HeaveR", 0.35f, "bTear"), new CoBlow("HeaveL", 0.35f, "bTear", -1), new CoBlow("RipR", 0.55f, "bPunch"), new CoBlow("RipL", 0.55f, "bPunch", -1),
            new CoBlow("Wake", 0f, "bPound"), new CoBlow("Wake", 0.45f, "bPound", -1), new CoBlow("Pound", 0f, "bPound"), new CoBlow("Pound", 0.7f, "bPound", -1),
            new CoBlow("Crash", 0.45f, "bSlam"), new CoBlow("Daze", 0.45f, "bFall"), new CoBlow("Cave", 1.85f, "bSlam"), new CoBlow("LastSlam", 0f, "bSlam"), new CoBlow("LastSlam", 1.6f, "bPunch"),
            new CoBlow("Buckle", 0.42f, "bFall"), new CoBlow("ToLastStand", 1.18f, "bFall"), new CoBlow("ToLastStand", 1.64f, "bSlam"),
        };

        const float CoLetGo = 1.55f, CoTorn = 0.35f, CoRip = 0.55f, CoCrash = 0.45f, CoCave = 0.65f, CoClap = 0.50f, CoFlick = 0.38f;  // (colossus_moves.py: the boulder leaves, is torn out; the fissure opens; ...)
        const float CoStride = 67f;    // ground covered in a turn of its gallop, in its units
        const float CoStray = 5.5f;    // how far a foot is left behind before it steps
        const float CoStepTime = 0.34f, CoBurstTime = 1.9f;

        /// Whether it plays Blender's moves, in the 3D view.
        static bool CoMoves => BossBlender && ColClips.Get() != null;

        /// Whether it has just been drawn so: the rubble, and what it throws leaving its hands, are only for that figure, not the top-down look.
        bool CoDrawn => Mathf.Abs(Time.time - coDrawn) < 0.1f;
        float coDrawn = -9f;

        /// Its motion this frame: worked out the first time it's asked for.
        CoMotion CoMotionOf(Enemy e, float t)
        {
            var s = BossMotionOf<CoMotion>(e, ColClips.Get());
            if (!s.Tick(t))
                return s;
            string was = s.Clip;
            float wasAt = s.At, at = t, face = e.Facing, quick = 5f;
            string clip = BossShowClip(e, ref at, ref face) ?? (e.Colossus == null || game.IsSpawning(e) ? s.Round("Stand", ref at) : CoClip(e, e.Colossus, s, ref at, ref face, ref quick));
            s.Look(face, quick, false);
            s.Play(clip, at, clip == "Stand" ? 0.30f : clip == "Gallop" || clip == "Crash" || clip == "Daze" ? 0.07f : clip.StartsWith("To") || clip == "Buckle" ? 0.05f : 0.16f);
            CoFeet(e, s);
            CoStrike(e, s, was, wasAt);
            return s;
        }

        static string CoStand(CoMotion s, ref float at)
        {
            at = Time.time;
            return s.Round("Stand", ref at);
        }

        /// What it's doing, as a clip and how far into it; which way it faces, and how quickly it turns there.
        string CoClip(Enemy e, ColossusState c, CoMotion s, ref float at, ref float face, ref float quick)
        {
            bool rest = c.Turn == ColTurn.Rest;
            if (c.Turn != s.Turn)
            {
                s.Turn = c.Turn;
                if (!rest)
                    s.Shots = 0;
            }
            s.Count(c, (int)c.Turn, rest);
            float moved = (e.Disp - s.Last).Length;
            s.Ran += moved / Mathf.Max(0.1f, e.Radius / MsUnits);
            s.Last = e.Disp;
            s.Down += s.Dt; s.Crash += s.Dt;
            CoVolley(e, s);
            if (c.Stagger)
            {
                if (s.Clip != "Buckle" && s.Clip != "Reel")
                    s.Down = 0f;
                s.Crash = 99f; quick = 0f; at = s.Down;
                if (at < s.Clips["Buckle"].Len)
                    return "Buckle";
                at -= s.Clips["Buckle"].Len;
                return s.Round("Reel", ref at);
            }
            if (c.TransT > 0f)
            {
                at = Mathf.Clamp(Game.ColTransTime - c.TransT, 0f, Game.ColTransTime); quick = 2f;
                return c.TransTo == ColStage.Crumbling ? "ToCrumbling" : c.TransTo == ColStage.MoltenCore ? "ToMoltenCore" : "ToLastStand";
            }
            if (c.DazeT > 0f)
            {
                s.Running = false;
                at = Game.ColDazeTime - c.DazeT; quick = 0f;
                return "Daze";
            }
            if (c.ChargeWarn > 0f)
            {
                at = Game.ColChargeWarn - c.ChargeWarn; face = c.ChargeDir; quick = 9f;
                s.Ran = 0f;
                return "Brace";
            }
            if (c.ChargeLeft > 0f)
            {
                s.Running = true;
                at = s.Ran / CoStride * s.Clips["Gallop"].Len; face = c.ChargeDir; quick = 14f;
                return s.Round("Gallop", ref at);
            }
            if (s.Running)
            {
                s.Running = false;
                s.Crash = 0f;
            }
            if (c.Turn == ColTurn.Charge)  // (the ring of its slam says when that lands)
                foreach (var r in c.Rings)
                    if (r.Warn > 0f && s.Crash < CoCrash + 0.1f)
                        s.Crash = CoCrash - r.Warn;
            if (s.Crash < s.Clips["Crash"].Len)
            {
                at = s.Crash; face = c.ChargeDir; quick = s.Crash < 0.8f ? 0f : 3f;
                return "Crash";
            }

            var turn = c.Turn;
            bool more = !rest && c.TurnT + c.ShotIn < c.TurnLen;  // (the turn may be over before the next)
            float left = c.ShotIn;
            if (rest)  // the breather: the rocks it sends at you, the last turn's follow-through, then the wind-up of the next one
            {
                if (s.Flick < CoFlick + 0.16f || s.Flick < s.Clips["FlickR"].Len && left > 0.9f)
                {
                    at = s.Flick; quick = 8f;
                    return s.Flicks % 2 == 0 ? "FlickR" : "FlickL";
                }
                var was = Game.ColTurnBeside(c, -1);
                if (s.Shot < 0.35f && c.TurnT < 0.35f && was != ColTurn.CaveIn && was != ColTurn.Charge)
                    turn = was;
                else
                {
                    turn = Game.ColTurnBeside(c, 1); more = true;
                    s.Shots = 0;
                }
            }
            bool winding;
            float into, half;
            switch (turn)
            {
                case ColTurn.Stomps:  // one foot, the other, then both fists
                {
                    at = s.ShotAt(c.ShotIn, c.ShotEvery, more, 1f, 2f, out winding);
                    int n = s.Shots + (winding ? 1 : 0);
                    if (n == 0)
                        return CoStand(s, ref at);
                    quick = at > 1.7f || at < 0.3f ? 0f : 4f;
                    return n % 3 == 1 ? "FootR" : n % 3 == 2 ? "FootL" : "Slam";
                }
                case ColTurn.LavaStomps:
                    at = s.ShotAt(c.ShotIn, c.ShotEvery, more, 0.8f, 1.5f, out winding);
                    quick = at > 1.25f || at < 0.3f ? 0f : 5f;
                    return s.Shots == 0 && !winding ? CoStand(s, ref at) : "Leap";
                case ColTurn.Boulders:
                {
                    int hand = c.HoldSide;
                    if (c.HoldT <= 0f)
                    {
                        if (more && left < Game.ColHoldTime + 0.3f)  // (a hand already going down for the next)
                            hand = -hand;
                        else if (s.Shots > 0 && s.Shot < s.Clips["HeaveR"].Len - CoLetGo)
                            left = -s.Shot;
                        else
                            return CoStand(s, ref at);
                    }
                    at = Mathf.Max(0f, CoLetGo - left); quick = left < 0.15f ? 0f : 7f;
                    return hand > 0 ? "HeaveR" : "HeaveL";
                }
                case ColTurn.Fissures:
                    if (c.Cycling || rest && c.Cracks.Count >= Game.ColMaxCracks)
                        return CoHands(c, s, "Wake", 0.45f, 0.2f, more, ref at, ref quick);
                    if (more && left < CoRip)
                    {
                        at = CoRip - left; quick = 14f;
                        return s.Shots % 2 == 0 ? "RipR" : "RipL";
                    }
                    at = CoRip + s.Shot; quick = s.Shot < 0.6f ? 0f : 4f;
                    if (s.Shots == 0 || at >= s.Clips["RipR"].Len)
                        return CoStand(s, ref at);
                    if (c.Cracks.Count > 0 && s.Shot < 0.6f)  // (along the crack it has opened)
                    {
                        face = c.Cracks[c.Cracks.Count - 1].Ang; quick = 20f;
                    }
                    return s.Shots % 2 == 1 ? "RipR" : "RipL";
                case ColTurn.Rockslide:  // it turns to the edge the rocks come from, and hauls it down
                {
                    at = s.ShotAt(c.ShotIn, c.ShotEvery, more, 0.55f, 1.4f, out winding);
                    if (s.Shots == 0 && !winding)
                        return CoStand(s, ref at);
                    int edge = rest && turn != Game.ColTurnBeside(c, -1) ? (c.SlideEdge + 1) % 2 : c.SlideEdge;
                    face = edge == 0 ? -MathX.Pi / 2f : MathX.Pi; quick = 7f;
                    return "Haul";
                }
                case ColTurn.Aftershocks:
                    return CoHands(c, s, "Pound", 0.7f, 0.3f, more, ref at, ref quick);
                case ColTurn.Meteors:  // (three, one hand after the other, then a while to go)
                    half = 0.5f;
                    winding = more && left < (s.Shots % 3 == 0 ? 0.40f : 0.62f);
                    into = winding ? -left : s.Shot;
                    if (!winding && (s.Shots == 0 || s.Shot > 0.32f))
                        return CoStand(s, ref at);
                    at = MathX.Fmod(into + half * ((s.Shots + (winding ? 0 : 1)) % 2) + 1f, 1f); quick = 6f;
                    return "Fling";
                case ColTurn.CaveIn:
                {
                    float tt = rest ? -(c.TurnLen - c.TurnT) : c.TurnT, fall = Game.ColFirstAct, burst = fall + 1.2f + Game.PillarLife;
                    at = tt - fall + CoCave;
                    if (at >= 0f && at < s.Clips["Cave"].Len)
                        return "Cave";
                    at = tt - burst + CoClap;
                    return at >= 0f && at < s.Clips["Shatter"].Len ? "Shatter" : CoStand(s, ref at);
                }
                case ColTurn.Last:
                    if (msSteps.TryGetValue(e.Id, out var go) && go.Speed > 120f && left > 0.4f)  // (on all fours to the middle)
                    {
                        at = s.Ran / CoStride * s.Clips["Gallop"].Len; face = go.Dir.Angle; quick = 14f;
                        return s.Round("Gallop", ref at);
                    }
                    CoHands(c, s, "LastSlam", 1.6f, 0.6f, true, ref at, ref quick);
                    if (at > 1.45f && at < 1.9f || at > 3.05f || at < 0.3f)
                        quick = 0f;
                    else
                        quick = 3f;
                    return "LastSlam";
            }
            return CoStand(s, ref at);
        }

        /// A clip that goes round with two blows, one hand's at its start and the other's halfway.
        static string CoHands(ColossusState c, CoMotion s, string clip, float half, float settled, bool more, ref float at, ref float quick)
        {
            at = s.ShotAt(c.ShotIn, c.ShotEvery, more, settled, half, out bool winding);
            if (s.Shots == 0 && !winding)
                return CoStand(s, ref at);
            at += half * ((s.Shots + 1) % 2);
            quick = 4f;
            return clip;
        }

        /// Its three rocks, seen coming by the red lanes they leave along (RedVolley.cs).
        void CoVolley(Enemy e, CoMotion s)
        {
            float age = -1f;
            foreach (var fx in game.Effects)
                if (fx.Kind == FxKind.RedWarn && (int)(fx.Radius + 0.5f) == e.Id && fx.T < Game.RedWarnTime)
                    age = Mathf.Max(age, fx.T);
            if (age >= 0f && !s.Warned)
                s.Flicks++;
            s.Warned = age >= 0f;
            s.Flick = age >= 0f ? CoFlick - Game.RedWarnTime + age : Mathf.Min(99f, s.Flick + s.Dt);
            s.Spit = age >= 0f ? age - Game.RedWarnTime : Mathf.Min(99f, s.Spit + s.Dt);
        }

        // --- Its feet -------------------------------------------------------------------------------------------------------------

        static Vector3 CoSole(int s) => new Vector3(0.8f, s * 11.2f, 1f);

        /// Each foot stays where it is on the floor while the body goes on over it, then steps to where the pose has it, a little ahead of the way it goes.
        void CoFeet(Enemy e, CoMotion s)
        {
            float unit = e.Radius / MsUnits;
            V2.Axes(s.Face, out V2 fx, out V2 fy);
            bool free = s.Clip == "Gallop" || s.Clip == "Brace" || s.Clip == "Daze" || s.Clip == "Reel" || s.Clip == "Buckle" || s.Clip == "LastSlam" || s.Clip.StartsWith("To");
            V2 go = msSteps.TryGetValue(e.Id, out var way) && way.Speed > 6f ? way.Dir * Mathf.Min(way.Speed, 90f) : V2.Zero;
            for (int i = 0; i < 2; i++)
            {
                var f = s.Feet[i];
                int side = i == 0 ? 1 : -1, n = i == 0 ? ColClips.FootR : ColClips.FootL;
                Vector3 sole = CoSole(side);
                float x = sole.x + s.V[n], y = sole.y + side * s.V[n + 1], turn = s.Face + side * s.V[n + 4];
                V2 want = e.Disp + (fx * x + fy * y) * unit;
                bool lifted = s.V[n + 2] > 0.6f;
                if (free || lifted || s.Dt > 0.35f || (f.At - want).Length > unit * 26f)  // (the clip has it)
                {
                    float k = free || s.Dt > 0.35f || (f.At - want).Length > unit * 26f ? 1f : 1f - Mathf.Exp(-14f * s.Dt);
                    f.At = V2.Lerp(f.At, want, k);
                    f.Face += MathX.WrapPi(turn - f.Face) * k;
                    f.Step = 1f; f.Up = 0f;
                    continue;
                }
                if (f.Step >= 1f)
                {
                    float off = (want - f.At).Length / unit, twist = Mathf.Abs(MathX.WrapPi(turn - f.Face));
                    if ((off > CoStray || twist > 0.42f) && s.Feet[1 - i].Step >= 1f && (off / CoStray + twist / 0.42f >= CoOff(s, 1 - i, e, fx, fy, unit) || s.Feet[1 - i].Step >= 1f && s.V[(i == 0 ? ColClips.FootL : ColClips.FootR) + 2] > 0.6f))
                    {
                        f.Step = 0f; f.From = f.At; f.FromFace = f.Face;
                    }
                }
                if (f.Step < 1f)
                {
                    f.Step = Mathf.Min(1f, f.Step + s.Dt / CoStepTime);
                    float k = Mathf.SmoothStep(0f, 1f, f.Step);
                    f.At = V2.Lerp(f.From, want + go * (CoStepTime * 0.9f), k);
                    f.Face = f.FromFace + MathX.WrapPi(turn - f.FromFace) * k;
                    f.Up = 5f * Mathf.Sin(Mathf.PI * Mathf.Pow(f.Step, 0.8f));
                    if (f.Step >= 1f)
                    {
                        f.Up = 0f;
                        s.Bursts.Add(new CoBurst { Clip = null, At = f.At, Face = s.Face, Unit = unit, Side = side });  // (a footfall: only its dust)
                    }
                }
            }
            float tread = s.Feet[0].Step < 1f || s.Feet[1].Step < 1f ? 1f : 0f;
            s.Tread += (tread - s.Tread) * (1f - Mathf.Exp(-6f * s.Dt));
            s.Sway += ((s.Feet[0].Step < 1f ? 1f : s.Feet[1].Step < 1f ? -1f : 0f) - s.Sway) * (1f - Mathf.Exp(-7f * s.Dt));
        }

        /// How badly foot `i` needs a step.
        static float CoOff(CoMotion s, int i, Enemy e, V2 fx, V2 fy, float unit)
        {
            int side = i == 0 ? 1 : -1, n = i == 0 ? ColClips.FootR : ColClips.FootL;
            Vector3 sole = CoSole(side);
            V2 want = e.Disp + (fx * (sole.x + s.V[n]) + fy * (sole.y + side * s.V[n + 1])) * unit;
            return (want - s.Feet[i].At).Length / unit / CoStray + Mathf.Abs(MathX.WrapPi(s.Face + side * s.V[n + 4] - s.Feet[i].Face)) / 0.42f;
        }

        // --- The floor it breaks --------------------------------------------------------------------------------------------------

        /// The blows this frame's motion went past, each throwing up its rubble where it struck.
        void CoStrike(Enemy e, CoMotion s, string was, float wasAt)
        {
            for (int i = s.Bursts.Count - 1; i >= 0; i--)
            {
                var b = s.Bursts[i];
                b.T += s.Dt;
                s.Bursts[i] = b;
                if (b.T > (b.Clip == null ? 0.7f : CoBurstTime))
                    s.Bursts.RemoveAt(i);
            }
            if (was != s.Clip)
                return;
            var clip = s.Clips[s.Clip];
            float by = clip.Loops ? MathX.Fmod(s.At - wasAt, clip.Len) : s.At - wasAt;
            if (by <= 0f || by > 0.3f)
                return;
            foreach (var q in CoBlows)
            {
                if (q.Clip != s.Clip)
                    continue;
                float past = clip.Loops ? MathX.Fmod(q.At - wasAt, clip.Len) : q.At - wasAt;
                if (past <= 0f || past > by)
                    continue;
                if (s.Bursts.Count > 12)
                    s.Bursts.RemoveAt(0);
                s.Bursts.Add(new CoBurst { Clip = q.Burst, At = e.Disp, Face = s.Face, Unit = e.Radius / MsUnits, Side = q.Side, T = by - past, Hot = e.Colossus != null && e.Colossus.Stage >= ColStage.MoltenCore });
            }
        }

        const int ColThings = 50000000;  // (its rubble's and its rocks', past the quarry's)
        static readonly string[] CoChunks = { "chunk0", "chunk1", "chunk2" };
        static readonly Dictionary<string, Vector3[]> CoSpots = new Dictionary<string, Vector3[]>  // (where each struck: colossus_moves.py, BURSTS; how far its cracks run)
        {
            { "bSlam", new[] { new Vector3(27f, 11f, 15f), new Vector3(27f, -11f, 15f) } }, { "bFoot", new[] { new Vector3(9f, 12.4f, 18f) } }, { "bPunch", new[] { new Vector3(30f, 3f, 14f) } },
            { "bLeap", new[] { new Vector3(25f, 13f, 15f), new Vector3(25f, -13f, 15f) } }, { "bPound", new[] { new Vector3(26f, 14f, 11f) } }, { "bTear", new[] { new Vector3(25f, 5f, 13f) } },
            { "bFall", new[] { new Vector3(3f, 12f, 10f), new Vector3(3f, -12f, 10f) } },
        };

        /// The rubble and the dust it has thrown up, each where that was. (In the air pass: over the floor, among everyone.)
        void CoRubble(Enemy e)
        {
            if (!CoDrawn || !bossMotions.TryGetValue(e.Id, out var had) || !(had is CoMotion s))
                return;
            if (coLoose == null)
            {
                coLoose = new float[s.Clips.Rows * s.Clips.Columns * 3]; coV = new float[s.Clips.Numbers];
            }
            for (int i = 0; i < s.Bursts.Count; i++)
            {
                var b = s.Bursts[i];
                if (!MsThingBegin(ColThings + i, b.At, b.Face, b.Unit, ColChip, 30f))
                    continue;
                if (BmBoss("Colossus") != null)
                {
                    if (b.Clip == null)
                        CoDust(V3(0f, 0f, 0f), 7f, b.T / 0.7f, 5, i, CoSand(b.Hot));
                    else
                        CoBroken(s, b, coLoose, coV);
                }
                MsThingEnd();
            }
        }

        float[] coLoose, coV;

        static float CoSink(CoBurst b) => Mathf.Clamp01((b.T - (CoBurstTime - 0.4f)) / 0.4f);

        /// The floor cracked where it struck, each crack in two crooked lengths (under everyone: DrawColossusFloor).
        void CoCracks(Enemy e)
        {
            if (!CoDrawn || !bossMotions.TryGetValue(e.Id, out var had) || !(had is CoMotion s))
                return;
            foreach (var b in s.Bursts)
            {
                if (b.Clip == null)
                    continue;
                float run = TEase(b.T / 0.12f), fade = 1f - CoSink(b), glow = b.Hot ? Mathf.Clamp01(1.3f - b.T) : 0f;
                V2.Axes(b.Face, out V2 fx, out V2 fy);
                foreach (var q in CoSpots[b.Clip])
                {
                    V2 at = b.At + (fx * q.x + fy * (q.y * b.Side)) * b.Unit;
                    Circle(at, 5.5f * b.Unit * run, new Rgba(0.07f, 0.04f, 0.02f, 0.75f * fade), 9);
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * MathX.Tau / 8f + 0.5f * TH(k * 3.1f + q.y), far = (4f + q.z * (0.5f + 0.7f * TH(k * 5.7f + q.x))) * run * b.Unit;
                        V2 mid = at + V2.FromAngle(a) * (far * 0.5f), end = at + V2.FromAngle(a + 0.4f * (TH(k * 9.1f) - 0.5f)) * far;
                        Line(at, mid, 1.5f * b.Unit, new Rgba(0.07f, 0.04f, 0.02f, 0.92f * fade)); Line(mid, end, 0.8f * b.Unit, new Rgba(0.07f, 0.04f, 0.02f, 0.92f * fade));
                        if (glow > 0f)
                        {
                            Line(at, mid, 0.7f * b.Unit, Magma.WithAlpha(glow)); Line(mid, end, 0.35f * b.Unit, Magma.WithAlpha(glow));
                        }
                    }
                }
            }
        }

        void CoBroken(CoMotion s, CoBurst b, float[] loose, float[] v)
        {
            var clip = s.Clips[b.Clip];
            s.Clips.Pose(clip, Mathf.Min(b.T, clip.Len), v, loose, out _);
            foreach (var q in CoSpots[b.Clip])
                CoDust(V3(q.x, q.y * b.Side, 0.6f), q.z, b.T / 0.95f, 9, (int)(q.y + 40f), CoSand(b.Hot));
            bmHot = b.Hot ? ColLava.WithAlpha(0.75f * (1f - Mathf.Clamp01(b.T / 1.2f))) : default(Rgba);
            CoPieces(s.Clips.Columns, loose, v, b.Side, CoSink(b), b.Hot ? ColChar : Rgba.White);
            bmHot = default(Rgba); bmTint = Rgba.White;
        }

        /// The `n` pieces of a burst of rubble as its clip has them: their places, then two of their axes; `v`: how big each is; `sink`: how far gone into the floor.
        void CoPieces(int n, float[] loose, float[] v, int side, float sink, Rgba tint)
        {
            for (int j = 0; j < n; j++)
            {
                int i = j * 3, x = i + n * 3, z = x + n * 3;
                float big = v[j] * (1f - sink * 0.5f);
                Vector3 X = V3(loose[x], loose[x + 1] * side, loose[x + 2]).normalized, Z = V3(loose[z], loose[z + 1] * side, loose[z + 2]);
                Vector3 Y = Vector3.Cross(Z, X).normalized;
                bmTint = tint;
                BmHang(CoChunks[j % 3], new BmBone { O = V3(loose[i], loose[i + 1] * side, loose[i + 2] - 3f * sink), X = X, Y = Y, Z = Vector3.Cross(X, Y) }, 0f, big);
            }
        }

        static Rgba CoSand(bool hot) => hot ? SandDark : SandBase.Mix(SandLite, 0.5f);

        /// Dust rolling out from a blow, `k` of its time gone.
        void CoDust(Vector3 at, float wide, float k, int puffs, int seed, Rgba dust)
        {
            if (k >= 1f)
                return;
            for (int q = 0; q < puffs; q++)
            {
                float a = (q + TH(seed * 1.3f + q)) * MathX.Tau / puffs, out_ = wide * (0.35f + 0.9f * TEase(k)) * (0.8f + 0.4f * TH(q * 2.7f + seed)), r = wide * (0.16f + 0.24f * TEase(k)) * (0.7f + 0.6f * TH(q * 4.3f + seed));
                Vector3 p = at + MsRound(a, out_, 0f);
                r *= 1f - k * k;
                MsBlob(p.x, p.y, r * 0.5f + 3f * k, r, r, r * 0.8f, dust.WithAlpha(0.55f * (1f - 0.6f * k)));
            }
        }

        // --- What it throws -------------------------------------------------------------------------------------------------------

        /// Where a rock it threw is now, `up` px off the floor: out of the hands that let go of it (its release pose), over and down onto its mark.
        bool CoThrown(Enemy e, ColDrop d, out V2 at, out float up)
        {
            at = d.Pos; up = 0f;
            if (!CoDrawn || d.Kind == ColDrop.Pillar)
                return false;
            float unit = e.Radius / MsUnits, k = Mathf.Clamp01(d.T / d.Dur);
            bool rock = d.Kind == ColDrop.Boulder, last = d.Kind == ColDrop.LastMeteor;
            var c = e.Colossus;
            float face = bossMotions.TryGetValue(e.Id, out var s) ? s.Face : e.Facing;
            V2.Axes(face, out V2 fx, out V2 fy);
            // (its meteors: one hand, then the other, by when each was flung: ColAct)
            float flung = c == null ? 0f : c.TurnT - d.T - Game.ColFirstAct;
            int side = Mathf.RoundToInt((flung > 2f ? flung - 1.9f : flung) / 0.5f) % 2 == 0 ? 1 : -1;
            Vector3 hand = rock ? new Vector3(24f, 0f, 66f) : last ? new Vector3(16f, 0f, 22f) : new Vector3(21f, side * 16f, 69f);
            V2 from = (rock ? e.Disp : d.From) + (fx * hand.x + fy * hand.y) * unit;
            at = V2.Lerp(from, d.Pos, k);
            float high = hand.z * unit, arc = rock ? 90f : 230f;
            up = high * (1f - k) + 4f * arc * k * (1f - k);
            return true;
        }

        /// The rock itself, tumbling: the boulder it tore out, or a molten one trailing fire. False: none (the flat one then).
        bool CoRock(Enemy e, ColDrop d, int i, float t)
        {
            if (!CoThrown(e, d, out V2 at, out float up) || !MsThings)
                return false;
            float k = Mathf.Clamp01(d.T / d.Dur), unit = e.Radius / MsUnits, size = d.Hot ? Mathf.Lerp(5.5f * unit, 27f, TEase(k * 2.5f)) : Mathf.Lerp(9.5f * unit, ColBoulderSize, TEase(k * 2.5f));
            if (!MsThingBegin(ColThings + 100 + i, at, (d.Pos - d.From).Angle, size / 10f, ColChip, 24f, 0, 1f, 0f, up))
                return true;
            if (BmBoss("Colossus") != null)
            {
                BmHang(d.Hot ? "meteor" : "boulder", BmBone.Root.Turn(Vector3.zero, 0.3f + k * 7f, 0.4f, k * 2f));
                Vector3 back = V3(-1f, 0f, (1f - 2f * k) * -0.9f).normalized;
                for (int q = 1; q <= 6; q++)  // what comes off it
                {
                    Vector3 p = back * (6f + q * 5f) + MsRound(q * 2.4f + t * 7f, 2f, 0f);
                    float g = d.Hot ? 6.5f - q * 0.8f : 2.4f - q * 0.25f;
                    MsGlow(p.x, p.y, p.z, g, g, g, d.Hot ? LavaCore.Mix(ColLava, q / 4f).WithAlpha(0.8f - q * 0.11f) : SandDark.WithAlpha(0.7f - q * 0.1f));
                }
            }
            MsThingEnd();
            return true;
        }

        // --- The figure -----------------------------------------------------------------------------------------------------------

        /// The Colossus as its motion has it: hips, back, head and jaw, its arms to its fists, each leg from the floor up, its slabs loose on it.
        void CoFigure(Enemy e, float t)
        {
            var s = CoMotionOf(e, t);
            var c = e.Colossus;
            var V = s.V;
            coDrawn = Time.time;
            var st = c != null ? c.Stage : ColStage.Awakening;
            bool stagger = c != null && c.Stagger, molten = st >= ColStage.MoltenCore, roaring = c != null && c.TransT > 0f;
            float beat = Mathf.Sin(t * (molten ? 6f : 2.6f)), heat = V[ColClips.Heat];

            // its stone: charred round the lava from the Molten Core on
            float melt = molten ? 1f : roaring && c.TransTo == ColStage.MoltenCore ? Mathf.Clamp01((Game.ColTransTime - c.TransT) / 1.2f) : 0f, glow = V[ColClips.Heart];
            bmTint = Rgba.White.Mix(ColChar, melt);
            bmHot = ColLava.Mix(LavaCore, Mathf.Clamp01(0.3f + 0.25f * beat + 0.4f * (glow - 1f))).WithAlpha(0.75f * melt);
            Rgba lava = bmHot;

            // its own steps: it leans over the foot it stands on, that side's arm going back
            float walk = V[ColClips.Walk], sway = s.Sway * walk, tread = s.Tread * walk, spit = s.Spit < 0f ? TEase(1f + s.Spit / Game.RedWarnTime) * 0.35f : Mathf.Exp(-s.Spit * 5f);
            if (s.Clip.StartsWith("Flick"))
                spit = 0f;
            Vector3 shake = stagger ? V3(Mathf.Sin(t * 53f), Mathf.Cos(t * 47f), 0f) * (0.15f + 0.75f * c.Break) : Vector3.zero;
            var hips = BmBone.Root.Turn(V3(-0.6f, 0f, 18f), V[3], V[4] + 0.06f * sway, V[5] - 0.05f * sway, s[ColClips.Hips] + V3(0f, -1.6f * sway, -0.8f * tread) + shake);
            var chest = hips.Turn(V3(-1f, 0f, 20f), V[6] + 0.03f * tread, V[7] - 0.13f * sway, V[8] + 0.03f * sway);
            BmHang("hips", hips);
            BmHang("chest", chest);
            BmHang("heart", chest.Turn(Vector3.zero, -0.1f, 0f, 0f, V3(12.4f, 0f, 30.4f)), 0f, (st == ColStage.LastStand ? 1.35f : molten ? 1.15f : 0.95f) * (0.45f + 0.55f * glow) + 0.05f * beat + 0.2f * spit);
            if (st >= ColStage.Crumbling || stagger && c.Break > 0.3f || roaring)
                BmHang("rift", chest);
            if (melt > 0.4f)
            {
                BmHang("lava", chest);
                Vector3 g = chest.At(V3(15f, 0f, 30.8f));
                float r = 8f * glow + beat;
                MsGlow(g.x, g.y, g.z, r, r, r, LavaHot.WithAlpha(0.20f * melt));
            }

            // legs, from the floor up: the shin stands on its sole, the thigh between it and the hip
            float unit = e.Radius / MsUnits;
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? 1 : -1, n = i == 0 ? ColClips.FootR : ColClips.FootL;
                string name = i == 0 ? "R" : "L";
                var f = s.Feet[i];
                Vector3 sole = CoSole(side), off = V3(f.At.X - e.Disp.X, f.At.Y - e.Disp.Y, 0f) / unit;
                Vector3 to = V3(off.x * mDir.X + off.y * mDir.Y, off.x * mSide.X + off.y * mSide.Y, sole.z + V[n + 2] + f.Up);
                Vector3 joint = hips.At(V3(-0.6f, side * 9.6f, 18.5f)), knee = V3(0.8f, side * 11.2f, 12f);
                float lean = Mathf.Clamp((joint.x + 1.4f - to.x) * 0.045f, -0.16f, 0.16f) * Mathf.Clamp01(1f - V[n + 3]);
                var shin = BmBone.Root.Turn(sole, V[n + 3] - 0.05f * f.Up + lean, MathX.WrapPi(f.Face - s.Face), 0f, to - sole);
                BmHang("shin" + name, shin);
                Vector3 end = shin.At(knee), rest = V3(1.4f, side * 1.6f, -6.5f), way = end - joint;
                var thigh = hips.Turn(Vector3.zero, 0f);
                Vector3 was = hips.Way(rest).normalized, now = way.magnitude > 2.5f ? way.normalized : was;
                if (Vector3.Dot(was, now) < 0.2f)  // (sunk down between its knees: no further over than that)
                    now = (now + was * (0.2f - Vector3.Dot(was, now) + 0.35f)).normalized;
                Vector3 axis = Vector3.Cross(was, now);
                float sin = axis.magnitude;
                if (sin > 0.01f)
                {
                    float a = Mathf.Atan2(sin, Vector3.Dot(was, now));
                    axis /= sin;
                    thigh.X = SgTurn(thigh.X, axis, a); thigh.Y = SgTurn(thigh.Y, axis, a); thigh.Z = SgTurn(thigh.Z, axis, a);
                }
                Vector3 mid = V3(-0.6f, side * 9.6f, 18.5f) + rest * 0.5f;  // (its middle halfway between the two)
                thigh.O = (joint + end) * 0.5f - thigh.Way(mid);
                BmHang("thigh" + name, thigh);
            }

            // arms: each fist where the pose has it, the hand turned to what it holds
            Vector3 rockAt = s[ColClips.Rock];
            float big = Mathf.Clamp01(V[ColClips.Big]);
            for (int side = -1; side <= 1; side += 2)
            {
                string n = side < 0 ? "L" : "R";
                Vector3 fist = s[side > 0 ? ColClips.R : ColClips.L] + V3(4f * sway * side, 0f, 0.6f * tread) + shake * 0.5f, bend = s[side > 0 ? ColClips.ElbowR : ColClips.ElbowL];
                Vector3 sh = chest.At(V3(-1f, side * 21.5f, 38f)), elbow = BmKnee(sh, fist, 10.8f, 21.9f, bend);
                var fore = BmBone.Along(elbow, fist - elbow, bend);
                BmHang("upper" + n, BmBone.Along(sh, elbow - sh, bend));
                BmHang("fore" + n, fore);
                bool open = (s.Bits & (side > 0 ? ColClips.OpenR : ColClips.OpenL)) != 0;
                float bent = V[side > 0 ? ColClips.WristR : ColClips.WristL], hot = V[side > 0 ? ColClips.HotR : ColClips.HotL];
                Vector3 palm = fore.Z;
                if (open)
                    palm = big > 0.05f ? rockAt - fist : s.Clip == "Haul" ? V3(-1f, 0f, -0.3f) : s.Clip == "Fling" ? V3(-0.3f, -side * 0.6f, 0.8f) : V3(-0.2f, -side, 0f);
                Vector3 wrist = fore.At(V3(15.5f, 0f, 0f));
                var hand = BmBone.Along(wrist, fore.X, palm);
                hand = BmBone.Along(wrist, hand.X * Mathf.Cos(bent) + hand.Z * Mathf.Sin(bent), hand.Z * Mathf.Cos(bent) - hand.X * Mathf.Sin(bent));
                hand.O = hand.At(V3(-15.5f, 0f, 0f));
                BmHang((open ? "palm" : "fist") + n, hand);
                if (melt > 0.4f)
                {
                    BmHang("veins" + n, fore);
                    if (!open)
                        BmHang("seams" + n, hand);
                }
                if (hot > 0.05f)  // molten rock out of its chest, in its palm
                {
                    Vector3 p = hand.At(V3(23f, 0f, 5f));
                    bmHot = default(Rgba); bmTint = Rgba.White;
                    BmHang("meteor", BmBone.Root.Turn(Vector3.zero, t * 3f, t * 2f, 0f, p), 0f, 0.55f * hot);
                    bmHot = lava; bmTint = Rgba.White.Mix(ColChar, melt);
                    MsGlow(p.x, p.y, p.z, 8f * hot, 8f * hot, 8f * hot, LavaHot.WithAlpha(0.3f));
                }
                // its slabs: riding up on a lifted arm, thrown about by what it does, rattling while it staggers, off as it starts to crumble
                float shrug = Mathf.Clamp01((fist.z - sh.z) / 22f);
                int k = side < 0 ? 0 : 1, m = ColClips.Slab + k * 2;
                if (st == ColStage.Awakening && MsColPlateOn(e, c, k, stagger, out float loose))
                    BmHang("slab" + n, chest.Turn(V3(-0.6f, side * 14f, 45f), 0.08f * loose * Mathf.Sin(t * 47f), 0f, V[m + 1] + side * (0.45f * shrug + 0.07f * loose * Mathf.Sin(t * 40f + side)),
                        V3(0f, side * 0.4f, 0.92f) * (V[m] + 2f * shrug + loose * (0.6f + 0.6f * Mathf.Sin(t * 61f + side)))), 1f);
                m += 4;
                if (st == ColStage.Awakening && MsColPlateOn(e, c, k + 2, stagger, out loose))
                    BmHang("back" + n, chest.Turn(V3(-12f, side * 8f, 41f), 0.08f * loose * Mathf.Sin(t * 43f + side), V[m + 1], 0.07f * loose * Mathf.Sin(t * 51f), V3(-0.85f, 0f, 0.53f) * (V[m] + loose)), 1f);
            }

            // the head between its shoulders
            var head = chest.Turn(Vector3.zero, V[9] - 0.10f * spit, V[10], V[11], V3(9.1f, 0f, 42.2f));
            bool dazed = heat < -0.5f;
            if (dazed)
                bmHot = ColCold.WithAlpha(0.85f);
            else if (heat > 0.05f && melt <= 0f)
                bmHot = LavaCore.WithAlpha(0.7f * Mathf.Clamp01(heat));
            BmHang("head", head, 0.6f);
            BmHang("jaw", head.Turn(V3(1f, 0f, -1f), V[ColClips.Jaw] + 0.55f * spit), 0.4f);
            bmHot = lava;
            if (dazed)
                MsColDaze(head.At(V3(0f, 0f, 4f)), t);

            if (big > 0.02f)  // the boulder, torn out of the floor and over its head
                BmHang("boulder", BmBone.Root.Turn(Vector3.zero, 0.3f, (c != null ? c.HoldSide : 1) * 0.4f, 0f, rockAt), 0f, 0.95f * big);
            if (c != null && c.HoldT <= 0f && st == ColStage.LastStand)
                CoErupt(c, chest, t);
            if (st == ColStage.Crumbling && !roaring)
                MsColChips(t, ColChip);
        }

        /// The last stand's meteors burst straight out of its chest: the flash of that.
        void CoErupt(ColossusState c, BmBone chest, float t)
        {
            foreach (var d in c.Drops)
                if (d.Kind == ColDrop.LastMeteor && d.T < 0.35f)
                {
                    float k = d.T / 0.35f;
                    Vector3 p = chest.At(V3(15f, 0f, 31f));
                    for (int q = 0; q < 6; q++)
                    {
                        Vector3 o = p + MsRound(q * 1.05f + d.Pos.X, 4f + 14f * TEase(k), 8f * k);
                        float g = 5f * (1f - k);
                        MsGlow(o.x, o.y, o.z, g, g, g, LavaCore.Mix(ColLava, k).WithAlpha(0.9f * (1f - k)));
                    }
                    float r = 14f * (1f - k);
                    MsGlow(p.x, p.y, p.z, r, r, r, LavaCore.WithAlpha(0.45f));
                }
        }
    }
}
