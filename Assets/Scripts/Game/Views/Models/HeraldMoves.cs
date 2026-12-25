using UnityEngine;

namespace Arena
{
    /// Where each number of the Storm Herald's poses is (Tools/Blender/herald_moves.py, CHANNELS; BossMoves.cs plays them): places and ways in the figure's frame, turned
    /// by `Whirl` as he spins. What's loose is his robe, on his hips, then his half cape, on his chest. A pose's bits: which hands are closed, and which hold the staff.
    static class HeraldClips
    {
        public const int At = 0, Hip = 3, Chest = 6, Head = 9, Staff = 12, Rod = 15, Right = 18, RightPalm = 21, RightUp = 24, Left = 27, LeftPalm = 30, LeftUp = 33, RightElbow = 36, LeftElbow = 39,
            Orb = 42, Knead = 43, Web = 44, Lit = 45, Sky = 46, Crack = 47, Charge = 48, Whirl = 49;
        public const int RightShut = 1, LeftShut = 2, RightHolds = 4, LeftHolds = 8;

        /// Null when the file isn't there (he's posed in code instead: BmHerald).
        public static BossClips Get() => BossClips.Get("HeraldMoves");
    }

    public partial class ArenaApp
    {
        sealed class HeMotion : BossMotion
        {
            public HeraldTurn Turn, Prior;  // the turn, and the attack before it
            public float Since = 99f;       // seconds since that attack's last strike (99: none)
            public int Wind, Blow;          // the Gale's wind as it last was; which way that is in his frame: 1 to his left, -1 to his right
            public V2 Last;
            public string Arm;              // what his left arm does over the rest of him: "Point" at the Conductor, "Cast" the last stand's volleys
            public float ArmAt, ArmOver, ArmYaw;  // how far into it, how much of it is on, and how far to his left it reaches
        }

        // herald_moves.py's times: when a rod's spot is marked, and how long he takes to let it go; a clap, a ball and a front's own beats
        const float HeMark = 0.4f, HeStroke = 0.8f, HeBeat = 0.5f, HeEyeborn = 1.2f, HeCapeGap = 1.25f;

        /// Whether he plays Blender's moves, in the 3D view.
        static bool HeMoves => BossBlender && HeraldClips.Get() != null && BmModel.Get("StormHerald") != null;

        float HeraldFaces(Enemy e, float t) => HeMoves ? HeMotionOf(e, t).Face : e.Facing;

        /// His motion this frame: worked out the first time it's asked for.
        HeMotion HeMotionOf(Enemy e, float t)
        {
            var s = BossMotionOf<HeMotion>(e, HeraldClips.Get());
            if (!s.Tick(t))
                return s;
            float at = t, face = e.Facing, quick = 10f;
            bool along = false;
            if ((e.Disp - s.Last).LengthSq > 90f * 90f)
                s.Face = s.Aim = face;
            s.Last = e.Disp;
            string was = s.Clip, clip = BossShowClip(e, ref at, ref face) ?? (e.Herald == null || game.IsSpawning(e) ? s.Round("Stand", ref at) : HeClip(e, e.Herald, s, ref at, ref face, ref quick, ref along));
            s.Look(face, quick, along);
            s.Play(clip, at, clip == "Eyeborn" || clip.StartsWith("To") ? 0.06f : clip.StartsWith("Stand") ? 0.32f : clip == "Arcs" && was == "Rods" || clip.StartsWith("Down") || clip.StartsWith("Front") ? 0.24f : 0.16f);
            HeArm(e.Herald, s);
            return s;
        }

        /// How long before an attack's first strike he begins to wind up for it, in the breather.
        static float HeLead(HeraldTurn turn)
        {
            switch (turn)
            {
                case HeraldTurn.Strikes: return 0.36f;
                case HeraldTurn.Rods: case HeraldTurn.RodCage: return HeMark;
                case HeraldTurn.Thunderclap: return 0.5f;
                case HeraldTurn.Crosswind: return 0.55f;
                case HeraldTurn.BallLightning: return 0.6f;
                case HeraldTurn.StormFront: return 0.45f;
                case HeraldTurn.StrikeRain: return 0.25f;
                default: return 0f;
            }
        }

        /// What he's doing, as a clip and how far into it; which way he faces, how quickly he turns there, and whether he goes round with it as it moves.
        string HeClip(Enemy e, HeraldState d, HeMotion s, ref float at, ref float face, ref float quick, ref bool along)
        {
            float tt = d.TurnT, left = Mathf.Max(0f, d.TurnLen - tt), every = Game.HeraldEvery(d.Turn);
            if (d.Turn != s.Turn)
            {
                if (s.Turn != HeraldTurn.Rest)
                    s.Prior = s.Turn;
                s.Turn = d.Turn; s.Shots = 0;
            }
            s.Count(d, (int)d.Turn, false);
            // which way the wind blows him (as he turns under it: not to and fro)
            float blows = Mathf.Sin(s.Face) * d.Wind;
            if (d.Wind == 0)
                s.Blow = 0;
            else if (s.Blow == 0 || d.Wind != s.Wind || Mathf.Abs(blows) > 0.25f)
                s.Blow = blows > 0f ? 1 : -1;
            s.Wind = d.Wind;
            string side = s.Blow > 0 ? "L" : s.Blow < 0 ? "R" : "", idle = "Stand" + side;
            if (d.TransT > 0f)
            {
                at = Game.HeraldTransTime - d.TransT; quick = 4f; s.Since = 99f;
                return d.TransTo == HeraldStage.Gale ? "ToGale" : "ToSupercell";
            }
            string clip;
            if (d.Turn == HeraldTurn.Rest)
            {
                // the breather: the last attack's follow-through, its volley, then the wind-up of the next one
                var next = Game.HeraldTurnBeside(d, 1);
                float pace = Mathf.Max(1f, d.ShotEvery > 0f ? 1f / d.ShotEvery : 1f), shot = s.Shot < 90f ? s.Shot * pace : -1f;
                float lead = left + Game.HeraldFirst * (next == HeraldTurn.Thunderclap || next == HeraldTurn.Crosswind ? 1f / pace : 1f) + (next == HeraldTurn.Crosswind ? Game.RedWarnTime : 0f);
                float into = s.ShotAt(d.ShotIn, d.ShotEvery, tt + d.ShotIn < d.TurnLen, 0.5f, 1f, out bool winding);
                s.Since += s.Dt;
                if (!winding && lead < HeLead(next) && (shot < 0f || shot > 0.28f))
                    return HeAttack(e, d, s, next, 99f, lead, true, 0, side, ref at, ref face, ref quick, ref along) ?? s.Round(idle, ref at);
                if (winding || shot >= 0f && shot < 0.5f)
                {
                    if (winding && d.ShotIn < Game.RedWarnTime)
                        quick = 2f;  // (the lanes are out: they stay where they are)
                    at = into;
                    return "Volley" + side;
                }
                if (shot < 0f && s.Since < 90f && (clip = HeAttack(e, d, s, s.Prior, s.Since, 9f, false, 9, side, ref at, ref face, ref quick, ref along)) != null)
                    return clip;
                return s.Round(idle, ref at);
            }
            // its attacks go by the fight's own clock (ActT), its shots by the countdown to them
            bool begun = tt > Game.HeraldFirst + 0.1f || d.ActT > Game.HeraldFirst + 0.001f;
            if (every <= 0f)
            {
                every = d.ShotEvery; begun = s.Shot < 90f;
                s.Since = s.Shot;
                return HeAttack(e, d, s, d.Turn, s.Shot, d.ShotIn, tt + d.ShotIn < d.TurnLen, s.Shots, side, ref at, ref face, ref quick, ref along) ?? s.Round(idle, ref at);
            }
            s.Since = begun ? Mathf.Clamp(every - d.ActT, 0f, every) : 99f;
            int n = begun ? Mathf.Max(0, Mathf.RoundToInt((tt - s.Since - Game.HeraldFirst) / every)) : 0;  // (which of the turn's strikes that was)
            return HeAttack(e, d, s, d.Turn, s.Since, d.ActT, tt + d.ActT < d.TurnLen, n, side, ref at, ref face, ref quick, ref along) ?? s.Round(idle, ref at);
        }

        /// An attack, `since` seconds after its last strike (99: before the first) and `to` before its next (`more`: if there is one), that one its `n`th; null: nothing to do for it now.
        string HeAttack(Enemy e, HeraldState d, HeMotion s, HeraldTurn turn, float since, float to, bool more, int n, string side, ref float at, ref float face, ref float quick, ref bool along)
        {
            float tt = d.TurnT, every = Game.HeraldEvery(turn), lead = HeLead(turn);
            bool begun = since < 90f, now = d.Turn == turn;
            switch (turn)
            {
                case HeraldTurn.Strikes:
                    return HeRound("Strikes", since, to, more, 1.5f, lead, s, ref at);
                case HeraldTurn.Rods:
                    if (now ? tt < Game.HeraldFirst + every && !(begun && n > 0) : !begun)  // (they fall)
                    {
                        at = HeMark + (now ? tt - Game.HeraldFirst : -to);
                        return at < 0f ? null : "Rods";
                    }
                    at = every * ((now ? n + 1 : 0) % 2) + Mathf.Min(since, every - 0.001f);
                    if (!now)
                        at = s.At;
                    return "Arcs";
                case HeraldTurn.Thunderclap:
                {
                    float len = s.Clips["Clap"].Len, into = now ? s.ShotAt(to, d.ShotEvery, more, 0.9f, len, out bool winding) : HeInto(since, to, more, len, 0.9f, out winding);
                    if (!winding && !begun || !begun && to > lead)
                        return null;
                    at = into;
                    return "Clap";
                }
                case HeraldTurn.Crosswind:
                {
                    float into = now ? s.ShotAt(to, d.ShotEvery, more, 0.3f, HeStroke, out bool winding) : HeInto(since, to, more, HeStroke, 0.3f, out winding);
                    if (!winding && !begun || !begun && to > lead)
                        return null;
                    if (winding && to < Game.RedWarnTime)
                        quick = 2f;
                    at = into + HeStroke * ((n + 1) % 2);
                    if (!now && begun)
                        at = s.At;
                    if (side == "")
                        side = "R";
                    return "Cross" + side;
                }
                case HeraldTurn.BallLightning:
                    return HeRound("Ball" + (side == "" ? "R" : side), since, to, more, 1.9f, lead, s, ref at);
                case HeraldTurn.Downburst:
                    return HeRound("Down" + (side == "" ? "R" : side), since, to, more, 2f, lead, s, ref at);
                case HeraldTurn.StormFront:
                {
                    // turned to where it strikes now, as it crosses the arena
                    int way = now || begun ? d.FrontSide : -d.FrontSide;
                    float struck = (now ? tt : begun ? d.TurnT + 7f : -to + Game.HeraldFirst) - Game.HeraldFirst - Game.HeraldFrontWarn, run = Mathf.Clamp(struck / every, 0f, 13f), x = way > 0 ? game.BossLo.X + 70f + run * 110f : game.BossHi.X - 70f - run * 110f;
                    face = new V2(x - e.Disp.X, 330f).Angle; quick = 5f; along = s.Clip != null && s.Clip.StartsWith("Front");
                    float late = Game.HeraldFrontWarn - every;  // (a column strikes this long after the next is marked)
                    int beat = now && begun ? n - (since >= late ? 1 : 2) : begun ? Mathf.Clamp((int)(struck / every), 0, 13) : 0;  // (its last two strike in the breather)
                    at = !begun ? struck : !now ? struck - beat * every : since >= late ? since - late : since + every - late;
                    if (now && begun && beat < 0)
                        at = struck;
                    if (at < -lead)
                        return s.Round("Stand", ref at);
                    at = MathX.Fmod((at < 0f ? 2f * HeBeat + at : Mathf.Min(at, HeBeat - 0.001f) + HeBeat * (beat & 1)), 2f * HeBeat);
                    return way > 0 ? "FrontL" : "FrontR";
                }
                case HeraldTurn.StrikeRain:
                    if (!begun && to > lead || begun && !more && since > every)
                        return null;
                    at = begun ? every * (n % 2) + Mathf.Min(since, every - 0.001f) : 2f * every - to;
                    return "Rain";
                case HeraldTurn.RodCage:
                {
                    float fall = 0f;
                    foreach (var r in d.Rods)
                        fall = Mathf.Max(fall, r.Fall);
                    if (now && fall > 0f)
                    {
                        at = HeMark + Game.RodFall - fall;
                        return "Cage";
                    }
                    bool again = now && begun && tt + to > Game.HeraldCageTwo && tt < Game.HeraldCageTwo + 0.4f;  // (the next thing is its rods again)
                    if (!begun || again && to < 0.3f)
                    {
                        if (to > lead)
                            return null;
                        at = HeMark - to;
                        return "Cage";
                    }
                    float from = tt - since - Game.HeraldFirst - Game.RodFall;
                    if (now && since < 0.36f && (from < 0.4f || from > Game.HeraldCageTwo - 0.2f && from < Game.HeraldCageTwo + 0.4f))  // (they've just landed: up from that, into it)
                    {
                        at = HeMark + Game.RodFall + since;
                        return "Cage";
                    }
                    if (since > every + 0.1f)
                        return null;
                    at = !now ? s.At : Mathf.Min(since, every - 0.001f) + every * ((n + (tt > Game.HeraldCageTwo ? 0 : 1)) % 2);  // (each cage's first arcs, then its next)
                    return "Shut";
                }
                case HeraldTurn.Eye:
                    if (tt < HeEyeborn)
                    {
                        at = tt; quick = 5f;
                        return "Eyeborn";
                    }
                    if (d.ShotIn < Game.RedWarnTime)
                        quick = 3f;
                    return HeRound("Eye", since, to, true, 2f, 0f, s, ref at);
            }
            return null;
        }

        /// A clip that goes round with an attack's strikes: a strike at 0 and at its end; after the last it plays on to `settled`.
        string HeRound(string clip, float since, float to, bool more, float settled, float lead, HeMotion s, ref float at)
        {
            float len = s.Clips[clip].Len;
            if (since < 90f && (more || since < settled))
                at = Mathf.Min(since, len - 0.001f);
            else if (more && to <= lead)
                at = len - to;
            else
                return null;
            return clip;
        }

        /// BossMotion.ShotAt for an attack that's over, or hasn't begun.
        static float HeInto(float since, float to, bool more, float len, float settled, out bool winding)
        {
            winding = more && to <= len - settled;
            return winding ? len - to - 0.0001f : Mathf.Min(settled, since);
        }

        /// What his left arm does by itself, whatever the rest of him is at: points out the Conductor until the charge goes off, or hurls the last stand's volleys.
        void HeArm(HeraldState d, HeMotion s)
        {
            string want = null;
            if (d != null && d.TransT <= 0f)
            {
                if (d.Turn == HeraldTurn.Eye && d.TurnT > Game.HeraldFirst + 0.06f)
                {
                    want = "Cast";
                    s.ArmAt = s.ShotAt(d.ShotIn, d.ShotEvery, true, 0.3f, 1f, out _);
                }
                else if (d.Turn != HeraldTurn.RodCage && d.CondId != 0 && d.CondT > 0f)
                {
                    want = "Point";
                    s.ArmAt = Game.ConductorTime - d.CondT;
                }
                else if (s.Arm == "Point" && s.ArmOver > 0f && s.ArmAt > Game.ConductorTime - 0.3f && s.ArmAt < s.Clips["Point"].Len - 0.05f && d.Turn != HeraldTurn.RodCage)
                {
                    want = "Point";  // (it has gone off: his fist shut on it)
                    s.ArmAt += s.Dt;
                }
            }
            if (want != null)
                s.Arm = want;
            s.ArmOver = Mathf.MoveTowards(s.ArmOver, want != null ? 1f : 0f, s.Dt / 0.14f);
        }

        // --- Drawn from the moves ------------------------------------------------------------------------------------------------

        static readonly float[] HeRobeAt = { 0f, 0.222f, 0.444f, 0.667f, 1f }, HeCapeAt = { 0f, 0.333f, 0.667f, 1f };  // (how far down each kept row of it hangs: herald_moves.py, `loose`)

        void HeFigure(Enemy e, int stage, Rgba core, int seed, float t)
        {
            var s = HeMotionOf(e, t);
            float[] v = s.V;
            Vector3 hip = s[HeraldClips.Hip], rib = s[HeraldClips.Chest], look = s[HeraldClips.Head];
            bmRoot = BmBone.Root.Turn(Vector3.zero, 0f, v[HeraldClips.Whirl]);
            var hips = bmRoot.Turn(V3(0f, 0f, 24f), hip.x, hip.y, hip.z, s[HeraldClips.At]);
            var chest = hips.Turn(V3(0f, 0f, 26f), rib.x, rib.y, rib.z);
            var head = bmRoot.Turn(Vector3.zero, look.x, look.y, look.z);
            head.O = chest.At(V3(0.4f, 0f, 43f)) - head.Way(V3(0.4f, 0f, 43f));
            MsWalk(e, out _, out float amt, out V2 mv);
            Vector3 trail = bmRoot.Way(V3(-mv.X, -mv.Y, 0f)) * (8f * amt);
            BmHungCloth("robe", s, hips, 1, 0, HeRobeAt, 0f, trail, 0.8f, 0f);
            BmHang("belt", hips);
            BmHang("chest", chest);
            BmHungCloth("cape", s, chest, 1, 4, HeCapeAt, HeCapeGap, trail, 1f, 0.3f);
            BmHang("cloud", chest, 0.5f);

            // the arms, the coils on their shoulders, the staff
            Vector3 mid = bmRoot.At(s[HeraldClips.Staff]), rod = bmRoot.Way(s[HeraldClips.Rod]).normalized, spark = mid + rod * 27.6f, foot = mid - rod * 32f;
            Vector3 tipL = Vector3.zero, tipR = Vector3.zero, palmL = Vector3.zero, palmR = Vector3.zero;
            float over = s.Arm == null ? 0f : Mathf.SmoothStep(0f, 1f, s.ArmOver);
            if (s.Arm == "Point" && e.Herald != null && game.Players.TryGetValue(e.Herald.CondId, out var marked))
            {
                Vector3 to = BmToward(marked.Disp - e.Disp);
                s.ArmYaw = Mathf.Lerp(s.ArmYaw, Mathf.Clamp(Mathf.Atan2(to.y, to.x), -0.7f, 1.7f), over < 0.1f ? 1f : 0.2f);
            }
            else if (s.Arm == "Cast")
                s.ArmYaw = 0f;
            for (int k = -1; k <= 1; k += 2)
            {
                bool own = k > 0 && over > 0f, fist = (s.Bits & (k < 0 ? HeraldClips.RightShut : HeraldClips.LeftShut)) != 0, holds = (s.Bits & (k < 0 ? HeraldClips.RightHolds : HeraldClips.LeftHolds)) != 0;
                int at = k < 0 ? HeraldClips.Right : HeraldClips.Left;
                Vector3 sh = chest.At(V3(0f, k * 14f, 38f)), to = bmRoot.At(s[at]), x = s[at + 3], up = s[at + 6], bend = s[k < 0 ? HeraldClips.RightElbow : HeraldClips.LeftElbow];
                float ball = k < 0 ? 0f : v[HeraldClips.Orb];
                if (own)
                {
                    var c = s.Clips[s.Arm];
                    var aim = BmBone.Root.Turn(Vector3.zero, 0f, s.ArmYaw);
                    to = Vector3.Lerp(to, sh + bmRoot.Way(aim.Way(s.Clips.At(c, s.ArmAt, HeraldClips.Left) - V3(0.6f, 14f, 40.6f))), over);
                    x = Vector3.Lerp(x, aim.Way(s.Clips.At(c, s.ArmAt, HeraldClips.LeftPalm)), over);
                    up = Vector3.Lerp(up, aim.Way(s.Clips.At(c, s.ArmAt, HeraldClips.LeftUp)), over);
                    bend = Vector3.Lerp(bend, aim.Way(s.Clips.At(c, s.ArmAt, HeraldClips.LeftElbow)), over);
                    ball = Mathf.Lerp(ball, s.Clips.At(c, s.ArmAt, HeraldClips.Orb).x, over);
                    if (over > 0.5f)
                    {
                        fist = (c.Bits[Mathf.Clamp((int)(s.ArmAt * 60f), 0, c.Frames - 1)] & HeraldClips.LeftShut) != 0; holds = false;
                    }
                }
                x = bmRoot.Way(x).normalized; up = bmRoot.Way(up).normalized;
                if (fist)  // (the wrist, this side of what the fist is closed on)
                    to -= (to - sh).normalized * 3.2f;
                to = BmSleeve("sleeve", sh, to, bmRoot.Way(bend), out Vector3 end);
                float lift = Mathf.Clamp01((to.z - sh.z + 6f) / 16f);
                var pad = chest.Turn(V3(-2f, k * 9f, 40f), 0f, 0f, k * -0.22f * lift);
                BmHang(k < 0 ? "coilR" : "coilL", pad, 0.6f);
                Vector3 tip = pad.At(V3(-3.4f, k * 22.9f, 64.5f)), palm = to + (fist ? end * 3.2f : x * 4.6f + up * 1.6f);
                if (k < 0) { tipR = tip; palmR = palm; } else { tipL = tip; palmL = palm; }
                if (fist)
                {
                    BmFist("fist", to, end, holds ? rod : x, k, 0.4f);
                    continue;
                }
                var hand = BmBone.Along(to, x, -up);
                BmHang("palm", k > 0 ? hand : hand.Mirror(), 0.4f);
                if (ball > 0.05f)
                    BmHang("spark", BmBone.Along(to + x * 7f + up * 4f, MsRound(seed * 1.3f, 1f, 0f), V3(Mathf.Sin(seed * 2.1f), 0.3f, 1f)), 0.8f, ball * (0.95f + 0.1f * Mathf.Sin(t * 13f)));
            }
            bool wheel = s.Clip == "Rain";
            BmHang("staff", BmBone.Along(mid, Vector3.Cross(wheel ? bmRoot.X : Mathf.Abs(rod.z) > 0.8f ? bmRoot.Y : Vector3.forward, rod), rod), 0.3f);
            BmHang("head", head, 0.6f);
            HeLightning(s, stage, core, seed, t, mid, rod, spark, foot, tipL, tipR, palmL, palmR);
            BmTrail(s, "staff", HeraldClips.Staff, HeraldClips.Rod, 26f, 37f, core, 300f);
        }

        /// The storm in him: over his head from coil to coil, at the staff's head, between his hands, down from the sky and over the floor, as the clip has it.
        void HeLightning(HeMotion s, int stage, Rgba core, int seed, float t, Vector3 mid, Vector3 rod, Vector3 spark, Vector3 foot, Vector3 tipL, Vector3 tipR, Vector3 palmL, Vector3 palmR)
        {
            float web = s.V[HeraldClips.Web], lit = s.V[HeraldClips.Lit], sky = s.V[HeraldClips.Sky], crack = s.V[HeraldClips.Crack], knead = s.V[HeraldClips.Knead], charge = s.V[HeraldClips.Charge];
            bool held = (s.Bits & HeraldClips.RightHolds) != 0, both = held && (s.Bits & HeraldClips.LeftHolds) != 0;
            Vector3 top = (tipL + tipR) * 0.5f + V3(-2f, 0f, 6f + 2f * Mathf.Sin(seed * 1.7f));
            if (Mathf.Sin(t * 5f) > -0.3f || stage >= 2 || web > 0.6f || charge > 0.2f)
            {
                MsArcing(tipL, top, 0.8f, core, seed, 4);
                MsArcing(top, tipR, 0.8f, core, seed + 9, 4);
            }
            for (int i = 0; i < 1 + stage + (lit > 1.5f ? 3 : 0); i++)
                MsArcing(spark, spark + V3(Mathf.Cos(t * 4f + i * 2.3f), Mathf.Sin(t * 4f + i * 2.3f), Mathf.Sin(t * 6.8f + i * 3.9f)) * (8f + 2f * stage), 0.6f, core, seed + i * 5, 3);
            if (!held)  // (let go of, it hangs on his coils' lightning)
            {
                MsArcing(tipR, mid + rod * 10f, 0.7f, core, seed + 21, 5);
                if (s.Clip == "Rain")
                    MsArcing(tipL, mid - rod * 10f, 0.7f, core, seed + 25, 5);
            }
            m3Bias = 5f;
            if (lit > 0.35f)
                HeGlow(spark, 1.6f + 1.15f * lit, core, 1f);
            if (knead > 0.05f)
            {
                Vector3 ball = (palmL + palmR) * 0.5f;
                float r = 2.4f * knead;
                BmHang("spark", BmBone.Along(ball, MsRound(seed * 1.3f, 1f, 0f), V3(Mathf.Sin(seed * 2.1f), 0.3f, 1f)), 0.8f, knead * 0.95f);
                HeGlow(ball, r, core, 0.8f);
                for (int i = 0; i < 2 + (int)(knead * 2f); i++)  // (its own arcs)
                {
                    float a = HHash(seed + i * 3) * MathX.Tau;
                    MsArcing(ball + MsRound(a, r, r * 0.6f * Mathf.Sin(i * 1.9f)), ball + MsRound(a + 1.4f, r * 1.7f, r * Mathf.Sin(i * 2.7f)), 0.7f, core, seed + i * 7, 3);
                }
                if (knead > 1f)
                {
                    MsArcing(tipL, ball, 0.8f, core, seed + 31, 5);
                    MsArcing(tipR, ball, 0.8f, core, seed + 35, 5);
                }
            }
            m3Bias = 0f;
            if (web > 0.05f)
            {
                if (both)  // off the staff's two ends to his coils, and along it as it's thrown over
                {
                    MsArcing(spark, tipR, 0.5f + 0.4f * web, core, seed + 3, 5);
                    MsArcing(foot, tipL, 0.5f + 0.4f * web, core, seed + 4, 5);
                    if (web > 1.7f)
                    {
                        MsArcing(spark, foot, 1.2f, StormWhite, seed + 6, 9);
                        MsArcing(spark, foot, 0.8f, core, seed + 8, 7);
                    }
                }
                else  // from hand to hand, bowed out before him
                {
                    float wide = (palmL - palmR).magnitude;
                    Vector3 bow = (palmL + palmR) * 0.5f + bmRoot.X * (0.24f * wide) + V3(0f, 0f, 2f * Mathf.Sin(seed * 2.3f));
                    for (int i = 0; i < 1 + (int)(web + 0.4f); i++)
                    {
                        MsArcing(palmL, bow, 0.5f + 0.3f * web, i == 1 ? StormWhite : core, seed + i * 11, 5);
                        MsArcing(bow, palmR, 0.5f + 0.3f * web, i == 1 ? StormWhite : core, seed + i * 11 + 5, 5);
                    }
                }
            }
            if (crack > 0.05f)
            {
                bool footDown = foot.z < 9f, headDown = !footDown && spark.z < 21f;
                Vector3 low = footDown ? foot : headDown ? spark : Vector3.zero;
                float near = footDown || headDown ? 0f : 13f;
                low.z = 1f;
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 1.26f + 0.4f + (seed & 3) * 0.2f;
                    MsArcing(low + MsRound(a, near, 0f), low + MsRound(a + 0.2f, near + 7f + 9f * crack, 0f), 0.45f + 0.15f * crack, core, seed + i * 3, 4);
                }
            }
            if (sky > 0.05f)
            {
                HeSkyBolt(spark, 0.7f + 1.1f * sky, StormWhite, seed + 17);
                if (sky > 1f)
                    HeSkyBolt(spark, 1f, core, seed + 27);
            }
            for (int i = 0; i < (int)(charge * 5f + 0.5f); i++)  // crawling over him
            {
                float a = HHash(seed + i) * MathX.Tau, z = 8f + 34f * HHash(seed + i * 9);
                Vector3 on = s[HeraldClips.At];
                MsArcing(on + MsRound(a, 20f, z), on + MsRound(a + 0.9f, 20f, z + 14f * (HHash(seed + i * 2) - 0.3f)), 0.6f, core, seed + i, 4);
            }
        }

        /// A bolt down out of the sky to `to`, forking on its way.
        void HeSkyBolt(Vector3 to, float w, Rgba col, int seed)
        {
            const int Steps = 11;
            Vector3 prev = to + V3((HHash(seed) - 0.5f) * 30f, (HHash(seed * 3) - 0.5f) * 30f, 150f), way = prev - to;
            for (int i = 1; i <= Steps; i++)
            {
                float left = 1f - i / (float)Steps;
                Vector3 p = to + way * left + V3(HHash(seed + i * 3) - 0.5f, HHash(seed + i * 5) - 0.5f, 0f) * (i == Steps ? 0f : 13f);
                MsVein(prev, p, w * (0.75f + 0.25f * left), col);
                if (i % 4 == 2)
                    MsArcing(p, p + V3((HHash(seed + i * 11) - 0.5f) * 44f, (HHash(seed + i * 13) - 0.5f) * 44f, -22f), w * 0.5f, col, seed + i, 3);
                prev = p;
            }
        }

        /// A light `r` across at a place, softer further out.
        void HeGlow(Vector3 at, float r, Rgba col, float bright)
        {
            for (int i = 0; i < 3; i++)
                MsGlow(at.x, at.y, at.z, r * (1f + 0.55f * i), r * (1f + 0.55f * i), r * (1f + 0.55f * i), col.WithAlpha(bright * (i == 0 ? 1f : i == 1 ? 0.35f : 0.16f)));
        }
    }
}
