using UnityEngine;

namespace Arena
{
    /// Where each number of the Eclipse's poses is (Tools/Blender/eclipse_moves.py, CHANNELS; BossMoves.cs plays them). What's loose is its fire: how far four spots
    /// along each strip of it are from their place, toward you (up, when its crown lies flat), out and round: eight flames, four loops that lash out, three that don't.
    static class EclipseClips
    {
        public const int At = 0, Head = 3, Big = 6, Tall = 7, Eyes = 8, Brow = 9, Mouth = 10, Puff = 11, Watch = 12, Lie = 13, Drop = 14, Tilt = 15, Wide = 17, Spin = 18, Turn = 19, Flames = 20, Loops = 21,
            Lash = 22, Glare = 23, Stare = 24, Veil = 25, Moon = 26, Roll = 28, Sink = 29, Burn = 30, Slide = 31, Blade = 32;  // (eight blades of 5: how far round, out, how long, swept, tilted)

        /// Null when the file isn't there (it's posed in code instead: BmEclipse).
        public static BossClips Get() => BossClips.Get("EclipseMoves");
    }

    public partial class ArenaApp
    {
        /// The Eclipse's motion. Its Face is which way its crown is turned.
        sealed class EcMotion : BossMotion
        {
            public EclipseTurn Turn;
            public float Way;            // toward what it's after
            public float Spat = 99f;     // seconds since its last volley of a breather
            public float Burst = 99f;    // since it last flashed
            public float Nova = 99f;     // since its last nova
            public float Swelling, Novas, Breath;  // the fight's countdowns last frame: to the flash, the nova, a breather's volley
            public float Cover = -1f;    // how far its moon has come over its face
            public float Rate, Was;      // how fast its crown goes round; where it was turned last frame
            public Rgba Gaze;            // an echo's colour
            public readonly float[] Lashed = new float[7], Lashing = new float[7];  // each loop: which way it makes for something, and how far it has turned there
        }

        const float EcLead = 0.75f, EcFlash = 3f, EcNova = 1.6f, EcBeams = 1.75f, EcQuarter = MathX.Tau / 4f;  // (eclipse_moves.py: how long its wind-ups are; when it bursts; when its beams burn)

        /// Whether it plays Blender's moves, in the 3D view.
        static bool EcMoves => BossBlender && EclipseClips.Get() != null;

        /// Its motion this frame: worked out the first time it's asked for.
        EcMotion EcMotionOf(Enemy e, float t)
        {
            var s = BossMotionOf<EcMotion>(e, EclipseClips.Get());
            if (!s.Tick(t))
                return s;
            var q = e.Eclipse;
            float at = t, target = 0f, step = 0f, way = s.TurnedTo ?? SgPrey(e, s.Way);
            string clip = BossShowClip(e, ref at, ref target) ?? (q == null || game.IsSpawning(e) ? s.Round("Stand", ref at) : EcClip(e, q, s, ref at, ref target, ref step, ref way));
            if (clip == "Catch" || clip == "Haul")
                s.Way = way;
            else
                s.Way += MathX.WrapPi(way - s.Way) * (1f - Mathf.Exp(-7f * s.Dt));
            if (step > 0f)  // its blades to its streams, its beams or its moon, going round with them
            {
                float face = SgNear(target, s.Face, step);
                s.Look(face, clip.StartsWith("Drop") || clip == "Aim" || clip == "Gape" ? 9f : 16f, Mathf.Abs(MathX.WrapPi(face - s.Aim)) < 0.5f);
            }
            else if (s.TurnedTo.HasValue)  // (turned by hand in a menu: its crown goes round by that too)
            {
                s.Face += s.V[EclipseClips.Spin] * s.Dt + MathX.WrapPi(s.TurnedTo.Value - s.Aim);
                s.Aim = s.TurnedTo.Value;
            }
            else
                s.Look(s.Face + s.V[EclipseClips.Spin] * s.Dt, 9999f, false);
            s.Play(clip, at, clip == "Stand" ? 0.35f : clip == "Shift" || clip == "Nova" ? 0.12f : clip == "Whirl" || clip == "Gloom" || clip == "Haul" || clip == "Beams" ? 0.10f : clip.StartsWith("Frenzy") ? 0.22f : 0.18f);
            float turned = s.Face + s.V[EclipseClips.Turn];
            if (s.Dt > 0f)
                s.Rate += (Mathf.Clamp(MathX.WrapPi(turned - s.Was) / s.Dt, -14f, 14f) - s.Rate) * (1f - Mathf.Exp(-30f * s.Dt));
            s.Was = turned;
            EcLoops(q, s, clip);
            return s;
        }

        /// Which of its loops make for something: one for each flare, two for the moon it hauls round.
        void EcLoops(EclipseState q, EcMotion s, string clip)
        {
            bool haul = clip == "Catch" || clip == "Haul";
            for (int i = 0; i < s.Lashing.Length; i++)
            {
                bool on = q != null && (haul ? i < 2 : i < q.Flares.Count && i < 4);
                if (on)
                {
                    float to = haul ? q.MoonA + (i == 0 ? 0.10f : -0.10f) : q.Flares[i].Ang;
                    s.Lashed[i] = to;
                }
                s.Lashing[i] = Mathf.MoveTowards(s.Lashing[i], on ? 1f : 0f, s.Dt * (on ? 2.6f : 4f));
            }
        }

        /// What it's doing, as a clip and how far into it; what its crown is turned to (`step`: how far apart the ways that look the same are; 0: nothing, it goes round by itself), and which way it's after something.
        string EcClip(Enemy e, EclipseState q, EcMotion s, ref float at, ref float target, ref float step, ref float way)
        {
            bool rest = q.Turn == EclipseTurn.Rest, winding;
            if (q.Turn != s.Turn)
            {
                s.Turn = q.Turn;
                if (!rest)
                    s.Shots = 0;
            }
            s.Count(q.ShotIn, q.ShotEvery, (int)q.Turn, rest);
            s.Spat += s.Dt; s.Burst += s.Dt; s.Nova += s.Dt;
            if (rest && q.ShotEvery > 0f && q.ShotIn > s.Breath + q.ShotEvery * 0.3f)
                s.Spat = 0f;
            if (s.Swelling > 0f && (q.FlashT <= 0f || q.FlashT > s.Swelling + 0.3f))
                s.Burst = 0f;
            if (q.Stage == EclipseStage.Totality && q.NovaT > s.Novas + 3f && s.Novas > 0f)
                s.Nova = 0f;
            s.Breath = rest ? q.ShotIn : 99f; s.Swelling = q.FlashT; s.Novas = q.Stage == EclipseStage.Totality ? q.NovaT : 0f;
            if (q.TransT > 0f)
            {
                s.Burst = s.Spat = s.Shot = 99f;
                at = Mathf.Clamp(Game.EclipseTransTime - q.TransT, 0f, Game.EclipseTransTime);
                return "Shift";
            }
            float tt = q.TurnT, over = q.TurnLen - tt;
            string flash = q.Stage == EclipseStage.LastLight ? "Shove" : "Flash";  // (its moon all over its face by then: it has to tear it off first)
            if (s.Burst < (q.FlashT > 0f ? 0.65f : 1.2f) && !(rest && q.ShotIn < 0.22f && s.Burst > 0.45f))
            {
                at = EcFlash + s.Burst;
                return flash;
            }
            if (q.FlashT > 0f)
            {
                at = Mathf.Max(0f, EcFlash - q.FlashT);
                return flash;
            }
            var turn = q.Turn;
            float next = turn == EclipseTurn.Rest ? over + Game.EclipseFirst : Game.EclipseFirst - tt;  // until a turn's first attack
            if (rest)
            {
                var was = Game.EclipseTurnBeside(q, -1);
                turn = Game.EclipseTurnBeside(q, 1);
                float lead = EcWindUp(turn);
                if (s.Shot < EcFollows(was))  // the last turn's follow-through
                {
                    at = s.Shot;
                    return EcLoop(was);
                }
                if (next > lead)
                {
                    bool fills = q.ShotEvery > 0f && q.ShotIn < 0.30f && q.ShotIn < over;
                    if (fills || s.Spat < 0.42f)
                    {
                        at = fills ? s.Clips["Spit"].Len - q.ShotIn - 0.0001f : s.Spat;
                        return "Spit";
                    }
                    return s.Round("Stand", ref at);
                }
            }
            bool more = rest || tt + q.ShotIn < q.TurnLen;  // (the turn may be over before the next)
            switch (turn)
            {
                case EclipseTurn.Spiral: case EclipseTurn.DarkSpiral: case EclipseTurn.FranticSpiral:  // a blade to every stream
                {
                    bool dark = turn == EclipseTurn.DarkSpiral, mad = turn == EclipseTurn.FranticSpiral;
                    target = q.Arm; step = MathX.Tau / (dark ? 3f : mad ? 5f : 4f);
                    if (next > 0f)
                    {
                        at = EcLead - next;
                        return dark ? "DropDark" : mad ? "DropMad" : "Drop";
                    }
                    at = -next;
                    return s.Round(dark ? "Gloom" : !mad ? "Whirl" : Game.EclipseSpiralTurn(turn, tt) > 0f ? "Frenzy" : "Frenzy2", ref at);
                }
                case EclipseTurn.LunarWake:  // its moon on a rein
                    target = way = q.MoonA; step = MathX.Tau;
                    at = EcLead - next;
                    if (next > 0f)
                        return "Catch";
                    at = -next;
                    return s.Round("Haul", ref at);
                case EclipseTurn.Gravity:
                    target = q.Arm; step = EcQuarter;
                    if (next > 0f)
                    {
                        at = EcLead - next;
                        return "Gape";
                    }
                    at = s.ShotAt(q.ShotIn, q.ShotEvery, more, 0.24f, 0.5f, out winding) + 0.5f * ((s.Shots + 1) % 2);
                    return tt < 3.4f ? "Breathe" : "Cough";
                case EclipseTurn.EchoHerald:
                    if (next > 0f)
                    {
                        at = s.Clips["Call"].Len - next;
                        return "Call";
                    }
                    at = s.ShotAt(q.ShotIn, q.ShotEvery, more, 0.28f, 0.6f, out winding) + 0.6f * ((s.Shots + 1) % 2);
                    return "Call";
                case EclipseTurn.ClosingUmbra:
                    at = EcLead - next;
                    return at < s.Clips["Close"].Len ? "Close" : EcStand(s, Time.time, ref at);
                case EclipseTurn.EchoSingularity:
                    at = EcLead - next;
                    return at < s.Clips["Disk"].Len ? "Disk" : EcStand(s, Time.time, ref at);
                case EclipseTurn.EchoLich:  // its barrels along the beams
                    target = q.SweepOn > 0 ? q.SweepA : way + MathX.Pi / 2f; step = MathX.Pi;
                    at = EcLead - next;
                    if (at < EcBeams)
                        return "Aim";
                    at -= EcBeams;
                    return s.Round("Beams", ref at);
                case EclipseTurn.Totality:
                    if (s.Nova < 1.1f || q.NovaT < EcNova)
                    {
                        at = s.Nova < 1.1f ? EcNova + s.Nova : EcNova - q.NovaT;
                        return "Nova";
                    }
                    break;
                case EclipseTurn.Flash: case EclipseTurn.ShadowNova:
                    return s.Round("Stand", ref at);
            }
            string clip = EcLoop(turn);
            float len = s.Clips[clip].Len;
            if (rest || s.Shots == 0)  // up to its first
            {
                at = len - Mathf.Max(0f, rest ? next : q.ShotIn) - 0.0001f;
                return next <= EcWindUp(turn) ? clip : EcStand(s, Time.time, ref at);
            }
            at = s.ShotAt(q.ShotIn, q.ShotEvery, more, clip == "Lash" ? 1.68f : clip == "Storm" ? 1.45f : 0.42f, len, out winding);
            return clip;
        }

        /// The clip that goes round with a turn's attacks.
        static string EcLoop(EclipseTurn turn)
        {
            switch (turn)
            {
                case EclipseTurn.CoronaRings: return "Shout";
                case EclipseTurn.Flares: return "Lash";
                case EclipseTurn.Crescents: return "Fling";
                case EclipseTurn.EchoColossus: return "Stomp";
                case EclipseTurn.EchoHerald: return "Call";
                case EclipseTurn.SolarStorm: return "Storm";
                case EclipseTurn.Totality: return "Blaze";
                default: return "Stand";
            }
        }

        /// How long before a turn's first attack it winds up.
        static float EcWindUp(EclipseTurn turn)
        {
            switch (turn)
            {
                case EclipseTurn.CoronaRings: return 0.52f;
                case EclipseTurn.Flares: case EclipseTurn.EchoHerald: return 0.32f;
                case EclipseTurn.Crescents: return 0.60f;
                case EclipseTurn.SolarStorm: return 0.20f;
                case EclipseTurn.Flash: case EclipseTurn.ShadowNova: return Game.EclipseFirst;
                default: return EcLead;
            }
        }

        /// How long after a turn's last attack, into the breather, it's still doing it.
        static float EcFollows(EclipseTurn turn)
        {
            switch (turn)
            {
                case EclipseTurn.CoronaRings: case EclipseTurn.Crescents: case EclipseTurn.EchoColossus: return 0.40f;
                case EclipseTurn.EchoHerald: return 0.26f;
                case EclipseTurn.Flares: case EclipseTurn.SolarStorm: return 1.5f;  // (till its lanes are out)
                default: return 0f;
            }
        }

        static string EcStand(EcMotion s, float t, ref float at)
        {
            at = t;
            return s.Round("Stand", ref at);
        }

        // --- Drawn from the moves ------------------------------------------------------------------------------------------------

        EcMotion ecS;             // whose fire is being drawn
        BmBone ecOn;              // on which piece of its crown
        int ecStrip;              // which strip of it
        float ecLong, ecSway;     // how long, how it flickers
        float ecBrow, ecPuff, ecChin;
        System.Func<Vector3, float, Vector3> ecFace, ecFire;

        /// Its face: its chin dropped, its brows up or drawn down and together, its cheeks blown out or sucked in.
        Vector3 EcFaceAt(Vector3 p, float w)
        {
            float side = p.y < 0f ? -1f : 1f, y = p.y * side;
            if (ecBrow != 0f && p.x > 4f)
            {
                float z = (p.z - 7.4f) / 3.6f, k = Mathf.Exp(-z * z) * Mathf.Clamp01((15f - y) / 4f);
                float inner = Mathf.Clamp01(1f - y / 12f);  // (anger: their inner ends the lowest)
                p.z += ecBrow * k * (ecBrow < 0f ? 0.8f + 2.6f * inner : 2.2f); p.x += Mathf.Abs(ecBrow) * k * 1.1f;
            }
            if (ecPuff != 0f)
            {
                float dy = y - 9.6f, dz = p.z + 5.0f, k = Mathf.Exp(-(dy * dy + dz * dz) / 26f) * Mathf.Clamp01(p.x / 5f);
                p.x += ecPuff * k * 4.6f; p.y += side * ecPuff * k * 2.4f;
            }
            p.z -= ecChin * w;
            return ecOn.At(p);
        }

        static float EcFireTall(int strip) => strip < 8 ? 12.5f : 11.5f;

        /// A flame or a loop: as long as it is now, and off by as much as Blender's cloth has it.
        Vector3 EcFireAt(Vector3 p, float w)
        {
            var d = ecS.Loose;
            int cols = ecS.Clips.Columns, rows = ecS.Clips.Rows;
            float u = Mathf.Clamp01(p.y / EcFireTall(ecStrip)), y = u * rows;
            int r = Mathf.Min((int)y, rows - 1);
            y -= r;
            int b = (r * cols + ecStrip) * 3, a = b - cols * 3;
            Vector3 off = V3(d[b], d[b + 1], d[b + 2]) * y;
            if (r > 0)
                off += V3(d[a], d[a + 1], d[a + 2]) * (1f - y);
            return ecOn.At(V3(p.x + off.x, p.y * ecLong + off.y, p.z + off.z + ecSway * u * u));
        }

        /// A blade of its crown, `more` further round.
        BmBone EcBlade(BmBone crown, float round, int i, float far, float more, out float len)
        {
            var V = ecS.V;
            int k = EclipseClips.Blade + i * 5;
            BmBone b = BmOnRim(crown, round + more + i * MathX.Tau / 8f + V[k], far + V[k + 1]).Turn(Vector3.zero, 0f, -V[k + 4], V[k + 3]);
            len = Mathf.Max(0.12f, V[k + 2]);
            b.Y *= len;
            return b;
        }

        /// The golden sun as its motion has it: the face, the hoop of blades and fire round it, and the moon over it.
        void EcFigure(Enemy e, float t)
        {
            var s = EcMotionOf(e, t);
            var q = e.Eclipse;
            var V = s.V;
            if (ecFace == null)
            {
                ecFace = EcFaceAt; ecFire = EcFireAt;
            }
            int stage = EclipseStageOf(e);
            bool shift = q != null && q.TransT > 0f, total = stage >= 5;
            float along = shift ? Mathf.LerpUnclamped(stage, (int)q.TransTo, V[EclipseClips.Slide]) : stage;
            s.Cover = shift || s.Cover < 0f ? along / 5f : Mathf.MoveTowards(s.Cover, along / 5f, s.Dt * 1.2f);
            float cover = Mathf.Clamp(s.Cover, -0.1f, 1f), big = V[EclipseClips.Big], tall = Mathf.Max(0.3f, V[EclipseClips.Tall]), glare = Mathf.Clamp01(V[EclipseClips.Glare]), sink = Mathf.Clamp01(V[EclipseClips.Sink]), veil = V[EclipseClips.Veil], burn = Mathf.Clamp01(V[EclipseClips.Burn]), stare = Mathf.Clamp01(V[EclipseClips.Stare]);
            float moonKick = q != null && stage == 3 && q.MoonFireT > 0f && !shift ? Mathf.Exp(-(Game.EclipseMoonFire - q.MoonFireT) * 7f) : 0f;  // (the Echoes: with each of its moon's shots)
            var gaze = EcGaze(s.Turn);
            if (gaze.A > 0f)
                s.Gaze = gaze;

            // where it is: toward what it's after, and up
            Vector3 ahead = BmToward(V2.FromAngle(s.Way)), left = V3(-ahead.y, ahead.x, 0f), off = s[EclipseClips.At];
            Vector3 c = V3(0f, 0f, 30f + off.z) + ahead * off.x + left * off.y;
            BmBone on = BmFacing(c);
            Rgba skin = stage == 2 ? new Rgba(0.80f, 0.68f, 0.92f) : stage == 3 ? new Rgba(0.96f, 0.82f, 0.74f) : stage == 4 ? new Rgba(1f, 0.70f, 0.52f) : total ? new Rgba(0.86f, 0.32f, 0.26f) : Rgba.White;
            Rgba own = stage == 2 ? UmbraViolet.WithAlpha(0.55f) : stage == 4 ? new Rgba(1f, 0.36f, 0.12f, 0.35f) : total ? TotalityRed.WithAlpha(0.75f) : default(Rgba);
            if (glare > 0.02f)
                own = own.A > 0f ? own.Mix(SunWhite.WithAlpha(0.9f), glare) : SunWhite.WithAlpha(glare);
            bmHot = own;
            BmHang("light", on, 0f, big * (1f + 0.35f * glare + 0.02f * Mathf.Sin(t * 3f)));

            // its crown: a hoop of its own, round its face or flat over the floor, turned the way its streams, its beams or its moon are
            float down = Mathf.Acos(Mathf.Clamp(on.X.z, -1f, 1f)), wide = 23.6f * big * V[EclipseClips.Wide];
            BmBone flat = on.Turn(Vector3.zero, -down), crown = on.Turn(Vector3.zero, V[EclipseClips.Tilt] - V[EclipseClips.Lie] * down, V[EclipseClips.Tilt + 1]);
            crown.O = c + V3(0f, 0f, V[EclipseClips.Drop]);
            float round = EcRing(flat, s.Face + V[EclipseClips.Turn]), slip = MathX.WrapPi(EcRing(flat, s.Face + V[EclipseClips.Turn] + 0.1f) - round) > 0f ? 1f : -1f;  // (which way round that goes on it)
            bmTint = skin;
            BmHang("rim", crown, 0f, big * V[EclipseClips.Wide]);
            ecS = s;
            for (int i = 0; i < 8; i++)
            {
                BmBone b = EcBlade(crown, round, i, wide, 0f, out _);
                b.O.z = Mathf.Max(b.O.z, 2f);
                float shut = Mathf.SmoothStep(0f, 1f, (V[EclipseClips.Blade + i * 5 + 4] - 1.05f) / 0.75f) * (1f - V[EclipseClips.Lie]);  // (folded over its face, or round its moon: broad as a petal)
                b.Z *= 1f + 1.15f * shut;
                BmHang("blade", b, 16f * shut, big);
            }
            float flames = Mathf.Max(0.2f, V[EclipseClips.Flames]), loops = V[EclipseClips.Loops], lash = V[EclipseClips.Lash];
            for (int i = 0; i < 8; i++)
            {
                ecOn = BmOnRim(crown, round + (i + 0.5f) * MathX.Tau / 8f, wide);
                ecOn.X *= big; ecOn.Y *= big; ecOn.Z *= big * (0.8f + 0.2f * flames);
                ecStrip = i; ecLong = flames * (0.94f + 0.14f * Mathf.Sin(t * 7f + i * 1.9f) + 0.08f * Mathf.Sin(t * 12.7f + i * 3.1f)); ecSway = 1.1f * Mathf.Sin(t * 5f + i * 2.3f);
                EcFire("tongue");
            }
            int count = 4 + (stage + 1) / 2;
            for (int i = 0; i < count && i < s.Lashing.Length; i++)  // the loops: thrown out, falling back; lashed at what they make for
            {
                float make = Mathf.SmoothStep(0f, 1f, s.Lashing[i]), a = round + 0.59f + i * 1.571f + (i >= 4 ? 0.8f : 0f);
                if (make > 0f)
                    a += MathX.WrapPi(EcRing(flat, s.Lashed[i]) - a) * make;
                ecOn = BmOnRim(crown, a, wide - 0.6f * big);
                ecOn.X *= big; ecOn.Y *= big; ecOn.Z *= big * (0.9f + 0.15f * Mathf.Sin(t * 1.3f + i)) * (1f + 0.25f * Mathf.Max(0f, lash) * make);
                ecStrip = make > 0.3f ? 8 + i % 4 : 12 + i % 3; ecLong = Mathf.Max(0.12f, loops * (0.9f + 0.2f * Mathf.Sin(t * 0.7f + i * 2.1f)) + lash * make); ecSway = 0.8f * Mathf.Sin(t * 2.2f + i * 1.7f);
                bmHot = make > 0.3f ? own.Mix(SunWhite.WithAlpha(0.8f), 0.55f * make * Mathf.Clamp01(Mathf.Abs(lash))) : own;
                EcFire("loop");
            }
            bmHot = own;
            EcBlur(s, crown, round, wide, slip, skin);

            // its face, turned to what it's after
            float watch = V[EclipseClips.Watch];
            Vector3 near = V3(on.X.x, on.X.y, 0f).normalized;
            BmBone head = on.Turn(Vector3.zero, V[EclipseClips.Head] + 0.24f * watch * Vector3.Dot(ahead, near), V[EclipseClips.Head + 1] + 0.42f * watch * Vector3.Dot(ahead, on.Y), V[EclipseClips.Head + 2]);
            float slim = big / Mathf.Sqrt(tall), eyes = Mathf.Max(0f, V[EclipseClips.Eyes]), mouth = Mathf.Max(0f, V[EclipseClips.Mouth]);
            ecBrow = V[EclipseClips.Brow]; ecPuff = V[EclipseClips.Puff]; ecChin = 3.2f * mouth;
            BmBone skull = head;
            skull.X *= slim; skull.Y *= slim; skull.Z *= big * tall;
            ecOn = skull;
            bool black = sink > 0.92f;  // (inside its moon)
            if (!black && !(cover > 0.97f && veil > -0.05f))
            {
                BmPlace(Vector3.zero, Vector3.right, Vector3.forward);
                bmWarp = ecFace;
                BmDraw(bmM.Part("face", bmLv), 1f, 0f);
                bmWarp = null;
            }
            for (int i = 0; i < (total ? 2 : 1); i++)  // (at Totality again over the moon, burning through it)
            {
                bool through = total && i == 1;
                if (through ? sink > 0.3f && sink < 0.7f : black || cover > 0.97f && veil > -0.05f)
                    continue;
                float x = through ? Mathf.Lerp(24.5f, 8f, sink) : 0f, open = eyes * (through ? 1.25f : 1f);
                BmBone b = head;
                b.O = skull.At(V3(x, 0f, (through ? 2.4f : 3.4f) + 0.5f * ecBrow));
                b.Z *= Mathf.Max(0.06f, open) * tall;
                bmHot = through ? new Rgba(1f, 0.16f + 0.10f * Mathf.Sin(t * 6f) + 0.5f * glare, 0.08f + 0.4f * glare, 0.9f) : stare > 0.02f ? own.Mix(s.Gaze.WithAlpha(0.85f), stare) : own;
                BmHang("eyes", b, through ? 14f : 0.5f, big);
                float purse = 1f - 0.45f * Mathf.Clamp01(ecPuff);
                b.O = skull.At(V3(x, 0f, -9.4f - 1.4f * mouth)); b.Y = head.Y * purse; b.Z = head.Z * (Mathf.Max(0.05f, mouth) * tall);
                if (mouth > 0.06f || through)
                    BmHang("maw", b, through ? 14f : 0.5f, big);
            }

            // its moon: a step further over it each phase, and wherever it shoves it
            float away = 41f * (1f - cover) * (1f - cover * 0.15f), out_ = (veil > 0f ? away * (1f - Mathf.Min(1f, veil)) : away - 30f * veil) - 3f * moonKick;
            burn = Mathf.Max(burn, moonKick);
            Rgba cracks = stare > 0.05f || stage == 3 ? s.Gaze.WithAlpha(0.55f + 0.4f * Mathf.Max(burn, stare)) : stage >= 4 ? new Rgba(1f, 0.30f + 0.3f * burn, 0.15f, 0.75f) : stage == 2 ? UmbraViolet.WithAlpha(0.7f) : default(Rgba);
            bmHot = cracks.A > 0f ? cracks.Mix(SunWhite.WithAlpha(0.95f), 0.45f * burn) : FlareOrange.WithAlpha(0.8f * burn);
            bmTint = total ? new Rgba(1.25f, 0.70f, 0.70f) : Rgba.White;
            BmBone moon = on;
            moon.O = on.At(V3(Mathf.Lerp(24f, 1f, sink), EclipseCoverDir.X * out_ + V[EclipseClips.Moon], -EclipseCoverDir.Y * out_ + V[EclipseClips.Moon + 1]) + V3(0f, Mathf.Sin(t * 0.6f), Mathf.Cos(t * 0.5f)) * (0.8f * (1f - cover) * (1f - sink)));
            BmHang("moon", moon.Turn(Vector3.zero, 0.12f * Mathf.Sin(t * 0.4f), 0.15f * Mathf.Sin(t * 0.3f), t * 0.05f + V[EclipseClips.Roll]), 6f * (1f - sink), Mathf.Lerp(1.16f * (1f + 0.03f * cover), 1.30f * big, sink));
            bmTint = Rgba.White; bmHot = default(Rgba);
            float shown = Mathf.Max(cover * (1f - Mathf.Clamp01(-1.4f * veil)), sink);
            MsDiamond(c, (20f + 2f * sink) * big, stage, shown, glare, t);
            m3Bias = 0f;
            EcEffects(q, s, c, on, crown, round, wide, stage, t);
        }

        /// Where round its crown a way along the floor is.
        float EcRing(BmBone flat, float way)
        {
            Vector3 d = BmToward(V2.FromAngle(way));
            return Mathf.Atan2(Vector3.Dot(d, flat.Z), Vector3.Dot(d, flat.Y));
        }

        void EcFire(string part)
        {
            BmPlace(Vector3.zero, Vector3.right, Vector3.forward);
            bmWarp = ecFire;
            BmDraw(bmM.Part(part, bmLv), 1f, 0f);
            bmWarp = null;
        }

        static Rgba EcGaze(EclipseTurn turn)
        {
            switch (turn)
            {
                case EclipseTurn.EchoColossus: return new Rgba(1f, 0.5f, 0.15f);
                case EclipseTurn.EchoLich: return new Rgba(0.35f, 1f, 0.55f);
                case EclipseTurn.EchoHerald: return new Rgba(0.45f, 0.85f, 1f);
                case EclipseTurn.EchoSingularity: return new Rgba(0.72f, 0.4f, 1f);
                default: return default(Rgba);
            }
        }

        /// The light its blades leave behind them as its crown whips round, the brighter the faster.
        void EcBlur(EcMotion s, BmBone crown, float round, float wide, float slip, Rgba skin)
        {
            float fast = Mathf.Abs(s.Rate);
            if (fast < 1.4f)
                return;
            Rgba lit = SunGold.Mix(SunWhite, 0.4f);
            lit = new Rgba(lit.R * skin.R, lit.G * skin.G, lit.B * skin.B);
            const int Steps = 6;
            float back = -Mathf.Sign(s.Rate) * slip * Mathf.Min(0.62f, fast * 0.12f);
            msPlain = true;
            for (int i = 0; i < 8; i++)
            {
                Vector3 wasIn = Vector3.zero, wasOut = Vector3.zero;
                for (int k = 0; k <= Steps; k++)
                {
                    float f = k / (float)Steps, len;
                    BmBone b = EcBlade(crown, round, i, wide, back * f, out len);
                    if (len < 0.65f)
                        break;
                    Vector3 a = b.At(V3(0f, 17f * (0.30f + 0.55f * f), 0f)), o = b.At(V3(0f, 17f, 0f));
                    if (k > 0)
                    {
                        float hot = Mathf.Clamp01((fast - 1.2f) / 3.5f) * (1f - f + 0.5f / Steps);
                        MsE(wasIn, wasOut); MsE(a, o);
                        MsSheet(lit.WithAlpha(0.42f * hot), 0f, false);
                    }
                    wasIn = a; wasOut = o;
                }
            }
            msPlain = false;
        }

        // --- What goes with its moves --------------------------------------------------------------------------------------------

        static readonly Rgba EcSoul = new Rgba(0.43f, 1f, 0.69f), EcSpark = new Rgba(0.56f, 0.82f, 1f);

        /// What it breathes in and out, its rein, its barrels' mouths, the Herald's sparks, the dust of its stomp, the light it bursts with.
        void EcEffects(EclipseState q, EcMotion s, Vector3 c, BmBone on, BmBone crown, float round, float wide, int stage, float t)
        {
            if (q == null)
                return;
            string clip = s.Clip;
            Vector3 mouth = c + on.X * 17f - on.Z * 9f, floor = V3(c.x, c.y, 1f);
            Rgba warm = stage == 2 ? UmbraViolet.Mix(Rgba.White, 0.25f) : stage >= 5 ? TotalityRed.Mix(Rgba.White, 0.2f) : SunGold.Mix(SunWhite, 0.4f);
            msPlain = true;
            switch (clip)
            {
                case "Spit": case "Cough":  // blown out of its cheeks
                {
                    float gone = clip == "Spit" ? s.At : MathX.Fmod(s.At, 0.5f);
                    EcBreath(mouth, BmToward(V2.FromAngle(s.Way)), gone / 0.32f, warm);
                    break;
                }
                case "Gape": case "Breathe":
                    EcDrawn(mouth, 88f, 20, clip == "Gape" ? Mathf.Clamp01((s.At - 0.45f) / 0.3f) : 1f, 1.25f, warm, t);
                    break;
                case "Close":  // the dark, drawn in with each heave
                    EcDrawn(c, 105f, 16, s.Settled * Mathf.Clamp01((s.At - 1f) / 0.4f), 0.8f, UmbraViolet, t);
                    break;
                case "Disk":
                {
                    float open = Mathf.Clamp01((s.At - 0.75f) / 0.2f) * Mathf.Clamp01((6.2f - s.At) / 0.4f), far = 14f + 10f * s.V[EclipseClips.Wide];
                    if (s.At < 4.25f)
                        EcDrawn(c, 100f, 18, open, 1.1f, s.Gaze.Mix(Rgba.White, 0.3f), t);
                    for (int k = 0; k < 3 && open > 0f; k++)  // the light it swallows, wheeling round it
                    {
                        float a0 = t * 2.2f + k * MathX.Tau / 3f;
                        for (int i = 0; i < 12; i++)
                        {
                            float f = i / 11f, w = 3.6f * (1f - f * 0.8f);
                            Vector3 d = BmOnRim(crown, a0 + f * 2.6f, 1f).O - crown.O;
                            MsE(crown.O + d * (wide + 3f + far * f - w), crown.O + d * (wide + 3f + far * f + w));
                        }
                        MsSheet((k == 0 ? s.Gaze : SunGold).Mix(Rgba.White, 0.25f).WithAlpha(0.55f * open), -2f, false);
                    }
                    break;
                }
                case "Catch": case "Haul":
                    EcRein(q, s, crown, round, wide, t);
                    break;
                case "Aim": case "Beams":
                    EcBarrels(s, c, wide, t);
                    break;
                case "Call":
                    EcSparks(s, crown, round, wide, t);
                    break;
                case "Shout": case "Blaze": case "Stomp":
                {
                    float gone = s.At / 0.34f;  // a shock along the floor, with the ring
                    if (gone < 1f)
                        MsRing(floor + V3(0f, 0f, 2f), Vector3.right, Vector3.up, Mathf.Lerp(wide * 0.9f, clip == "Stomp" ? 88f : 72f, TEase(gone)), 7f * (1f - gone * 0.7f), (clip == "Stomp" ? s.Gaze.Mix(SunWhite, 0.4f) : warm).WithAlpha(0.55f * (1f - gone)));
                    if (clip == "Stomp")
                    {
                        msPlain = false;
                        CoDust(floor, 46f, s.At / 0.62f, 12, (s.Shots * 7) % 40, SandBase.Mix(SandLite, 0.5f));
                        msPlain = true;
                    }
                    break;
                }
                case "Nova":
                    if (s.At < EcNova)
                        EcDrawn(c, 120f, 26, Mathf.Clamp01((s.At - 0.35f) / 0.4f), 1.7f, warm, t);
                    break;
            }
            float burst = s.Nova < 0.7f ? s.Nova / 0.7f : s.Burst < 0.5f ? s.Burst / 0.5f : 1f;
            if (burst < 1f)  // burst open: rays of it, and a ring of light that runs out
            {
                float most = s.Nova < 0.7f ? 1.6f : 1f, k = 1f - burst;
                Rgba lit = s.Nova < 0.7f ? TotalityRed.Mix(SunWhite, 0.65f) : SunWhite;
                MsRing(c - on.X * 6f, on.Y, on.Z, Mathf.Lerp(30f, 120f * most, TEase(burst)), 11f * k, lit.WithAlpha(0.6f * k));
                for (int i = 0; i < 16; i++)
                {
                    float a = round + (i + 0.5f) * MathX.Tau / 16f, len = (46f + 40f * TH(i * 3.7f)) * most * (0.4f + 0.6f * TEase(burst));
                    BmBone d = BmOnRim(on, a, 1f);
                    MsSpike(c + d.Y * 26f - on.X * 5f, c + d.Y * (26f + len) - on.X * 5f, 3.4f * k * most, lit.WithAlpha(0.75f * k), 4);
                }
            }
            msPlain = false;
        }

        /// A thin ring round `c` in the plane of `u` and `v`.
        void MsRing(Vector3 c, Vector3 u, Vector3 v, float r, float w, Rgba col)
        {
            for (int k = 0; k < 4; k++)
                MsBand(c, u, v, r - w * 0.5f, r + w * 0.5f, col, k * MathX.Tau / 4f, MathX.Tau / 4f);
        }

        /// A breath out of its mouth, `k` of its time gone.
        void EcBreath(Vector3 mouth, Vector3 way, float k, Rgba lit)
        {
            if (k >= 1f)
                return;
            for (int i = 0; i < 9; i++)
            {
                float f = (i + 1f) / 9f, far = (6f + 46f * f) * TEase(k), g = (1.4f + 5.5f * f) * (0.5f + 0.7f * k);
                Vector3 p = mouth + (way + V3(-way.y, way.x, 0f) * (0.55f * (TH(i * 2.3f) - 0.5f))) * far;
                p.z = Mathf.Lerp(mouth.z, 5f, f * TEase(k)) + 3f * (TH(i * 5.1f) - 0.5f);
                MsGlow(p.x, p.y, p.z, g, g, g, lit.WithAlpha(0.32f * (1f - k)));
            }
        }

        /// Motes of light drawn in to `to` from all round, over the floor and up into it: `on` how much of them, `quick` a second.
        void EcDrawn(Vector3 to, float far, int n, float on, float quick, Rgba lit, float t)
        {
            if (on <= 0.02f)
                return;
            for (int i = 0; i < n; i++)
            {
                float at = t * quick + TH(i * 1.7f), k = MathX.Fmod(at, 1f), a = TH(i * 3.3f + Mathf.Floor(at) * 1.9f) * MathX.Tau;
                for (int j = 0; j < 5; j++)
                    ecLine[j] = EcMote(to, far, a, Mathf.Max(0f, k - 0.035f * j));
                float bright = on * Mathf.Clamp01(k * 4f);
                EcRibbon(5, 0.75f + 0.65f * k, 0f, lit.WithAlpha(0.45f * bright), 0f);
                EcRibbon(3, 0.35f + 0.35f * k, 0f, lit.Mix(Rgba.White, 0.6f).WithAlpha(0.9f * bright), 0.5f);
            }
        }

        static Vector3 EcMote(Vector3 to, float far, float a, float k)
        {
            float r = far * (1f - k * k), round = a + 1.5f * k * k;
            return new Vector3(to.x + Mathf.Cos(round) * r, to.y + Mathf.Sin(round) * r, Mathf.Lerp(4f, to.z, k * k * k));
        }

        /// The rein of fire from its longest blade to the moon on the floor, whipping behind it as it's hauled round.
        void EcRein(EclipseState q, EcMotion s, BmBone crown, float round, float wide, float t)
        {
            float on = s.Clip == "Haul" ? 1f : Mathf.Clamp01((s.At - 0.36f) / 0.14f);  // (thrown as the crown comes round)
            if (on <= 0f || q.MoonD <= 0f)
                return;
            BmBone blade = EcBlade(crown, round, 0, wide, 0f, out _);
            float unit = mU, moon = Game.MoonRadius / unit;
            Vector3 way = BmToward(V2.FromAngle(q.MoonA)), side = BmToward(V2.FromAngle(q.MoonA + MathX.Pi / 2f)), from = blade.At(V3(1.5f, 16f, 0f)), at = way * (q.MoonD / unit) + V3(0f, 0f, 2f), to = Vector3.Lerp(from, at - way * moon, on);
            const int Links = 19;
            for (int k = 0; k < 2; k++)  // two strands of it, twined
            {
                for (int i = 0; i <= Links; i++)
                {
                    float u = i / (float)Links, slack = Mathf.Sin(u * MathX.Pi), twine = u * 21f - t * 9f + k * MathX.Pi;
                    Vector3 p = Vector3.Lerp(from, to, u) + side * (slack * (-7f * on + 1.6f * Mathf.Sin(u * 16f - t * 22f)) + 2f * Mathf.Cos(twine) * Mathf.Min(1f, 4f * slack));
                    p.z = Mathf.Max(1.6f, p.z - 4f * slack + (1.2f * Mathf.Sin(u * 13f - t * 17f) + 1.6f * Mathf.Sin(twine)) * slack);
                    ecLine[i] = p;
                }
                EcRibbon(Links + 1, 2.5f, 1.9f, FlareOrange.Mix(TotalityRed, 0.45f), k);
                EcRibbon(Links + 1, 1.25f, 0.8f, SunGold.Mix(SunWhite, 0.25f), k + 0.6f);
            }
            if (on < 1f)
                return;
            for (int i = 0; i <= Links; i++)  // round the moon's near side: what it holds it by
            {
                float a = 1.35f * (2f * i / Links - 1f);
                ecLine[i] = at + (way * -Mathf.Cos(a) + side * Mathf.Sin(a)) * (moon + 1.6f + 0.6f * Mathf.Sin(i * 1.9f - t * 14f));
            }
            EcRibbon(Links + 1, 0.5f, 0.5f, FlareOrange.Mix(TotalityRed, 0.45f), 0f, 2.3f);
            EcRibbon(Links + 1, 0.2f, 0.2f, SunGold.Mix(SunWhite, 0.25f), 0.6f, 1.1f);
        }

        static readonly Vector3[] ecLine = new Vector3[24];

        /// A ribbon of light along ecLine's first `n` places, seen flat on: `w0` to each side at its start, `w1` at its end, `mid` more at its middle.
        void EcRibbon(int n, float w0, float w1, Rgba col, float bias, float mid = 0f)
        {
            Vector3 eye = V3(Vector3.Dot(MsTurn(Vector3.right), msEye), Vector3.Dot(MsTurn(Vector3.up), msEye), Vector3.Dot(MsTurn(Vector3.forward), msEye));
            for (int i = 0; i < n; i++)
            {
                float u = i / (n - 1f);
                Vector3 d = ecLine[Mathf.Min(n - 1, i + 1)] - ecLine[Mathf.Max(0, i - 1)], w = Vector3.Cross(d, eye).normalized * (Mathf.Lerp(w0, w1, u) + mid * Mathf.Sin(u * MathX.Pi));
                MsE(ecLine[i] - w, ecLine[i] + w);
                if (i % 9 == 8 && i < n - 1)
                {
                    MsSheet(col, bias, false);
                    MsE(ecLine[i] - w, ecLine[i] + w);
                }
            }
            MsSheet(col, bias, false);
        }

        /// The 3D view: how far from the Eclipse's middle its beams come down to the floor, while its moves draw them (0: they don't).
        float EcPourDown(Enemy e) => Mathf.Abs(Time.time - ecPoured) < 0.1f ? (EcPour - 3f) * e.Radius / MsUnits : 0f;

        const float EcPour = 98f;
        float ecPoured = -1f;

        /// The Lich's beams' mouths: light between each pair of blades, gathering, then poured out down to the floor.
        void EcBarrels(EcMotion s, Vector3 c, float wide, float t)
        {
            bool fires = s.Clip == "Beams";
            if (fires)
                ecPoured = Time.time;
            float on = fires ? 1f : Mathf.Clamp01((s.At - 0.80f) / 0.9f);
            if (on <= 0f)
                return;
            Rgba core = new Rgba(0.79f, 1f, 0.89f);
            float high = c.z - 11f, throb = 1f + 0.14f * Mathf.Sin(t * 47f);
            for (int k = 0; k < 2; k++)
            {
                Vector3 d = BmToward(V2.FromAngle(s.Face + k * MathX.Pi)), flat = V3(-d.y, d.x, 0f);
                Vector3 root = d * (wide * 0.95f) + V3(c.x, c.y, high), over = d * 62f + V3(0f, 0f, high - 2f), low = d * 74f + V3(0f, 0f, 1.5f), end = d * EcPour + V3(0f, 0f, 1.5f);
                Vector3 mouth = d * (wide + 14f) + V3(c.x, c.y, high);
                float g = 5.2f * on * throb;
                MsGlow(mouth.x, mouth.y, mouth.z, g, g, g, EcSoul.WithAlpha(0.45f)); MsGlow(mouth.x, mouth.y, mouth.z, g * 0.5f, g * 0.5f, g * 0.5f, core);
                if (!fires)
                {
                    for (int i = 0; i < 6; i++)  // (drawn in along the barrel)
                    {
                        float p = MathX.Fmod(t * 2.6f + TH(i * 2.9f + k), 1f);
                        Vector3 m = mouth + (d * 20f + flat * (14f * (TH(i * 4.1f) - 0.5f)) + V3(0f, 0f, 9f * TH(i * 6.3f))) * (1f - p);
                        MsGlow(m.x, m.y, m.z, 1.1f * on, 1.1f * on, 1.1f * on, core.WithAlpha(p));
                    }
                    continue;
                }
                for (int j = 0; j < 2; j++)
                {
                    for (int i = 0; i <= 9; i++)
                    {
                        float f = i / 9f, h = 1f - f, w = Mathf.Lerp((j == 0 ? 5.4f : 2.4f) * throb, j == 0 ? 7.2f : 2.2f, f);
                        Vector3 p = root * (h * h * h) + over * (3f * f * h * h) + low * (3f * f * f * h) + end * (f * f * f);
                        MsE(p - flat * w, p + flat * w);
                    }
                    MsSheet((j == 0 ? EcSoul : core).WithAlpha(j == 0 ? 0.38f : 0.95f), 2f + j, false);
                }
            }
        }

        /// The Herald's lightning: from tip to tip of the blades it stabs up, and off them into the sky.
        void EcSparks(EcMotion s, BmBone crown, float round, float wide, float t)
        {
            float into = MathX.Fmod(s.At, 0.6f), hot = 1f - into / 0.30f;
            int half = s.At < 0.6f ? 0 : 1, flick = (int)(t * 26f);
            for (int i = half; i < 8; i += 2)
            {
                Vector3 tip = EcBlade(crown, round, i, wide, 0f, out _).At(V3(0f, 16.5f, 0f)), next = EcBlade(crown, round, (i + 2) % 8, wide, 0f, out _).At(V3(0f, 16.5f, 0f));
                if (hot > 0f || TH(flick * 1.3f + i) > 0.72f)
                    EcBolt(tip, next, 5, Mathf.Max(0.35f, hot), flick + i);
                if (hot > 0.45f)
                {
                    EcBolt(tip, tip + (tip - crown.O).normalized * 16f + V3(0f, 0f, 46f), 6, (hot - 0.45f) / 0.55f, flick + i + 40);
                    MsGlow(tip.x, tip.y, tip.z, 4f * hot, 4f * hot, 4f * hot, EcSpark.WithAlpha(0.5f));
                }
            }
        }

        void EcBolt(Vector3 a, Vector3 b, int bends, float hot, int seed)
        {
            float loose = (b - a).magnitude * 0.13f;
            for (int i = 0; i <= bends; i++)
            {
                ecLine[i] = Vector3.Lerp(a, b, i / (float)bends);
                if (i > 0 && i < bends)
                    ecLine[i] += V3(TH(seed * 1.7f + i * 3.1f) - 0.5f, TH(seed * 2.3f + i * 4.7f) - 0.5f, TH(seed * 3.9f + i * 5.3f) - 0.5f) * (2f * loose);
            }
            EcRibbon(bends + 1, 1.8f * hot, 1.8f * hot, EcSpark.WithAlpha(0.45f), 1f);
            EcRibbon(bends + 1, 0.65f * hot, 0.65f * hot, Rgba.White, 1.6f);
        }
    }
}
