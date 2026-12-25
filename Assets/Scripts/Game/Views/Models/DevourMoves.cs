using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Where each number of the Devourer's poses is (Tools/Blender/devourer_moves.py, CHANNELS; BossMoves.cs plays them): its spine, ten places from the neck's end to the tail, in the figure's
    /// frame, and what its maw and its insides are at. What's loose is its skin: ten rings of eight round that spine.
    static class DevourClips
    {
        public const int Spine = 0, Mouth = 30, Open = 33, Upper = 34, Lower = 35, Grind = 36, Lump = 37, Bulge = 39, Fat = 41, Green = 42, Hot = 43, Crawl = 44, Lag = 45, Track = 46;

        /// Null when the file isn't there (it's posed in code instead: BmDevourPose).
        public static BossClips Get() => BossClips.Get("DevourerMoves");
    }

    public partial class ArenaApp
    {
        sealed class DvMotion : BossMotion
        {
            public DevourTurn Turn, Prior;                 // the turn, and the attack before it
            public float Since = 99f;                      // seconds since that attack's last strike, or since it ended
            public float Bit = 99f;                        // into its bite (below 0: on its way there)
            public float Meal = 99f; public int Eats;      // into gobbling a morsel, and which
            public float In = 99f, Out = 99f; public int Had;  // since it swallowed whoever is inside it; into spitting them out
            public float Up = 99f, Under;                  // since it came up out of the floor; how long it has been under it
            public string Down = "Dive", Rise = "Erupt";   // the clip it went down in, and the one it comes up in
            public V2 Dived, Last;                         // where it was when it went down; where it was last frame
            public float DivedFace, Swims;                 // and which way it faced; which way it goes under the floor
            public readonly List<V2> Past = new List<V2>();    // the way it has come under the floor
            public readonly float[] Trail = new float[10]; // which way each place down its body still lies
            public float Teeth, Held;                      // how far its teeth have gone round; the lump of whoever is inside it, over a clip that has none
            public readonly List<DvBurst> Bursts = new List<DvBurst>();
            public readonly Dictionary<int, Vector3> Lobs = new Dictionary<int, Vector3>();  // where each glob of bile, or morsel, left it: on the floor, and how high
        }

        /// The floor broken, or dust beaten out of it: which clip of rubble (null: only dust), where, how big it was then.
        struct DvBurst
        {
            public string Clip;
            public V2 At;
            public float Face, Unit, T, Wide;
            public bool Hole;
        }

        /// What each clip does to the floor, and when: `Ahead` of its middle.
        struct DvBlow
        {
            public string Clip, Burst;
            public float At, Ahead, Wide;
            public DvBlow(string clip, float at, string burst, float ahead, float wide) { Clip = clip; At = at; Burst = burst; Ahead = ahead; Wide = wide; }
        }

        static readonly DvBlow[] DvBlows =
        {
            new DvBlow("Dash", 0.03f, null, -14f, 16f), new DvBlow("Bite", 0.09f, null, 24f, 17f), new DvBlow("Crunch", 0.06f, "bIn", 50f, 15f), new DvBlow("Gobble", 0.4f, null, 52f, 11f), new DvBlow("Cough", 0.65f, null, 4f, 24f),
            new DvBlow("Erupt", 1.25f, null, -6f, 34f), new DvBlow("Jaws", 3.09f, null, 36f, 15f), new DvBlow("ToGorging", 2f, null, 6f, 26f), new DvBlow("ToRavenous", 2f, null, 6f, 26f),
        };

        // devourer_moves.py's times: when each clip's strike lands in it, and how long before its first one an attack is begun
        const float DvCurl = 0.6f, DvCoil = 0.7f, DvBite = 0.06f, DvSpit = 0.35f, DvGobble = 0.4f, DvBreath = 0.3f, DvHurl = 0.35f, DvIn = 0.5f, DvInAgain = 1.05f, DvOut = 0.35f, DvTeeth = 0.2f, DvLob = 0.95f;
        const float DvTail = 0.7f;        // how long after it dived the last of it is in
        const float DvHoleAt = 37.5f, DvHoleAgain = 40.5f, DvBurstTime = 1.9f;
        const int DvThings = 51000000;    // (its figures under the floor, its rubble and what it throws, past the Colossus's)

        /// Whether it plays Blender's moves, in the 3D view.
        static bool DvMoves => BossBlender && DevourClips.Get() != null;

        float dvDrawn = -9f;
        bool DvDrawn => MsThings && Mathf.Abs(Time.time - dvDrawn) < 0.1f;

        float DevourFaces(Enemy e, float t) => DvMoves ? DvMotionOf(e, t).Face : e.Facing;

        /// Its motion this frame: worked out the first time it's asked for.
        DvMotion DvMotionOf(Enemy e, float t)
        {
            var s = BossMotionOf<DvMotion>(e, DevourClips.Get());
            if (!s.Tick(t))
                return s;
            float at = t, face = e.Facing, quick = 6f, wasAt = s.At;
            bool along = false;
            if ((e.Disp - s.Last).LengthSq > 90f * 90f)
                s.Face = s.Aim = face;
            s.Last = e.Disp;
            string was = s.Clip, clip = BossShowClip(e, ref at, ref face) ?? (e.Devour == null || game.IsSpawning(e) ? s.Round("Stand", ref at) : DvClip(e, e.Devour, s, ref at, ref face, ref quick, ref along));
            s.Look(face, quick, along);
            s.Play(clip, at, DvOver(clip, was));
            float full = e.Devour != null && e.Devour.SwallowId != 0 && clip != "Gulp" && clip != "Full" && clip != "Hurl" ? 1f : 0f;
            s.Held = Mathf.MoveTowards(s.Held, full, s.Dt / 0.15f);
            s.Teeth += s.V[DevourClips.Grind] * s.Dt;
            for (int i = 0; i < 10; i++)  // each place down it comes round after the one before
                s.Trail[i] = i == 0 || s.Dt > 0.3f ? s.Face : s.Trail[i] + MathX.WrapPi(s.Trail[i - 1] - s.Trail[i]) * (1f - Mathf.Exp(-15f * s.Dt));
            DvStrike(e, s, was, wasAt);
            return s;
        }

        /// How long a clip takes to come in over the one before it.
        static float DvOver(string clip, string was)
        {
            switch (clip)
            {
                case "Dash": case "Bite": case "Crunch": return was == "Dash" ? 0.04f : 0.06f;
                case "Breach": case "Erupt": case "Swim": return was == clip ? 0.05f : 0.001f;
                case "Dive": return was == "Swim" ? 0.001f : 0.14f;
                case "Whirl": case "Spew": case "Heave": case "Gulp": case "Hurl": return 0.10f;
                case "Stand": case "Gape": return 0.34f;
                case "Feast": return 0.25f;
                default: return clip.StartsWith("To") ? 0.10f : 0.16f;
            }
        }

        /// What it's doing, as a clip and how far into it; which way it faces, how quickly it turns there, and whether it goes round with that as it moves.
        string DvClip(Enemy e, DevourState d, DvMotion s, ref float at, ref float face, ref float quick, ref bool along)
        {
            float tt = d.TurnT, left = Mathf.Max(0f, d.TurnLen - tt), t = at;
            bool rest = d.Turn == DevourTurn.Rest;
            if (d.Turn != s.Turn)
            {
                if (s.Turn != DevourTurn.Rest)
                    s.Prior = s.Turn;
                s.Turn = d.Turn; s.Meal = 99f;
            }
            s.Count(d, (int)d.Turn, rest);
            s.Up += s.Dt; s.Out += s.Dt; s.In += s.Dt;
            if (s.Bit >= 0f)
                s.Bit += s.Dt;
            string idle = d.Stage >= DevourStage.Ravenous ? "Gape" : "Stand", clip;
            if (d.TransT > 0f)
            {
                at = 2f - d.TransT; quick = 3f;
                s.Since = s.Bit = s.Up = s.Out = s.Meal = 99f; s.Had = 0; s.Under = 0f;
                return d.TransTo == DevourStage.Gorging ? "ToGorging" : "ToRavenous";
            }
            if ((clip = DvBurrow(e, d, s, ref at, ref face, ref quick)) != null || (clip = DvLunge(e, d, s, ref at, ref face, ref quick)) != null)
                return clip;
            if (d.Stage == DevourStage.LastStand)  // coiled up in the middle, going round with its streams
            {
                s.Had = d.SwallowId;
                face = d.Arm; along = s.Clip == "Feast"; quick = tt < 1f ? 2.6f : 4f;
                at = tt < 1f ? tt : tt - 1f;
                return tt < 1f ? "Wind" : s.Round("Feast", ref at);
            }
            if ((clip = DvFull(d, s, ref at, ref quick)) != null)
                return clip;
            if (!rest)
            {
                float every = Game.DevourEvery(d.Turn);  // (by the fight's own clock)
                bool begun = tt > Game.DevourFirst + 0.1f || d.ActT > Game.DevourFirst + 0.001f;
                if (every > 0f)
                    s.Since = begun ? Mathf.Clamp(every - d.ActT, 0f, every) : 99f;
                return DvAttack(e, d, s, d.Turn, s.Since, every > 0f ? d.ActT : d.ShotIn, tt + d.ActT < d.TurnLen, t, ref at, ref face, ref quick, ref along) ?? s.Round(idle, ref at);
            }
            // the breather: the wind-up of the next attack, or the last one's follow-through
            s.Since += s.Dt;
            var next = Game.DevourTurnBeside(d, 1);
            clip = DvAttack(e, d, s, next, 99f, d.ShotEvery > 0f && next != DevourTurn.Hungry ? d.ShotIn : left + Game.DevourFirst, true, t, ref at, ref face, ref quick, ref along);
            if (clip == null)
            {
                float since = s.Prior == DevourTurn.Spiral || s.Prior == DevourTurn.Vomit ? tt : s.Since;
                at = t;
                clip = since < 90f ? DvAttack(e, d, s, s.Prior, since, 99f, false, t, ref at, ref face, ref quick, ref along) : null;
            }
            if (clip != null)
                return clip;
            at = t;
            return s.Round(idle, ref at);
        }

        /// An attack, `since` seconds after its last strike (99: before the first) and `to` before its next (`more`: if there is one); null: nothing to do for it now. The breather's, too.
        string DvAttack(Enemy e, DevourState d, DvMotion s, DevourTurn turn, float since, float to, bool more, float t, ref float at, ref float face, ref float quick, ref bool along)
        {
            float tt = d.TurnT;
            bool now = d.Turn == turn, begun = since < 90f;
            switch (turn)
            {
                case DevourTurn.Spiral:
                    if (now && s.Shot < 90f || now && tt > 0.6f)  // round and round with its two streams
                    {
                        face = d.Arm; along = s.Clip == "Whirl"; quick = 14f;
                        at = tt;
                        return s.Round("Whirl", ref at);
                    }
                    if (begun && !now)  // giddy
                    {
                        at = since; quick = 5f;
                        return since < s.Clips["Dizzy"].Len ? "Dizzy" : null;
                    }
                    if (to > DvCurl)
                        return null;
                    at = DvCurl - to;
                    face = d.Arm; quick = 1.5f + 9f * at / DvCurl;  // (heaves itself round, slow to start)
                    return "Curl";
                case DevourTurn.Hungry:
                    if (now && s.Meal >= 90f)
                        DvHunts(e, s);
                    if (now && s.Meal < 90f)
                        return DvGobbles(e, s, ref at, ref quick);
                    if (!now)
                    {
                        at = DvSpit - (to - Game.DevourFirst);  // (its morsels leave it as the turn begins)
                        return begun || at < 0f ? null : "Cough";
                    }
                    quick = 5f;
                    if (s.Shot > 90f)  // (it looks after them before it goes for one)
                    {
                        quick = 0.6f;
                        at = DvSpit + Game.DevourFirst * tt / Mathf.Max(0.01f, tt + d.ShotIn);  // (its first ring as it lands)
                        return "Cough";
                    }
                    at = s.ShotAt(d.ShotIn, d.ShotEvery, tt + d.ShotIn < d.TurnLen, 0.5f, s.Clips["Heave"].Len, out bool heaving);
                    return heaving || s.Shot < 0.7f ? "Heave" : null;
                case DevourTurn.Inhale:
                    if (!now)
                        return null;
                    if (d.InhaleT > 0f)
                    {
                        at = DvBreath + Game.InhaleTime - d.InhaleT; quick = 12f;
                        s.Since = 0f;
                        return "Inhale";
                    }
                    s.Since += s.Dt;
                    to = d.Fired == 0 ? Game.DevourFirst - tt : d.Fired == 1 ? Game.InhaleTwo - tt : 99f;
                    if (to < (d.Fired == 0 ? DvBreath : 0.10f))
                    {
                        at = DvBreath - Mathf.Max(0f, to); quick = 12f;
                        return "Inhale";
                    }
                    at = DvBreath + Game.InhaleTime + s.Since;
                    return at < s.Clips["Inhale"].Len ? "Inhale" : null;
                case DevourTurn.Bile:
                    if (begun && (more || since < 0.6f))
                        at = Mathf.Min(since, 1.499f);
                    else if (!begun && to <= DvLob)
                        at = 1.4999f - to;
                    else
                        return null;
                    return "Lob";
                case DevourTurn.Burrow:
                    if (now ? d.Fired > 0 : begun)
                        return null;
                    to = now ? Game.DevourFirst - tt : to;
                    if (to > DvIn)
                        return null;
                    at = DvIn - Mathf.Max(0.001f, to); quick = 12f;
                    return "Dive";
                case DevourTurn.Snap:
                case DevourTurn.Frenzy:
                    to += turn == DevourTurn.Snap ? Game.SnapWarn : Game.FrenzyWarn;  // (until it's let go)
                    if (to > DvCoil || !more || now && d.Fired >= Game.DevourBites(turn))
                        return null;
                    at = DvCoil - to; quick = 12f;
                    return "Coil";
                case DevourTurn.Jaws:
                    if (more && to <= (begun ? 0.1f : DvTeeth))
                        at = DvTeeth - to;
                    else if (begun && since < s.Clips["Jaws"].Len - DvTeeth)
                        at = DvTeeth + since;
                    else
                        return null;
                    return "Jaws";
                case DevourTurn.Vomit:
                    if (now && s.Shot < 90f)
                    {
                        along = s.Clip == "Spew"; quick = 16f;
                        at = s.Clip == "Spew" ? s.At + s.Dt : 0f;
                        return s.Round("Spew", ref at);
                    }
                    if (begun && !now)
                    {
                        at = since; quick = 3f;
                        return since < s.Clips["Dribble"].Len ? "Dribble" : null;
                    }
                    at = s.Clips["Retch"].Len - to; quick = 9f;
                    return at < 0f ? null : "Retch";
            }
            return null;
        }

        /// Its lunges: drawn back while the line shows, let go, and its jaws shut as it gets there; then whatever it does with what's in them.
        string DvLunge(Enemy e, DevourState d, DvMotion s, ref float at, ref float face, ref float quick)
        {
            var turn = d.Turn == DevourTurn.Rest ? s.Prior : d.Turn;
            string bite = turn == DevourTurn.Frenzy ? "Crunch" : "Bite";
            if (d.Lunging)
            {
                face = d.LungeAng;
                if (d.LungeWarn > 0f)
                {
                    s.Bit = 99f; quick = 14f;
                    at = Mathf.Max(0f, DvCoil - d.LungeWarn);
                    return "Coil";
                }
                float gone = (e.Disp - d.LungeFrom).Length, to = Mathf.Max(0f, d.LungeLen - gone) / Game.DevourLungeSpeed;
                quick = 40f;
                if (to < DvBite)
                {
                    at = s.Bit = DvBite - to;
                    return bite;
                }
                s.Bit = -1f;
                at = Mathf.Min(gone / Game.DevourLungeSpeed, s.Clips["Dash"].Len - 0.001f);
                return "Dash";
            }
            if (s.Bit < 0f)  // (it got there between two frames)
                s.Bit = DvBite;
            if (s.Bit >= s.Clips[bite].Len)
                return null;
            float next = d.ActT + (turn == DevourTurn.Snap ? Game.SnapWarn : Game.FrenzyWarn);
            if (d.Turn == turn && d.Fired < Game.DevourBites(turn) && next <= DvCoil)
                return null;  // (drawing back for the next one already)
            at = s.Bit; quick = s.Bit < 0.5f ? 1.5f : 6f;
            return bite;
        }

        /// Into the floor, along under it (DvUnder draws it there) and up out of it: down again at once, or over onto its belly.
        string DvBurrow(Enemy e, DevourState d, DvMotion s, ref float at, ref float face, ref float quick)
        {
            float under = d.BurrowT, rise = Game.BurrowTime - DvOut;
            if (under > 0f)
            {
                if (s.Under <= 0f)  // gone under just now
                {
                    s.Down = s.Clip == "Breach" ? "Breach" : "Dive"; s.Dived = e.Disp; s.DivedFace = s.Face; s.Swims = s.Face;
                    s.Rise = d.Fired <= 1 ? "Breach" : "Erupt";
                    s.Past.Clear();
                    s.Past.Add(e.Disp);
                    DvBreaks(s, new DvBurst { Clip = "bIn", At = e.Disp + V2.FromAngle(s.Face) * ((s.Down == "Dive" ? DvHoleAt : DvHoleAgain) * e.Radius / MsUnits), Face = s.Face, Unit = e.Radius / MsUnits, Wide = 17f, Hole = true });
                }
                if (s.Under < rise && under >= rise)
                    s.Face = s.Aim = face;  // (it comes up facing whoever it's under)
                s.Under = under; s.Up = -1f; quick = 0f;
                V2 by = e.Disp - s.Past[s.Past.Count - 1];
                if (by.LengthSq > 9f)
                {
                    s.Swims += MathX.WrapPi(by.Angle - s.Swims) * (1f - Mathf.Exp(-9f * s.Dt));
                    s.Past.Add(e.Disp);
                }
                if (under < DvTail)
                {
                    at = (s.Down == "Dive" ? DvIn : DvInAgain) + under;
                    return s.Down;
                }
                at = under < rise ? under : under - rise;
                return under < rise ? s.Round("Swim", ref at) : s.Rise;
            }
            if (s.Under > 0f)  // out!
            {
                s.Under = 0f; s.Up = 0f;
                DvBreaks(s, new DvBurst { Clip = "bOut", At = e.Disp, Face = s.Face, Unit = e.Radius / MsUnits, Wide = 26f, Hole = true });
            }
            at = DvOut + s.Up;
            if (at >= s.Clips[s.Rise].Len || s.Up < 0f)
                return null;
            if (s.Rise == "Breach")
            {
                if (at > DvInAgain + 0.25f)
                    return null;  // (it isn't going down again after all)
                at = Mathf.Min(at, DvInAgain - 0.001f);
            }
            quick = s.Rise == "Breach" || at < 1.2f ? 0f : 4f;
            return s.Rise;
        }

        /// Somebody inside it: down they go, kick, and are spat out again.
        string DvFull(DevourState d, DvMotion s, ref float at, ref float quick)
        {
            if (d.SwallowId != 0)
            {
                if (s.Had == 0)
                    s.In = 0f;
                s.Had = d.SwallowId; s.Out = 99f;
                float left = game.Players.TryGetValue(s.Had, out var p) ? p.SwallowT : 9f, gulp = s.Clips["Gulp"].Len;
                if (left < DvHurl)
                {
                    at = DvHurl - Mathf.Max(0.001f, left); quick = 14f;
                    return "Hurl";
                }
                if (d.Turn == DevourTurn.Bile && d.Fired > 0)
                    return null;  // (it goes on spitting round them)
                at = s.In < gulp ? s.In : s.In - gulp; quick = 4f;
                return s.In < gulp ? "Gulp" : s.Round("Full", ref at);
            }
            if (s.Had != 0)
            {
                s.Had = 0; s.Out = DvHurl;
            }
            if (s.Out >= s.Clips["Hurl"].Len)
                return null;
            at = s.Out; quick = 8f;
            return "Hurl";
        }

        /// Whether a morsel is close enough to go for: it's eaten as its jaws shut.
        void DvHunts(Enemy e, DvMotion s)
        {
            foreach (var m in game.Enemies.Values)
                if (m.Type == EnemyType.Morsel && m.Hp > 0f && !game.IsSpawning(m) && DvReaches(e, m) < DvGobble)
                {
                    s.Eats = m.Id; s.Meal = Mathf.Max(0f, DvGobble - DvReaches(e, m));
                    return;
                }
        }

        /// Seconds until it's on a morsel.
        static float DvReaches(Enemy e, Enemy m) => Mathf.Max(0f, (m.Disp - e.Disp).Length - e.Radius - m.Radius - 4f) / Game.MorselCrawl;

        string DvGobbles(Enemy e, DvMotion s, ref float at, ref float quick)
        {
            s.Meal += s.Dt;
            if (game.Enemies.TryGetValue(s.Eats, out var m) && m.Hp > 0f)
                s.Meal = Mathf.Min(DvGobble - 0.001f, Mathf.Max(s.Meal, DvGobble - DvReaches(e, m)));
            else
                s.Meal = Mathf.Max(DvGobble, s.Meal);
            at = s.Meal; quick = at < DvGobble ? 14f : 2f;
            if (s.Meal >= s.Clips["Gobble"].Len)
                s.Meal = 99f;
            return "Gobble";
        }

        // --- Laid out from the moves ---------------------------------------------------------------------------------------------

        float[] dvLoose, dvSwimV, dvSwimLoose;  // (its skin this frame; the figure swimming under the floor while the end of it still goes in)
        readonly float[] dvGirth = new float[10];
        float dvFat, dvLump, dvLumpBig, dvBulge, dvBulgeBig, dvHeld, dvT, bmdExtra;
        float dvFrom, dvTo;       // (how much of the spine is out of the floor)
        bool dvHid;               // (whether the corner just placed is under it, and the spine's frame there)
        BmBone dvAt, dvHookOn;
        System.Func<Vector3, float, Vector3> dvHookWarp;
        System.Func<Vector3, Vector3> dvHookWay;
        System.Func<Vector3, float, Vector3> dvBodyWarp, dvMawWarp;
        System.Func<Vector3, Vector3> dvBodyWay, dvMawWay;

        void DvPose(Enemy e, DvMotion s, float t) => DvPose(e, s, s.V, s.Loose, t, 0f);

        /// The spine, the mouth and what's in its body, as a pose has them; `sunk`: that much lower.
        void DvPose(Enemy e, DvMotion s, float[] v, float[] loose, float t, float sunk)
        {
            dvDrawn = Time.time;
            dvLoose = loose; dvT = t;
            int stage = e.Devour == null ? 0 : (int)(e.Devour.TransT > 0f ? e.Devour.TransTo : e.Devour.Stage);
            MsWalk(e, out _, out float amt, out V2 mv);
            float way = msSteps.TryGetValue(e.Id, out var walked) ? walked.Way * MathX.Tau / 60f : 0f, crawl = v[DevourClips.Crawl], lag = v[DevourClips.Lag], track = v[DevourClips.Track];
            for (int i = 0; i < 10; i++)
            {
                Vector3 p = V3(v[i * 3], v[i * 3 + 1], v[i * 3 + 2] - sunk);
                float slack = Mathf.Min(1f, i / 4f);
                p.y += crawl * (2.4f + 3f * amt) * Mathf.Sin(t * 1.6f + way - i * 0.95f) * slack;
                p.z += crawl * Mathf.Max(0f, Mathf.Sin(way * 1.5f - i * 1.3f)) * 2.5f * amt * slack;
                float turn = Mathf.Clamp(MathX.WrapPi(s.Trail[i] - s.Face), -1.5f, 1.5f) * lag;
                if (Mathf.Abs(turn) > 0.001f)
                    p = V3(p.x * Mathf.Cos(turn) - p.y * Mathf.Sin(turn), p.x * Mathf.Sin(turn) + p.y * Mathf.Cos(turn), p.z);
                if (track > 0.5f)
                    p = DvTracked(e, s, p);
                bmdSpine[i] = p;
            }
            // as long as the pose has it, however it was bent since; thinner where it's drawn out
            float before = 1f;
            for (int i = 1; i < 10; i++)
            {
                float link = DevourFar[i] - DevourFar[i - 1], want = Mathf.Max(link * 0.88f, V3(v[i * 3] - v[i * 3 - 3], v[i * 3 + 1] - v[i * 3 - 2], v[i * 3 + 2] - v[i * 3 - 1]).magnitude);
                Vector3 by = bmdSpine[i] - bmdSpine[i - 1];
                if (track <= 0.5f && by.sqrMagnitude > 1e-4f)
                    bmdSpine[i] = bmdSpine[i - 1] + by * (want / by.magnitude);
                float thick = Mathf.Clamp(Mathf.Sqrt(link / Mathf.Max(0.01f, want)), 0.74f, 1.28f);
                dvGirth[i - 1] = i == 1 ? thick : (before + thick) * 0.5f;
                before = dvGirth[i] = thick;
            }
            BmLaySpine();
            dvFat = v[DevourClips.Fat] + (stage == 1 ? 0.13f : 0f);
            dvLump = v[DevourClips.Lump]; dvLumpBig = v[DevourClips.Lump + 1]; dvBulge = v[DevourClips.Bulge]; dvBulgeBig = v[DevourClips.Bulge + 1];
            dvHeld = s.Held * (0.34f + 0.12f * Mathf.Sin(t * 9f) * Mathf.Sin(t * 5.3f));
            bmdT = t; bmdOpen = Mathf.Max(0f, v[DevourClips.Open]); bmdExtra = 0.28f * Mathf.Max(0f, bmdOpen - 1f);
            bmdGulp = s.Held > 0.5f ? 0.42f : dvLump; bmdGulpBig = dvLumpBig; bmdFat = dvFat; bmdBreath = 0.03f;
            bmdGreen = v[DevourClips.Green]; bmdHot = v[DevourClips.Hot]; bmdRound = s.Teeth; bmdUpper = v[DevourClips.Upper]; bmdLower = v[DevourClips.Lower];
            var neck = BmSpine(0f);
            Vector3 fore = V3(v[DevourClips.Mouth], v[DevourClips.Mouth + 1], v[DevourClips.Mouth + 2]).normalized;
            if (track > 0.5f)
                fore = neck.X;
            bmdMouth = BmBone.Along(neck.O + (neck.X + fore) * 1.3f, fore, neck.Z);
            if (dvBodyWarp == null)
            {
                dvBodyWarp = DvWormAt; dvMawWarp = DvMawAt;
                dvBodyWay = k => dvHid ? Vector3.zero : dvAt.Way(k);
                dvMawWay = k => bmdMouth.Way(V3(k.x, k.y * Mathf.Cos(bmdSpin) + k.z * Mathf.Sin(bmdSpin), k.z * Mathf.Cos(bmdSpin) - k.y * Mathf.Sin(bmdSpin)));
            }
            // how much of it is out of the floor
            dvFrom = 99f; dvTo = -1f;
            for (int i = 0; i <= DevourSteps; i++)
            {
                float u = i * 9f / DevourSteps, x = bmdLaid[i].X.z;
                if (bmdLaid[i].O.z + Mathf.Lerp(DevourThick[Mathf.Min(8, (int)u)], DevourThick[Mathf.Min(8, (int)u) + 1], u - Mathf.Min(8, (int)u)) * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x)) <= 0.6f)
                    continue;
                dvFrom = Mathf.Min(dvFrom, i == 0 ? -9f : u - 0.2f); dvTo = i == DevourSteps ? 99f : u + 0.2f;
            }
            bmdMouthUnder = track > 0.5f || Mathf.Max(bmdMouth.O.z + 17f * Mathf.Sqrt(Mathf.Max(0f, 1f - bmdMouth.X.z * bmdMouth.X.z)), bmdMouth.O.z + 13f * bmdMouth.X.z) < 1f;
            bmdBodyWarp = dvBodyWarp; bmdMawWarp = dvMawWarp; bmdBodyWay = dvBodyWay; bmdMawWay = dvMawWay;
        }

        /// A place on its body under the floor, on the way it has come: as far back along it, `p.y` to its side; what hasn't gone in yet is out of sight.
        Vector3 DvTracked(Enemy e, DvMotion s, Vector3 p)
        {
            float unit = e.Radius / MsUnits, back = Mathf.Max(0f, 13f - p.x) * unit;
            V2 at = e.Disp, way = V2.FromAngle(s.Swims);
            for (int i = s.Past.Count - 1; i >= 0 && back > 0f; i--)
            {
                V2 by = at - s.Past[i];
                float far = by.Length;
                if (far < 0.01f)
                    continue;
                way = by * (1f / far);
                at -= way * Mathf.Min(far, back);
                back -= far;
            }
            if (back > 0f)
            {
                at -= way * back; p.z -= back / unit * 1.2f;
            }
            V2.Axes(s.Swims, out V2 fx, out V2 fy);
            V2 off = (at - e.Disp) * (1f / unit) + new V2(-way.Y, way.X) * p.y;
            return V3(off.X * fx.X + off.Y * fx.Y, off.X * fy.X + off.Y * fy.Y, p.z);
        }

        /// Where a corner that's under the floor shows: spread on it where the body lies on it, drawn in to where it goes through it where it's in it. (`c`: the middle of its ring, `r` across, along `x`.)
        static Vector3 DvFloor(Vector3 q, Vector3 c, Vector3 x, float r)
        {
            if (q.z >= 0.4f)
                return q;
            float level = Mathf.Sqrt(Mathf.Max(0f, 1f - x.z * x.z)), sunk = Mathf.Clamp01((0.6f - c.z / Mathf.Max(0.1f, r)) / 0.4f);
            Vector3 top = level < 0.05f ? c : c + V3(-x.x * x.z, -x.y * x.z, 1f - x.z * x.z) * (r / level), to = top.z <= 0.4f ? c : Vector3.Lerp(q, top, (0.4f - q.z) / (top.z - q.z));
            q = Vector3.Lerp(q, to, sunk);
            q.z = 0.4f;
            return q;
        }

        Vector3 DvWormAt(Vector3 p, float w)
        {
            float far = -p.x;
            int k = 0;
            while (k < 8 && far > DevourFar[k + 1])
                k++;
            float u = k + (far - DevourFar[k]) / (DevourFar[k + 1] - DevourFar[k]), over = Mathf.Max(0f, u - 9f) + Mathf.Min(0f, u), c = Mathf.Clamp(u, 0f, 9f), v = c / 9f, f = Mathf.Clamp01(u - k);
            float g = (v - dvLump) / 0.075f, h = (v - dvBulge) / 0.075f, held = (v - 0.42f) / 0.085f;
            float fat = 1f + (dvFat + 0.03f * Mathf.Sin(dvT * 2.5f - v * 7f)) * Mathf.Sin(Mathf.PI * Mathf.Min(1f, v * 1.15f)) + dvLumpBig * Mathf.Exp(-g * g) + dvBulgeBig * Mathf.Exp(-h * h) + dvHeld * Mathf.Exp(-held * held);
            fat *= Mathf.Lerp(dvGirth[k], dvGirth[k + 1], f);
            dvHid = u < dvFrom || u > dvTo;
            if (dvHid)  // (all of it in one place, where the rest goes into the floor)
            {
                var q = BmSpine(dvTo < 0f ? 0f : Mathf.Clamp(u, dvFrom, dvTo)).O;
                q.z = 0.4f;
                return q;
            }
            var b = dvAt = BmSpine(u);
            // its skin, between the rings of the simulated one
            float r = Mathf.Sqrt(p.y * p.y + p.z * p.z), a = Mathf.Atan2(p.y, p.z) / MathX.Tau * 8f, thick = Mathf.Lerp(DevourThick[k], DevourThick[k + 1], f), share = Mathf.Min(1.2f, r / Mathf.Max(0.5f, thick));
            if (a < 0f)
                a += 8f;
            int col = Mathf.Min(7, (int)a);
            Vector3 skin = Vector3.Lerp(DvSkin(k, col, a - col), DvSkin(k + 1, col, a - col), f) * share;
            Vector3 at = b.O + b.Y * (p.y * fat + skin.y) + b.Z * (p.z * fat + skin.z) + b.X * (skin.x - over * (u > 9f ? 6.5f : 9.5f));
            return DvFloor(at, b.O, b.X, thick * fat);
        }

        Vector3 DvSkin(int row, int col, float f)
        {
            int i = (row * 8 + col) * 3, j = (row * 8 + (col + 1) % 8) * 3;
            return new Vector3(dvLoose[i] + (dvLoose[j] - dvLoose[i]) * f, dvLoose[i + 1] + (dvLoose[j + 1] - dvLoose[i + 1]) * f, dvLoose[i + 2] + (dvLoose[j + 2] - dvLoose[i + 2]) * f);
        }

        /// BmMawAt, opening past where its lips stop there, and through the floor.
        Vector3 DvMawAt(Vector3 p, float w)
        {
            float x = p.x - 2.7f, r = Mathf.Sqrt(p.y * p.y + p.z * p.z), a = Mathf.Atan2(p.y, p.z) + bmdSpin, k = Mathf.Clamp01((x + 9f) / 9f);
            r *= Mathf.Lerp(1f, Mathf.Lerp(0.66f, 1.10f, bmdOpen) + bmdExtra + 0.035f * Mathf.Sin(a * 3f + bmdT * 5f), k * k * (3f - 2f * k));
            r = Mathf.Max(0.2f, r + w * Mathf.Lerp(-5.2f, 4.2f, bmdOpen));
            x += w * Mathf.Lerp(-2.4f, 1.5f, bmdOpen) + k * Mathf.Lerp(1.8f, -0.8f, bmdOpen);
            return DvFloor(bmdMouth.At(V3(x, Mathf.Sin(a) * r, Mathf.Cos(a) * r)), bmdMouth.At(V3(x, 0f, 0f)), bmdMouth.X, r);
        }

        /// A hook that comes up through the floor: what's under it, drawn up along it to there.
        void DvHook(BmBone hook)
        {
            dvHookOn = hook;
            if (dvHookWarp == null)
            {
                dvHookWarp = (p, w) =>
                {
                    Vector3 q = dvHookOn.At(p);
                    if (q.z < 0.4f)
                        q += dvHookOn.X * (Mathf.Abs(dvHookOn.X.z) > 0.3f ? (0.4f - q.z) / dvHookOn.X.z : 0f);
                    q.z = Mathf.Max(0.4f, q.z);
                    return q;
                };
                dvHookWay = k => dvHookOn.Way(k);
            }
            if (hook.At(V3(16f, 0f, 0f)).z > 1f)
                BmWarped("hook", dvHookWarp, dvHookWay, 0.3f);
        }

        /// What goes into its mouth and comes out of it, in the figure's frame.
        void DvBreathes(Enemy e, DvMotion s, float t)
        {
            var d = e.Devour;
            if (d == null || d.TransT > 0f)
                return;
            bool feast = s.Clip == "Feast", breath = d.InhaleT > 0f && s.Clip == "Inhale";
            if (breath || feast)  // the air, and all that's loose in it, wound into its mouth
                for (int i = 0; i < 16; i++)
                {
                    float p = MathX.Fmod(t * 1.7f + TH(i * 3.7f), 1f), a = i * 2.4f + p * 1.6f, near = 1f - p, far = near + 0.10f, len = feast ? 75f : 120f, wide = feast ? 34f : 50f;
                    Vector3 from = bmdMouth.At(V3(2f + len * far, Mathf.Cos(a - 0.16f) * (7f + wide * far), Mathf.Sin(a - 0.16f) * (7f + wide * far))), to = bmdMouth.At(V3(2f + len * near, Mathf.Cos(a) * (7f + wide * near), Mathf.Sin(a) * (7f + wide * near)));
                    if (from.z > 1f && to.z > 1f)
                        MsVein(from, to, 0.5f + 0.5f * near, (feast ? MawRed.Mix(Rgba.White, 0.4f) : BileGreen.Mix(Rgba.White, 0.4f)).WithAlpha(0.75f * Mathf.Min(1f, 4f * p) * Mathf.Min(1f, 5f * near + 0.2f)));
                }
            float since = s.Clip == "Lob" ? s.At : s.Clip == "Hurl" ? s.At - DvHurl : -1f;
            if (since >= 0f && since < 0.3f)  // flung off its lips after a glob, or whoever was in there
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 2.4f, k = since / 0.3f, out_ = 6f + (26f + 16f * TH(i * 5.1f)) * k, r = (1.6f + 1.4f * TH(i * 2.3f)) * (1f - 0.7f * k);
                    Vector3 p = bmdMouth.At(V3(out_, Mathf.Sin(a) * (6f + 9f * k), Mathf.Cos(a) * (6f + 9f * k))) - V3(0f, 0f, 16f * k * k);
                    MsGlow(p.x, p.y, Mathf.Max(1f, p.z), r, r, r, BileGreen.WithAlpha(0.95f - 0.4f * k));
                }
        }

        // --- Under the floor -----------------------------------------------------------------------------------------------------

        /// Underground: the end of it still going in where it dived, its back out of the floor over the ripple, its mouth opening under whoever it's after. (The 3D view.)
        void DrawDevourerUnder(float t)
        {
            var e = FindDevourer(game);
            if (e == null || !MsThings || !DvMoves || !Game.DevourUnder(e) || game.FogHidesEnemy(e))
                return;
            var s = DvMotionOf(e, t);
            float under = e.Devour.BurrowT, rise = Game.BurrowTime - DvOut;
            if (under < DvTail)
                DvThing(e, s, 0, s.Dived, s.DivedFace, s.V, s.Loose, t, 0f);
            else if (under >= rise)
                DvThing(e, s, 0, e.Disp, s.Face, s.V, s.Loose, t, 0f);
            if (under <= 0.15f || under > rise + 0.1f)
                return;
            if (dvSwimV == null)
            {
                dvSwimV = new float[s.V.Length]; dvSwimLoose = new float[s.Loose.Length];
            }
            float at = t;
            s.Round("Swim", ref at);
            s.Clips.Pose(s.Clips["Swim"], at, dvSwimV, dvSwimLoose, out _);
            float down = Mathf.Max(1f - Mathf.SmoothStep(0f, 1f, (under - 0.15f) / 0.3f), Mathf.SmoothStep(0f, 1f, (under - rise + 0.2f) / 0.3f));
            DvThing(e, s, 1, e.Disp, s.Swims, dvSwimV, dvSwimLoose, t, 18f * down);
        }

        void DvThing(Enemy e, DvMotion s, int i, V2 at, float face, float[] v, float[] loose, float t, float sunk)
        {
            if (!MsThingBegin(DvThings + i, at, face, e.Radius / MsUnits, DevourFlesh((int)e.Devour.Stage), 60f))
                return;
            if (BmBoss("Devourer") != null)
            {
                DvPose(e, s, v, loose, t, sunk);
                BmDevourParts(e, t);
            }
            MsThingEnd();
        }

        // --- The floor it breaks, and what it throws ------------------------------------------------------------------------------

        void DvBreaks(DvMotion s, DvBurst b)
        {
            if (s.Bursts.Count > 10)
                s.Bursts.RemoveAt(0);
            s.Bursts.Add(b);
        }

        /// The blows this frame's motion went past, each breaking the floor where it struck.
        void DvStrike(Enemy e, DvMotion s, string was, float wasAt)
        {
            for (int i = s.Bursts.Count - 1; i >= 0; i--)
            {
                var b = s.Bursts[i];
                b.T += s.Dt;
                s.Bursts[i] = b;
                if (b.T > (b.Clip == null ? 0.7f : DvBurstTime))
                    s.Bursts.RemoveAt(i);
            }
            if (was != s.Clip)
                wasAt = Mathf.Max(0f, s.At - s.Dt) - 0.0001f;
            float by = s.At - wasAt;
            if (by <= 0f || by > 0.3f)
                return;
            foreach (var q in DvBlows)
                if (q.Clip == s.Clip && q.At > wasAt && q.At <= s.At)
                    DvBreaks(s, new DvBurst { Clip = q.Burst, At = e.Disp + V2.FromAngle(s.Face) * (q.Ahead * e.Radius / MsUnits), Face = s.Face, Unit = e.Radius / MsUnits, Wide = q.Wide, T = s.At - q.At });
        }

        DvMotion DvBroke(Enemy e) => DvDrawn && e != null && bossMotions.TryGetValue(e.Id, out var had) ? had as DvMotion : null;

        static float DvClosed(DvBurst b) => Mathf.Clamp01((b.T - (DvBurstTime - 0.5f)) / 0.5f);

        /// The holes it went in and out by, and the floor cracked round them (under everyone: DrawDevourerFloor).
        void DvHoles(Enemy e)
        {
            var s = DvBroke(e);
            if (s == null)
                return;
            foreach (var b in s.Bursts)
            {
                if (b.Clip == null)
                    continue;
                float run = TEase(b.T / 0.12f), fade = 1f - DvClosed(b), r = (b.Hole ? 21f : 8f) * b.Unit * run * (0.5f + 0.5f * fade);
                for (int k = 0; k < 9; k++)
                {
                    float a = b.Face + k * MathX.Tau / 9f + 0.5f * TH(k * 3.1f), far = r + b.Wide * (0.5f + 0.7f * TH(k * 5.7f)) * run * b.Unit;
                    V2 mid = b.At + V2.FromAngle(a) * ((r + far) * 0.5f), end = b.At + V2.FromAngle(a + 0.3f * (TH(k * 9.1f) - 0.5f)) * far;
                    Line(b.At, mid, 1.6f * b.Unit, new Rgba(0.07f, 0.04f, 0.02f, 0.92f * fade)); Line(mid, end, 0.8f * b.Unit, new Rgba(0.07f, 0.04f, 0.02f, 0.92f * fade));
                }
                if (b.Hole)
                    Circle(b.At, r * 1.16f, new Rgba(0.33f, 0.24f, 0.13f, 0.9f * fade), 15);
                Circle(b.At, r, new Rgba(0.05f, 0.025f, 0.02f, 0.96f * fade), 15);
            }
        }

        /// What it has thrown up, and what it has thrown: the floor's pieces and the dust, bile on its way over, morsels it has just brought up. (In the air pass: among everyone.)
        void DrawDevourerAir(float t)
        {
            var e = FindDevourer(game);
            var s = DvBroke(e);
            if (s == null)
                return;
            if (coLoose == null || coLoose.Length < s.Loose.Length || coV.Length < s.V.Length)
            {
                coLoose = new float[s.Loose.Length]; coV = new float[s.V.Length];
            }
            for (int i = 0; i < s.Bursts.Count; i++)
            {
                var b = s.Bursts[i];
                if (!MsThingBegin(DvThings + 10 + i, b.At, b.Face, b.Unit, ColChip, 30f))
                    continue;
                CoDust(V3(0f, 0f, 0.6f), b.Wide, b.T / (b.Clip == null ? 0.7f : 0.95f), b.Clip == null ? 9 : 14, i, DvDust);
                if (b.Clip != null && BmBoss("Colossus") != null)  // (its rubble)
                {
                    s.Clips.Pose(s.Clips[b.Clip], Mathf.Min(b.T, s.Clips[b.Clip].Len), coV, coLoose, out _);
                    CoPieces(DvChips, coLoose, coV, 1, DvClosed(b), new Rgba(0.88f, 0.70f, 0.52f));
                    bmTint = Rgba.White;
                }
                MsThingEnd();
            }
            int n = 0;
            foreach (var pt in game.Patches.Values)
                if (pt.Kind == PatchKind.Bile && !pt.Active && DvThrown(e, s, pt.Id, pt.Pos, pt.Age / Mathf.Max(0.01f, pt.Warn), 150f, out V2 at, out float up, out float falls) && MsThingBegin(DvThings + 30 + n++, at, (pt.Pos - e.Disp).Angle, 1f, BileGreen, 26f, 0, 1f, 0f, up))
                {
                    Vector3 way = V3(Mathf.Cos(falls), 0f, Mathf.Sin(falls)), over = V3(-way.z, 0f, way.x);
                    float wob = 0.12f * Mathf.Sin(t * 17f + pt.Id);
                    msGloss = 0.9f;
                    MsBlob(Vector3.zero, way, Vector3.up, over, 13f * (1.15f + wob), 11f * (1f - wob), 11f * (1f - wob), BileGreen);
                    for (int k = 1; k < 6; k++)  // strung out behind it
                    {
                        float r = 7f - 1.1f * k;
                        Vector3 p = way * (-9f - 7.5f * k) + V3(0f, 2.5f * Mathf.Sin(t * 9f + k * 2f), -0.5f * k * k);
                        MsBlob(p.x, p.y, p.z, r, r * 0.85f, r * 0.85f, BileGreen.Mix(new Rgba(0.45f, 0.6f, 0.15f), 0.12f * k));
                    }
                    msGloss = 0f;
                    MsGlow(way.x * 3f, 0f, 5f, 5f, 4f, 4f, new Rgba(0.94f, 1f, 0.7f));
                    MsThingEnd();
                }
            foreach (var m in game.Enemies.Values)  // (the morsels it has just coughed up, on their way to where they land)
                if (m.Type == EnemyType.Morsel && m.SpawnT > 0f && DvThrown(e, s, -m.Id, m.Disp, 1f - m.SpawnT / 0.3f, 46f, out V2 at, out float up, out float falls) && MsThingBegin(DvThings + 60 + n++, at, t * 13f + m.Id, m.Radius / MsUnits, m.Def.Color, 40f, 0, 1f, 0f, up))
                {
                    MsMeat(m, m.Def.Color, t);
                    MsThingEnd();
                }
        }

        static readonly Rgba DvDust = new Rgba(0.40f, 0.23f, 0.20f);
        const int DvChips = 26;  // (devourer_moves.py, CHIPS)

        /// Where something it threw is now, `up` px off the floor, and how steeply it's rising: out of its mouth, over and down onto its mark.
        bool DvThrown(Enemy e, DvMotion s, int id, V2 to, float k, float arc, out V2 at, out float up, out float rises)
        {
            if (!s.Lobs.TryGetValue(id, out var from))
            {
                if (s.Lobs.Count > 40)
                    s.Lobs.Clear();
                float unit = e.Radius / MsUnits;
                V2 lips = e.Disp + V2.FromAngle(s.Face) * (30f * unit);
                s.Lobs[id] = from = V3(lips.X, lips.Y, 50f * unit);
            }
            k = Mathf.Clamp01(k);
            V2 left = new V2(from.x, from.y);
            at = V2.Lerp(left, to, k);
            up = from.z * (1f - k) + 4f * arc * k * (1f - k);
            rises = Mathf.Atan2(-from.z + 4f * arc * (1f - 2f * k), Mathf.Max(1f, (to - left).Length));
            return true;
        }

        /// Whether a bile pool's glob comes over from its mouth (and doesn't just fall there).
        bool DvLobbed => DvDrawn;
    }
}
