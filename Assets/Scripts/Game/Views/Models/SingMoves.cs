using UnityEngine;

namespace Arena
{
    /// Where each number of the Singularity's poses is (Tools/Blender/singularity_moves.py, CHANNELS; BossMoves.cs plays them), from its middle. What's
    /// loose is its disc: each spot of it, from the hole's rim out.
    static class SingClips
    {
        public const int At = 0, Big = 3, Pull = 4, Lobes = 7, Boil = 8, Lens = 9, Flare = 10, White = 11, Spin = 12, On = 13, Go = 16, Arm = 17, Rock = 71;  // (six arms of 9: its middle, out, along; ten rocks of 3: how far out, off their plane, how much of it)

        /// Null when the file isn't there (it's posed in code instead: BmSingularity).
        public static BossClips Get() => BossClips.Get("SingularityMoves");
    }

    public partial class ArenaApp
    {
        /// The Singularity's motion.
        sealed class SgMotion : BossMotion
        {
            public SingTurn Turn;
            public float New = 99f;       // seconds since its last change of phase
            public float Broke = 99f;     // since the last cage of this turn was broken
            public float Whirl;           // how far round its disc is
            public readonly float[] Rocks = new float[10];  // and each rock
            public float Upright = 1f;    // how much it stands to the camera, not on the floor
        }

        const float SgSnap = 0.5f, SgTear = 0.45f, SgSling = 0.8f, SgBoil = 0.6f, SgPour = 86f, SgThird = MathX.Tau / 3f;  // (singularity_moves.py: the cages shut, the shards go; one of a clip's two throws, or jolts; how far out its lasers reach the floor)
        static readonly float[] SgArmHalf = { 14.3f, 14.3f, 20.3f, 19.3f, 21.2f, 19.3f };  // (half of each arm's length)
        static readonly string[] SgArms = { "arc0", "arc1", "arc2", "arc3", "arc4", "arc5" }, SgDisc = { "disc0", "disc1", "disc2" };
        static readonly Rgba[][] SgFire =  // (the disc's colours from the hole out, once it burns: singularity.py's own are the first phase's)
        {
            null,
            new[] { new Rgba(1f, 0.84f, 0.50f), new Rgba(1f, 0.50f, 0.14f), new Rgba(0.72f, 0.20f, 0.08f) },
            new[] { new Rgba(1f, 0.70f, 0.58f), new Rgba(1f, 0.24f, 0.28f), new Rgba(0.56f, 0.05f, 0.20f) },
        };

        /// Whether it plays Blender's moves, in the 3D view.
        static bool SgMoves => BossBlender && SingClips.Get() != null;

        /// Whether it has just been drawn so: the light it throws on the floor (SgWave, its lasers' feet) is only for that figure, not the top-down look.
        bool SgDrawn => Mathf.Abs(Time.time - sgDrawn) < 0.1f;
        float sgDrawn = -9f;

        float SingFacing(Enemy e, float t) => SgMoves ? SgMotionOf(e, t).Face : e.Facing;

        /// Its motion this frame: worked out the first time it's asked for.
        SgMotion SgMotionOf(Enemy e, float t)
        {
            var s = BossMotionOf<SgMotion>(e, SingClips.Get());
            if (!s.Tick(t))
                return s;
            float at = t, face = 0f, quick = 4f;
            bool along = false;
            string clip = BossShowClip(e, ref at, ref face) ?? (e.Sing == null || game.IsSpawning(e) ? s.Round("Stand", ref at) : SgClip(e, e.Sing, s, ref at, ref face, ref quick, ref along));
            s.Look(face, quick, along);
            s.Play(clip, at, clip == "Stand" ? 0.35f : clip == "Reborn" || clip == "Sprung" ? 0.05f : clip == "Beam" || clip == "BeamTwo" ? 0.08f : 0.14f);
            bool floor = clip == "Open" || clip == "Haul" || clip.StartsWith("Aim") || clip.StartsWith("Beam") || clip == "Sling" || clip == "Tear" || clip == "Husk" || clip == "Throes";
            s.Upright = Mathf.MoveTowards(s.Upright, floor ? 0f : 1f, s.Dt * 4f);
            s.Whirl = MathX.Fmod(s.Whirl + s.V[SingClips.Spin] * s.Dt, MathX.Tau);
            for (int i = 0; i < s.Rocks.Length; i++)  // (the nearer the faster)
                s.Rocks[i] = MathX.Fmod(s.Rocks[i] + s.V[SingClips.Go] * (0.37f + 3.7f / SingRockFar[i]) * Mathf.Pow(Mathf.Clamp(SingRockFar[i] / s.V[SingClips.Rock + i * 3], 0.5f, 2.8f), 1.5f) * s.Dt, MathX.Tau);
            return s;
        }

        /// The way nearest the one it faces, of those `step` apart that look the same.
        static float SgNear(float face, float now, float step) => face + Mathf.Round(MathX.WrapPi(now - face) / step) * step;

        /// What it's doing, as a clip and how far into it; which way it faces, how quickly it turns there, and whether it goes round with it.
        string SgClip(Enemy e, SingState q, SgMotion s, ref float at, ref float face, ref float quick, ref bool along)
        {
            bool rest = q.Turn == SingTurn.Rest;
            bool begins = q.Turn != s.Turn;
            if (begins)
            {
                s.Turn = q.Turn;
                if (!rest)
                {
                    s.Shots = 0;
                    s.Broke = 99f;
                }
            }
            s.Count(q.ShotIn, q.ShotEvery, (int)q.Turn, rest);
            if (begins && q.Turn == SingTurn.Slingshot && q.TurnT < SgSling)  // (its first throw is the turn's start)
            {
                s.Shots = 1;
                s.Shot = Mathf.Max(0f, q.ShotEvery - q.ShotIn);
            }
            s.New += s.Dt;
            s.Broke += s.Dt;
            if (q.TransT > 0f)
            {
                s.New = 0f;
                at = Mathf.Clamp(Game.SingTransTime - q.TransT, 0f, Game.SingTransTime);
                return "FallIn";
            }
            float tt = q.TurnT;
            if (s.New < (q.Turn == SingTurn.Cage ? 0.45f : 0.2f))
            {
                at = s.New;
                return "Reborn";
            }
            var turn = q.Turn;
            bool more = !rest && tt + q.ShotIn < q.TurnLen;  // (the turn may be over before the next)
            if (rest)  // the breather: the last turn's follow-through, then the wind-up of the next one
            {
                var was = Game.SingTurnBeside(q, -1);
                var next = Game.SingTurnBeside(q, 1);
                float left = q.TurnLen - tt;
                if (was == SingTurn.Split && tt < 0.8f && left > SgSnap)
                {
                    at = tt;
                    return "Mend";
                }
                if (was == SingTurn.Cage && (s.Broke < 0.9f || s.Broke > 90f && tt < 0.9f) && left > SgSnap)
                {
                    at = Mathf.Min(s.Broke, tt);
                    return "Sprung";
                }
                if (next == SingTurn.Cage && left < SgSnap)
                {
                    at = SgSnap - left;
                    return "Seize";
                }
                if (next == SingTurn.Split && left < SgTear)
                {
                    at = SgTear - left; quick = 12f;
                    return "Tear";
                }
                if (s.Shot < (was == SingTurn.Collapse ? 0.45f : was == SingTurn.Slingshot ? 0.34f : was == SingTurn.Hawking ? 0.26f : 0f))
                    turn = was;
                else if (next == SingTurn.Collapse || next == SingTurn.Slingshot || next == SingTurn.Hawking || next == SingTurn.Lasers)
                {
                    turn = next; more = true; tt = -left;
                    s.Shots = 0;
                }
                else
                    return s.Round("Stand", ref at);
            }
            bool winding;
            switch (turn)
            {
                case SingTurn.Pull:  // its three pairs of arms between the spiral's streams, going round with them
                    face = SgNear(q.Arm, s.Face, SgThird); quick = 10f; along = tt > 0.4f && Mathf.Abs(MathX.WrapPi(face - s.Aim)) < 0.7f;
                    if (tt < 0.8f)
                    {
                        at = tt;
                        return "Open";
                    }
                    at = tt - 0.8f;
                    return s.Round("Haul", ref at);
                case SingTurn.Collapse:
                    at = s.ShotAt(q.ShotIn, q.ShotEvery, more, 0.45f, s.Clips["Collapse"].Len, out winding);
                    face = s.Shots * MathX.Pi / 3f; quick = 9f;
                    return s.Shots == 0 && !winding ? SgStand(s, Time.time, ref at) : "Collapse";
                case SingTurn.Lasers:
                case SingTurn.TwinLasers:
                {
                    bool two = turn == SingTurn.TwinLasers;
                    float warn = two ? 0f : Game.LaserWarnAt, fire = two ? Game.TwinLaserWarn : Game.LaserOnAt;
                    if (tt < warn)
                    {
                        at = s.ShotAt(q.ShotIn, q.ShotEvery, more, 0.24f, s.Clips["Spit"].Len, out winding);
                        return s.Shots == 0 && !winding ? SgStand(s, Time.time, ref at) : "Spit";
                    }
                    face = SgNear(laserAngle, s.Face, two ? MathX.Pi : SgThird); quick = 14f;
                    if (tt < fire)
                    {
                        at = (tt - warn) / (fire - warn) * 0.8f;
                        return two ? "AimTwo" : "Aim";
                    }
                    at = tt - fire; along = Mathf.Abs(MathX.WrapPi(face - s.Aim)) < 0.3f;
                    return s.Round(two ? "BeamTwo" : "Beam", ref at);
                }
                case SingTurn.Cage:
                    if (game.Cages.Count == 0 && tt > 0.4f)  // (broken open)
                    {
                        if (s.Broke > 90f)
                            s.Broke = 0f;
                        at = s.Broke;
                        return s.Broke < 0.9f ? "Sprung" : SgStand(s, Time.time, ref at);
                    }
                    at = SgSnap + tt;
                    if (at < s.Clips["Seize"].Len)
                        return "Seize";
                    at -= s.Clips["Seize"].Len;
                    return s.Round("Grip", ref at);
                case SingTurn.Slingshot:
                {
                    float into = s.ShotAt(q.ShotIn, q.ShotEvery, more, 0.34f, SgSling, out winding);
                    if (s.Shots == 0 && !winding)
                        return SgStand(s, Time.time, ref at);
                    face = SgPrey(e, s.Face); quick = 6f;
                    at = into + SgSling * ((s.Shots + 1) % 2);
                    return "Sling";
                }
                case SingTurn.Hawking:
                {
                    float into = s.ShotAt(q.ShotIn, q.ShotEvery, more, 0.26f, SgBoil, out winding);
                    if (s.Shots == 0 && !winding)
                        return SgStand(s, Time.time, ref at);
                    at = into + SgBoil * ((s.Shots + 1) % 2);
                    return "Boil";
                }
                case SingTurn.WhiteHole:
                    at = Mathf.Min(tt, s.Clips["White"].Len);
                    return "White";
                case SingTurn.Split:  // each pair of arms by its shard, going round with them
                    face = SgNear(tt * Game.ShardSpin, s.Face, SgThird); quick = 12f; along = true;
                    at = SgTear + tt;
                    if (at < s.Clips["Tear"].Len)
                        return "Tear";
                    at -= s.Clips["Tear"].Len;
                    return s.Round("Husk", ref at);
                case SingTurn.Last:
                    face = SgNear(q.Arm, s.Face, SgThird); quick = 10f; along = Mathf.Abs(MathX.WrapPi(face - s.Aim)) < 0.7f;
                    at = s.ShotAt(q.ShotIn, q.ShotEvery, true, 0.85f, s.Clips["Throes"].Len, out winding);
                    return "Throes";
            }
            return s.Round("Stand", ref at);
        }

        static string SgStand(SgMotion s, float t, ref float at)
        {
            at = t;
            return s.Round("Stand", ref at);
        }

        /// Toward whoever is nearest it.
        float SgPrey(Enemy e, float now)
        {
            float best = float.MaxValue;
            foreach (var p in game.Players.Values)
            {
                float d = p.Disp.DistanceSq(e.Disp);
                if (!p.Downed && d < best)
                {
                    best = d;
                    now = (p.Disp - e.Disp).Angle;
                }
            }
            return now;
        }

        // --- Drawn from the moves ------------------------------------------------------------------------------------------------

        SgMotion sgS;          // whose disc and hole are being drawn
        BmBone sgFig, sgOn;    // its frame, from its middle at rest; the camera's
        Vector3 sgC;           // its middle now
        float sgBig, sgRound, sgT;
        System.Func<Vector3, float, Vector3> sgHole, sgDisc;

        /// The hole and the light round it, pulled about: stretched one way, into three, boiling.
        Vector3 SgHoleAt(Vector3 p, float w)
        {
            Vector3 d = sgOn.Way(p) * sgBig;
            float far = Mathf.Max(0.01f, d.magnitude), lobes = sgS.V[SingClips.Lobes], boil = sgS.V[SingClips.Boil], k = 1f;
            Vector3 n = d / far, pull = sgFig.Way(sgS[SingClips.Pull]);
            float by = pull.magnitude;
            if (lobes > 0.01f)
            {
                float flat = n.x * n.x + n.y * n.y, three = 0.5f + 0.5f * Mathf.Cos(3f * Mathf.Atan2(n.y, n.x));
                k += lobes * (0.95f * flat * three * three - 0.22f);
            }
            if (boil > 0.01f)
                k += 0.028f * boil * (Mathf.Sin(n.x * 7f + sgT * 17f) + Mathf.Sin(n.y * 8f - sgT * 13f) + Mathf.Sin(n.z * 9f + sgT * 19f));
            d *= k;
            if (by > 0.01f)
            {
                pull /= by;
                Vector3 on = pull * Vector3.Dot(d, pull);
                d = on * (1f + by) + (d - on) * (1f - 0.35f * by);
            }
            return sgC + d;
        }

        /// A spot of the disc, `u` from its inner edge out to its rim, `a` round it, off its middle.
        Vector3 SgSpot(float u, float a)
        {
            int cols = sgS.Clips.Columns, rows = sgS.Clips.Rows;
            float x = MathX.Fmod(a, MathX.Tau) / MathX.Tau * cols, y = Mathf.Clamp01(u) * (rows - 1);
            int c = Mathf.Min((int)x, cols - 1), r = Mathf.Min((int)y, rows - 2);
            x -= c; y -= r;
            var d = sgS.Loose;
            int c1 = (c + 1) % cols, i = (r * cols + c) * 3, j = (r * cols + c1) * 3, k = i + cols * 3, l = j + cols * 3;
            float ax = (1f - x) * (1f - y), bx = x * (1f - y), cx = (1f - x) * y, dx = x * y;
            return V3(d[i] * ax + d[j] * bx + d[k] * cx + d[l] * dx, d[i + 1] * ax + d[j + 1] * bx + d[k + 1] * cx + d[l + 1] * dx, d[i + 2] * ax + d[j + 2] * bx + d[k + 2] * cx + d[l + 2] * dx);
        }

        Vector3 SgDiscAt(Vector3 p, float w)
        {
            Vector3 v = sgC + sgFig.Way(SgSpot((Mathf.Sqrt(p.x * p.x + p.y * p.y) - 20.6f) / 20.4f, Mathf.Atan2(p.y, p.x) + sgRound));
            v.z = Mathf.Max(0.8f, v.z);
            return v;
        }

        void SgWarped(string group, System.Func<Vector3, float, Vector3> warp, float bias)
        {
            BmPlace(Vector3.zero, Vector3.right, Vector3.forward);
            bmWarp = warp;
            BmDraw(bmM.Part(group, bmLv), 1f, bias);
            bmWarp = null;
        }

        /// The black sun as its motion has it: the hole and its ring, its disc as Blender's cloth, its six arms, its rocks and the light it throws.
        void SgFigure(Enemy e, float t)
        {
            var s = SgMotionOf(e, t);
            var q = e.Sing;
            var V = s.V;
            if (sgHole == null)
            {
                sgHole = SgHoleAt; sgDisc = SgDiscAt;
            }
            int heat = SingHeat(e);
            bool shift = q != null && q.TransT > 0f;
            sgS = s; sgT = t; sgDrawn = Time.time;
            // on the floor it stands as it was animated; drifting it keeps its side to the camera, however that is tilted
            Vector3 mid = V3(0f, 0f, 27f);
            MsScreen(mid, out _, out _, out Vector3 see);
            float tip = (0.6981f - Mathf.Asin(Mathf.Clamp(see.z, -1f, 1f))) * TEase(s.Upright);
            Vector3 east = V3(mDir.X, mSide.X, 0f);
            sgFig = new BmBone { O = mid, X = SgTurn(Vector3.right, east, tip), Y = SgTurn(Vector3.up, east, tip), Z = SgTurn(Vector3.forward, east, tip) };
            Vector3 c = sgC = sgFig.At(s[SingClips.At]);
            var on = sgOn = BmFacing(c);
            float big = V[SingClips.Big], lens = V[SingClips.Lens], flare = Mathf.Clamp01(V[SingClips.Flare]), white = Mathf.Clamp01(V[SingClips.White]), tight = 1f;
            if (s.Clip == "Grip")  // (the tighter the cages, the tighter its fist)
            {
                float r = 0f;
                foreach (var cage in game.Cages.Values)
                    r = Mathf.Max(r, cage.Radius);
                tight = 1f - 0.16f * Mathf.Clamp01(1f - r / Game.CageStartRadius);
                big *= tight * tight;
            }
            if (s.Clip == "Beam" || s.Clip == "BeamTwo")  // (its orbs still leave it: a kick each)
            {
                float kick = q != null && q.ShotEvery > 0f ? Mathf.Exp(-s.Shot * 9f) : 0f;
                big *= 1f + 0.09f * kick; flare = Mathf.Max(flare, 0.8f * kick);
            }
            Rgba hue = heat == 0 ? new Rgba(0.86f, 0.36f, 1f) : heat == 1 ? new Rgba(1f, 0.62f, 0.20f) : new Rgba(1f, 0.20f, 0.26f), bright = Rgba.White.Mix(SingHot, 0.5f);
            float dye = heat == 0 ? 0.12f : 0.72f;

            sgBig = big;
            bool plain = s[SingClips.Pull].sqrMagnitude < 1e-4f && V[SingClips.Lobes] < 0.01f && V[SingClips.Boil] < 0.01f;
            if (white > 0.02f)
                MsGlow(c.x, c.y, c.z, 19f * big, 19f * big, 19f * big, white < 0.5f ? new Rgba(0.01f, 0f, 0.03f).Mix(hue, white * 2f) : hue.Mix(Rgba.White, white * 2f - 1f));  // (it heats through before it turns)
            else if (plain)
                BmHang("hole", on, 0f, big);
            else
                SgWarped("hole", sgHole, 0f);
            bmHot = hue.Mix(bright, flare).WithAlpha(Mathf.Max(dye * 0.8f, flare));
            sgBig = big * (1f + 0.03f * flare);
            if (plain)
                BmHang("ring", on, 1f, sgBig);
            else
                SgWarped("ring", sgHole, 1f);
            bmHot = hue.Mix(bright, flare * 0.35f).WithAlpha(Mathf.Max(dye * 0.8f, flare * 0.7f));
            if (lens > 0.3f)
                BmHang("lens", on.Turn(Vector3.zero, 0f, 0f, 0.6f * (0.20f + 0.18f * Mathf.Sin(t * 0.25f))), 0f, big * (0.35f + 0.65f * lens));

            for (int i = 0; i < 8; i++)  // the disc, an eighth at a time: brightest where it comes at you
            {
                float a = sgRound = s.Whirl + i * MathX.Tau / 8f;
                Vector3 m = sgFig.Way(SgSpot(0.5f, a)), way = (sgFig.Way(SgSpot(0.5f, a + 0.2f) - SgSpot(0.5f, a - 0.2f))).normalized;
                float coming = 0.5f + 0.5f * Vector3.Dot(way, on.X), l = Mathf.Clamp01(flare * 0.6f + 0.34f * coming * coming);
                for (int k = 0; k < 3; k++)
                {
                    float lit = l * (1f - 0.24f * k);  // (its rim keeps its colour longest)
                    bmHot = (heat == 0 ? hue : SgFire[heat][k]).Mix(bright, lit).WithAlpha(Mathf.Max(heat == 0 ? 0.05f : 0.78f, lit * 0.7f));
                    SgWarped(SgDisc[k], sgDisc, Vector3.Dot(m, on.X) > 0f ? 2f : -2f);
                }
            }

            bmHot = hue.Mix(bright, flare * 0.6f).WithAlpha(Mathf.Max(dye, flare * 0.6f));
            bmTint = heat == 0 ? Rgba.White : heat == 1 ? new Rgba(1.15f, 0.92f, 0.78f) : new Rgba(1.10f, 0.66f, 0.66f);
            for (int i = 0; i < 6; i++)
            {
                int k = SingClips.Arm + i * 9;
                Vector3 z = sgFig.Way(s[k + 6]).normalized, y = sgFig.Way(s[k + 3]);
                y = (y - z * Vector3.Dot(y, z)).normalized;
                Vector3 o = c + sgFig.Way(s[k]) * tight;
                o.z += Mathf.Max(0f, 2.5f - (o.z - Mathf.Abs(z.z) * SgArmHalf[i]));  // (no end of it through the floor)
                BmHang(SgArms[i], new BmBone { O = o, X = Vector3.Cross(y, z), Y = y, Z = z });
            }
            Vector3 pole = sgFig.Way(s[SingClips.On]).normalized, side = Vector3.right;
            side = (side - pole * pole.x).normalized;
            Vector3 ahead = Vector3.Cross(pole, side);
            for (int i = 0; i < 10; i++)
            {
                int k = SingClips.Rock + i * 3;
                float a = SingRockAt[i] + s.Rocks[i], far = V[k], size = SingRockBig[i] * V[k + 2];
                if (size < 0.2f)
                    continue;
                Vector3 d = side * Mathf.Cos(a) + ahead * Mathf.Sin(a);
                var at = new BmBone { O = c + d * far + pole * (V[k + 1] + SingRockNear[i]), X = pole, Y = d, Z = ahead * Mathf.Cos(a) - side * Mathf.Sin(a) };
                at.O.z = Mathf.Max(at.O.z, 2f + size);
                string which = SingRockBig[i] > 4.5f ? "rock0" : SingRockBig[i] > 3f ? "rock1" : "rock2";
                BmHang(which, at.Turn(Vector3.zero, t * (0.5f + 0.07f * i) + i, 0.4f * i, t * 0.3f), 0f, size / (which == "rock0" ? 5.4f : which == "rock1" ? 4f : 2.3f));
                BmHang("tail", at, -0.5f, size * Mathf.Clamp(0.6f + 0.4f * Mathf.Abs(V[SingClips.Go]), 0.6f, 2f));
            }

            if (heat == 2 && !shift)  // torn: a streamer pulled off the disc's rim
                for (int k = 0; k < 20; k++)
                {
                    Vector3 p = c + sgFig.Way(SgSpot(1f, t * 1.3f + k * 0.085f)) * (0.94f + k * 0.028f);
                    float g = 2.3f - k * 0.1f;
                    MsGlow(p.x, p.y, Mathf.Max(1f, p.z), g, g, g, SingRed.Mix(Rgba.White, 0.4f - 0.02f * k).WithAlpha(0.6f - k * 0.025f));
                }
            SgSweep(s, hue.Mix(bright, 0.45f));
            if (s.Clip == "Boil")
                SgRadiation(big, bright, t);
            else if (s.Clip.StartsWith("Beam") || s.Clip.StartsWith("Aim"))
                SgMuzzles(s, big, t);
            else if (s.Clip == "Tear" || s.Clip == "Mend")
                SgGobs(e, s, hue.Mix(bright, 0.4f));
        }

        static Vector3 SgTurn(Vector3 v, Vector3 axis, float a) =>
            v * Mathf.Cos(a) + Vector3.Cross(axis, v) * Mathf.Sin(a) + axis * (Vector3.Dot(axis, v) * (1f - Mathf.Cos(a)));

        /// The light the ends of its arms leave where they are flung: from the clip's last tenth of a second, the brighter the faster.
        void SgSweep(SgMotion s, Rgba lit)
        {
            if (s.Clip != "Sling" && s.Clip != "Collapse" && s.Clip != "White" && s.Clip != "Throes" && s.Clip != "Seize")
                return;
            const int Steps = 9;
            const float Step = 0.011f;
            var clip = s.Clips[s.Clip];
            msPlain = true;
            for (int i = 0; i < 6; i++)
            {
                Vector3 wasIn = Vector3.zero, wasOut = Vector3.zero;
                for (int k = 0; k <= Steps; k++)
                {
                    float at = s.At - k * Step;
                    if (at < 0f && !clip.Loops)
                        break;
                    int n = SingClips.Arm + i * 9;
                    Vector3 o = s.Clips.At(clip, at, n), way = s.Clips.At(clip, at, n + 6), a = sgC + sgFig.Way(o + way * (SgArmHalf[i] * 0.45f)), b = sgC + sgFig.Way(o + way * (SgArmHalf[i] + 2f));
                    a.z = Mathf.Max(1.5f, a.z); b.z = Mathf.Max(1.5f, b.z);
                    if (k > 0)
                    {
                        float hot = Mathf.Clamp01(((b - wasOut).magnitude / Step - 240f) / 520f) * (1f - (k - 0.5f) / Steps);
                        if (hot > 0.03f)
                        {
                            MsE(wasIn, wasOut); MsE(a, b);
                            MsSheet(lit.WithAlpha(0.6f * hot), 0f, false);
                        }
                    }
                    wasIn = a; wasOut = b;
                }
            }
            msPlain = false;
        }

        /// Its radiation: sparks off its edge.
        void SgRadiation(float big, Rgba bright, float t)
        {
            for (int k = 0; k < 16; k++)
            {
                float p = MathX.Fmod(t * 1.7f + QRnd(k), 1f), a = QRnd(k + 7) * MathX.Tau + Mathf.Floor(t * 1.7f + QRnd(k)) * 2.4f, g = 1.5f * (1f - p);
                Vector3 m = BmOnRim(sgOn, a, 19f * big + 24f * p, 4f).O;
                MsGlow(m.x, m.y, Mathf.Max(1f, m.z), g, g, g, bright.WithAlpha(1f - 0.7f * p));
            }
        }

        /// On the floor under it, with each ring of its radiation: a ring of light that runs out over the black, at the horizon's edge as they leave there.
        void SgWave(Enemy e, V2 pos)
        {
            var q = e.Sing;
            if (!SgDrawn || q == null || q.Turn != SingTurn.Hawking || q.TransT > 0f || q.ShotEvery <= 0f || q.TurnT + q.ShotIn >= q.TurnLen)
                return;
            float gone = 1f - q.ShotIn / Mathf.Min(0.24f, q.ShotEvery * 0.6f), core = 30f;
            if (gone <= 0f || q.Horizon < core)
                return;
            Rgba lit = SgFire[2][1].Mix(SingHot, 0.55f);
            float r = Mathf.Lerp(core, q.Horizon, gone), wide = 3f + 5f * gone;
            Arc(pos, r - wide * 1.4f, wide * 2f, SgFire[2][1].WithAlpha(0.30f * gone), 64);
            Arc(pos, r, wide, lit.Mix(Rgba.White, 0.4f * gone).WithAlpha(0.35f + 0.6f * gone), 64);
        }

        /// The lasers' mouths: light between each pair of arms, gathering, then pouring out over the disc and down to the floor.
        void SgMuzzles(SgMotion s, float big, float t)
        {
            bool two = s.Clip.EndsWith("Two"), fires = s.Clip.StartsWith("Beam");
            float on = fires ? 1f : Mathf.Clamp01((s.At - 0.46f) / 0.34f);
            if (on <= 0f)
                return;
            Rgba red = new Rgba(1f, 0.2f, 0.25f), core = new Rgba(1f, 0.88f, 0.86f);
            for (int k = 0; k < (two ? 2 : 3); k++)
            {
                float a = k * MathX.Tau / (two ? 2f : 3f) + (fires ? MathX.WrapPi(s.Face - laserAngle) : 0f);  // (the arena's y runs down)
                Vector3 d = V3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                Vector3 root = sgC + d * (18f * big) + V3(0f, 0f, 3f), over = V3(d.x * 48f, d.y * 48f, sgC.z + 9f), low = V3(d.x * 54f, d.y * 54f, 1.5f), end = V3(d.x * SgPour, d.y * SgPour, 1.5f), flat = V3(-d.y, d.x, 0f);
                float throb = 1f + 0.12f * Mathf.Sin(t * 47f + k * 2f);
                MsGlow(root.x, root.y, root.z, 5f * on * throb, 5f * on * throb, 5f * on * throb, red.WithAlpha(0.45f));
                MsGlow(root.x, root.y, root.z, 2.6f * on * throb, 2.6f * on * throb, 2.6f * on * throb, core);
                if (!fires)
                    continue;
                msPlain = true;
                for (int j = 0; j < 2; j++)
                {
                    for (int i = 0; i <= 9; i++)  // out over the disc, and down past its rim to the floor
                    {
                        float f = i / 9f, g = 1f - f;
                        Vector3 p = root * (g * g * g) + over * (3f * f * g * g) + low * (3f * f * f * g) + end * (f * f * f), way = (over - root) * (g * g) + (low - over) * (2f * f * g) + (end - low) * (f * f), w = Vector3.Cross(way, sgOn.X).normalized;
                        w = (Vector3.Dot(w, flat) < 0f ? -w : w).normalized * g + flat * f;  // (seen square on where it leaves it, flat on the floor at the end)
                        w = w.normalized * Mathf.Lerp((j == 0 ? 4.2f : 1.9f) * throb, j == 0 ? 2.9f : 0.75f, f);
                        MsE(p - w, p + w);
                    }
                    MsSheet((j == 0 ? red : core).WithAlpha(0.92f), 3f + j, false);
                }
                msPlain = false;
            }
        }

        /// What it's torn into, on its way out to where the shards are, or back.
        void SgGobs(Enemy e, SgMotion s, Rgba lit)
        {
            float k = s.Clip == "Tear" ? (s.At - SgTear) / 0.3f : 1f - s.At / 0.2f;
            if (k <= 0f || k >= 1f)
                return;
            float far = Mathf.Lerp(24f, Game.ShardOrbit / mU, k * (2f - k)), size = Mathf.Lerp(0.42f, 0.46f, k);
            bmHot = lit.WithAlpha(0.9f);
            for (int i = 0; i < 3; i++)
            {
                Vector3 d = V3(Mathf.Cos(i * SgThird), Mathf.Sin(i * SgThird), 0f);
                var on = BmFacing(sgC + d * far);
                BmHang("hole", on, 0f, size); BmHang("ring", on, 1f, size);
                for (int j = 1; j < 7; j++)  // a tail of it
                {
                    Vector3 p = sgC + d * (far - j * 5f * (1f - 0.5f * k));
                    float g = 6f - j * 0.8f;
                    MsGlow(p.x, p.y, p.z, g, g, g, new Rgba(0.02f, 0f, 0.05f));
                }
            }
        }
    }
}
