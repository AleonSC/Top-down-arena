using UnityEngine;

namespace Arena
{
    /// The Singularity and the Eclipse made in Blender (Docs/BlenderModels.md; Tools/Blender/singularity.py, eclipse.py) in the 3D view, in
    /// place of the figures built in code (MsSingularity, MsEclipse, SculptedOmens.cs). Both hang facing you: x toward you, y to the right of
    /// the screen, z up it.
    public partial class ArenaApp
    {
        /// A frame at `c` that faces you.
        BmBone BmFacing(Vector3 c)
        {
            MsScreen(c, out Vector3 right, out Vector3 up, out Vector3 to);
            return new BmBone { O = c, X = to, Y = right, Z = up };
        }

        /// A piece on the rim of what faces you, `a` round it (0 right, a quarter turn up), `r` out: y outward, z the way round.
        static BmBone BmOnRim(BmBone on, float a, float r, float x = 0f)
        {
            Vector3 d = on.Y * Mathf.Cos(a) + on.Z * Mathf.Sin(a);
            return new BmBone { O = on.O + d * r + on.X * x, X = on.X, Y = d, Z = on.Z * Mathf.Cos(a) - on.Y * Mathf.Sin(a) };
        }

        // The Singularity's rocks: where round it, how far out, how big, how near you, which
        static readonly float[] SingRockAt = { 0.75f, 1.95f, 2.72f, 3.95f, 4.95f, 5.70f, 6.15f, 3.40f, 1.35f, 4.45f }, SingRockFar = { 38f, 40f, 35f, 39f, 33f, 38f, 45f, 46f, 45f, 45f },
            SingRockBig = { 4.4f, 3.2f, 5.2f, 4f, 3.4f, 5.6f, 2.4f, 2.2f, 2.4f, 2f }, SingRockNear = { 5f, -6f, 8f, 4f, 12f, 6f, -3f, -4f, 2f, 5f };

        // What's left of its cage (singularity.py, ARCS): how far round its hoop each piece's middle is, and how far out; the first three are of one hoop
        static readonly float[] SingArcAt = { 0.79f, 1.71f, 3.925f, 3.25f, 0f, 5.35f }, SingArcFar = { 32.5f, 32.5f, 32.5f, 38.5f, 38.5f, 38.5f };

        /// The black sun, the disc burning round it, what's left of its cage and the rocks it holds, as Blender animated them (SingMoves.cs); without
        /// those moves, all of it turning, faster as it pulls.
        bool BmSingularity(Enemy e, float t)
        {
            if (BmBoss("Singularity") == null)
                return false;
            if (SgMoves)
            {
                SgFigure(e, t);
                return true;
            }
            var s = e.Sing;
            int heat = SingHeat(e);
            bool shift = s != null && s.TransT > 0f, last = s != null && !shift && s.Stage == SingStage.LastStand;
            float tt = s != null ? s.TurnT : 0f;

            // how big the hole, the disc, the cage and the rocks' orbits; how fast they turn; the cage's tumble; the disc's tilt; its flare
            float hole = 1f + 0.015f * Mathf.Sin(t * 2.1f), disc = heat == 1 ? 1.12f : 1f, cage = 1f, orbit = 1f, spin = 0.7f, whirl = 0.35f, tumble = 0f, tilt = 0.30f + 0.08f * Mathf.Sin(t * 0.6f), flare = 0f, white = 0f, shake = 0f, fall = 0f, rate = 9f;
            if (shift)  // it falls in on itself, then bursts out as the next
            {
                float k = Mathf.Clamp01(1f - s.TransT / 2f), g = k < 0.7f ? TEase(k / 0.7f) : 1f - TEase((k - 0.7f) / 0.3f);
                hole = 1f - 0.45f * g; disc = 1.1f - 0.5f * g; cage = 1.1f - 0.42f * g; orbit = 1.15f - 0.62f * g; spin = 2f + 5f * k; whirl = 1.5f + 4f * k; tumble = 1f; flare = 0.3f + 0.7f * k; shake = 0.4f + 0.8f * k; rate = 30f;
            }
            else
                switch (e.Phase)
                {
                    case Game.SingPull:  // everything drawn in
                        spin = 2.4f; whirl = 1.2f; cage = 0.93f; orbit = 0.92f; fall = 1f; disc *= 0.95f; hole = 1.05f + 0.03f * Mathf.Sin(t * 9f); break;
                    case Game.SingCollapse:  // a beat with each ring
                    {
                        float a = 0.5f + 0.5f * BmStrike(tt - 0.3f, 0.9f, 0.10f);
                        hole = 0.88f + 0.20f * a; cage = 0.84f + 0.26f * a; orbit = 0.86f + 0.22f * a; disc *= 0.88f + 0.20f * a; flare = 0.6f * a; spin = 1.4f; rate = 34f; break;
                    }
                    case Game.SingLaserWarn:  // the cage whirls up
                        spin = 1.6f; whirl = 4f; tumble = 0.7f; hole = 0.94f; flare = 0.4f + 0.3f * Mathf.Sin(t * 26f); shake = 0.3f; break;
                    case Game.SingLasers:
                        spin = 1.6f; whirl = 5f; tumble = 1f; cage = 1.06f; flare = 0.5f + 0.15f * Mathf.Sin(t * 31f); break;
                    case Game.SingCage:  // shut round it
                        whirl = -1.4f; cage = 0.86f; orbit = 0.95f; tumble = 0.35f; spin = 1f; break;
                    case Game.SingSlingshot:  // an orb flung with each kick of the disc
                    {
                        float a = 0.5f + 0.5f * BmStrike(tt, 0.8f, 0.12f);
                        spin = 2.6f; disc *= 0.93f + 0.16f * a; tilt = 0.18f + 0.34f * a; whirl = 1f; flare = 0.35f * a; rate = 30f; break;
                    }
                    case Game.SingHawking:  // boiling at its edge
                        hole = 1.06f + 0.035f * Mathf.Sin(t * 11f); flare = 0.45f + 0.2f * Mathf.Sin(t * 13f); spin = 1.5f; shake = 0.25f; break;
                    case Game.SingWhiteHole:  // drawn tight, then all of it thrown out, white
                    {
                        float k = tt < 1f ? tt : 0f, o = tt >= 1f && tt < 2.5f ? 1f : tt >= 2.5f ? Mathf.Clamp01(1f - (tt - 2.5f) / 0.8f) : 0f;
                        hole = 1f - 0.25f * k + 0.15f * o; disc *= 1f - 0.25f * k + 0.30f * o; cage = 1f - 0.18f * k + 0.24f * o; orbit = 1f - 0.2f * k + 0.45f * o; white = tt < 1f ? 0.5f * k * (0.5f + 0.5f * Mathf.Sin(t * 30f)) : 0.95f * o; flare = Mathf.Max(k, o); spin = 1f - 4f * o; whirl = -2f * o; shake = 0.6f * k; rate = 26f; break;
                    }
                    case Game.SingSplit:  // torn into its shards: a cinder in a shut cage
                        hole = 0.52f; disc *= 0.60f; cage = 0.66f; orbit = 0.72f; whirl = 2.2f; tumble = 0.5f; spin = 1.2f; break;
                    case Game.SingLast:  // tearing itself apart
                        spin = 3.4f; whirl = 3f; tumble = 1f; cage = 1.10f + 0.05f * Mathf.Sin(t * 5f); orbit = 1.05f; fall = 1f; hole = 1.06f + 0.05f * Mathf.Sin(t * 8f); flare = 0.5f + 0.3f * Mathf.Sin(t * 9f); shake = 0.7f; disc *= 1.06f; break;
                }
            BmEaseFor(e.Id * 4, t, rate);
            Vector3 v0 = BmEase(0, V3(hole, disc, cage)), v1 = BmEase(1, V3(orbit, spin, whirl)), v2 = BmEase(2, V3(tumble, tilt, flare)), v3 = BmEase(3, V3(white, shake, fall));
            hole = v0.x; disc = v0.y; cage = v0.z; orbit = v1.x; tumble = v2.x; tilt = v2.y; flare = Mathf.Clamp01(v2.z); white = v3.x; shake = v3.y; fall = v3.z;
            if (bmFlowDt > 0f && bmFlowDt < 0.4f)
                bmFlow.V[9] += V3(v1.y, v1.z, 0.35f + 0.25f * v1.y) * bmFlowDt;  // (how far round the disc, the cage and the rocks are)
            float round = bmFlow.V[9].x, turned = bmFlow.V[9].y, went = bmFlow.V[9].z;

            Vector3 c = V3(Mathf.Sin(t * 53f) * shake, Mathf.Cos(t * 47f) * shake, 27f + Mathf.Sin(t * 1.3f) * 1.4f);
            BmBone on = BmFacing(c), plane = on.Turn(Vector3.zero, tilt, 0f, 0.20f + 0.18f * Mathf.Sin(t * 0.25f));
            Rgba hue = heat == 0 ? new Rgba(0.86f, 0.36f, 1f) : heat == 1 ? new Rgba(1f, 0.62f, 0.20f) : new Rgba(1f, 0.20f, 0.26f), bright = Rgba.White.Mix(SingHot, 0.5f);
            float dye = heat == 0 ? 0.12f : 0.72f;

            if (white > 0.02f)
                MsGlow(c.x, c.y, c.z, 19f * hole, 19f * hole, 19f * hole, new Rgba(0.01f, 0f, 0.03f).Mix(Rgba.White, white));
            else
                BmHang("hole", on, 0f, hole);
            bmHot = hue.Mix(bright, flare).WithAlpha(Mathf.Max(dye * 0.8f, flare));
            BmHang("ring", on, 1f, hole * (1f + 0.03f * flare));
            BmHang("lens", on.Turn(Vector3.zero, 0f, 0f, 0.6f * (0.20f + 0.18f * Mathf.Sin(t * 0.25f))), 0f, hole * (0.4f + 0.6f * disc));
            float size = disc * (0.35f + 0.65f * hole);
            for (int i = 0; i < 8; i++)  // the disc, an eighth at a time: brightest where it comes at you
            {
                float a = round + i * MathX.Tau / 8f, near = Mathf.Cos(a), coming = 0.5f - 0.5f * Mathf.Sin(a);
                float l = Mathf.Clamp01(flare * 0.7f + 0.42f * coming * coming);
                bmHot = hue.Mix(bright, l).WithAlpha(Mathf.Max(dye, l * 0.8f));
                foreach (string part in SgDisc)
                    BmHang(part, plane.Turn(Vector3.zero, 0f, a), near > 0f ? 2f : -2f, size * (heat == 2 ? 1f + 0.05f * Mathf.Sin(i * 2.4f + t * 3f) : 1f));
            }
            bmHot = hue.Mix(bright, flare * 0.6f).WithAlpha(Mathf.Max(dye, flare * 0.6f));
            bmTint = heat == 0 ? Rgba.White : heat == 1 ? new Rgba(1.15f, 0.92f, 0.78f) : new Rgba(1.10f, 0.66f, 0.66f);
            float rock = Mathf.Sin(t * 2.3f) * tumble, roll = Mathf.Cos(t * 1.9f) * tumble;  // (the cage, rocking as it whirls)
            BmBone near0 = on.Turn(Vector3.zero, 0.55f + 0.75f * rock, 0.6f * roll).Turn(Vector3.zero, 0f, 0f, 0.25f + turned), near1 = on.Turn(Vector3.zero, -0.80f - 0.55f * roll, 0.7f * rock).Turn(Vector3.zero, 0f, 0f, -0.50f - turned * 0.8f);
            for (int i = 0; i < 6; i++)
            {
                float k = cage * (i > 2 && last ? 1.08f : 1f);
                BmHang(SgArms[i], BmOnRim(i < 3 ? near0 : near1, SingArcAt[i], SingArcFar[i] * k), 0f, k);
            }
            for (int i = 0; i < 10; i++)  // the rocks: round it, or down into it one after another
            {
                float down = fall > 0.02f ? MathX.Fmod(went * 0.55f + i * 0.373f, 1f) * fall : 0f, a = SingRockAt[i] + went * (0.7f + 7f / SingRockFar[i]) + 2.6f * down * down, far = Mathf.Lerp(SingRockFar[i] * (1f + 0.35f * fall), 15f, down * down) * orbit, big = SingRockBig[i] * (1f - 0.75f * down * down * down);
                BmBone at = BmOnRim(on, a, far, SingRockNear[i]);
                at.O -= on.Z * (Mathf.Sin(a) * far * 0.08f);
                string which = SingRockBig[i] > 4.5f ? "rock0" : SingRockBig[i] > 3f ? "rock1" : "rock2";
                BmHang(which, at.Turn(Vector3.zero, t * (0.5f + 0.07f * i) + i, 0.4f * i, t * 0.3f), 0f, big / (which == "rock0" ? 5.4f : which == "rock1" ? 4f : 2.3f));
                BmHang("tail", at, -0.5f, big * (1f + 0.6f * fall));
            }
            if (heat == 2 && !shift)  // torn: a streamer pulled off the band
                for (int k = 0; k < 20; k++)
                {
                    Vector3 p = plane.At(V3(Mathf.Cos(t * 1.3f + k * 0.085f), Mathf.Sin(t * 1.3f + k * 0.085f), 0f) * ((38f + k * 1.1f) * size));
                    float g = 2.3f - k * 0.1f;
                    MsGlow(p.x, p.y, Mathf.Max(1f, p.z), g, g, g, SingRed.Mix(Rgba.White, 0.4f - 0.02f * k).WithAlpha(0.6f - k * 0.025f));
                }
            if (e.Phase == Game.SingHawking && !shift)  // sparks off its edge
                for (int k = 0; k < 16; k++)
                {
                    float p = MathX.Fmod(t * 1.7f + QRnd(k), 1f), a = QRnd(k + 7) * MathX.Tau + Mathf.Floor(t * 1.7f + QRnd(k)) * 2.4f, g = 1.5f * (1f - p);
                    Vector3 m = BmOnRim(on, a, 19f * hole + 24f * p, 4f).O;
                    MsGlow(m.x, m.y, Mathf.Max(1f, m.z), g, g, g, bright.WithAlpha(1f - 0.7f * p));
                }
            return true;
        }

        // The Eclipse's warps: the chin dropped, a tongue of fire's sway
        float bmeDrop, bmeSway;
        BmBone bmeOn;
        System.Func<Vector3, float, Vector3> bmeFace, bmeFlame;

        Vector3 BmFaceAt(Vector3 p, float w)
        {
            p.z -= bmeDrop * w;
            return bmeOn.At(p);
        }

        Vector3 BmFlameAt(Vector3 p, float w)
        {
            p.z += bmeSway * w * w;
            return bmeOn.At(p);
        }

        /// The golden sun: its face speaks for each turn, its crown of blades and fire turns and lashes, and the dead moon comes a step
        /// further over it each phase, until at Totality only its burning eyes show through. Its moves are animated (EclipseMoves.cs); posed here when their file is missing.
        bool BmEclipse(Enemy e, float t)
        {
            if (BmBoss("Eclipse") == null)
                return false;
            if (EcMoves)
            {
                EcFigure(e, t);
                return true;
            }
            var s = e.Eclipse;
            int stage = EclipseStageOf(e);
            bool shift = s != null && s.TransT > 0f;
            float along = shift ? Mathf.Lerp(stage, (int)s.TransTo, TEase(1f - s.TransT / Game.EclipseTransTime)) : stage, cover = Mathf.Clamp01(along / 5f), swell = EclipseSwell(e), tt = s != null ? s.TurnT : 0f;
            bool total = stage >= 5;
            var turn = s == null || shift ? EclipseTurn.Rest : s.Turn;

            // its look: how wide its eyes, its mouth, the head's nod, turn and tip; its size; the crown's turning, blades out, flames up, loops out
            float eyes = 1f, mouth = 0f, nod = 0.05f * Mathf.Sin(t * 0.9f), look = 0.14f * Mathf.Sin(t * 0.7f), tip = 0.04f * Mathf.Sin(t * 0.8f), big = 1f + 0.012f * Mathf.Sin(t * 1.6f), spin = 0.10f, blades = 1f, flames = 1f, loops = 1f, sway = 0f, shake = 0f, glare = 0f, rate = 9f;
            var gaze = default(Rgba);
            if (MathX.Fmod(t, 5.3f) < 0.13f)  // a blink
                eyes = 0.12f;
            if (shift)
            {
                eyes = 1.35f; mouth = 1f; nod = -0.18f; tip = 0.10f * Mathf.Sin(t * 5f); spin = 1.8f; blades = 1.22f + 0.05f * Mathf.Sin(t * 11f); flames = 1.6f; loops = 1.4f; shake = 0.7f; glare = 0.5f;
            }
            else if (swell > 0f)  // holding its breath, shut-eyed, and out
            {
                eyes = swell > 0.93f ? 1.5f : Mathf.Lerp(0.7f, 0.10f, Mathf.Min(1f, swell * 1.6f)); mouth = swell > 0.93f ? 1f : 0f; big = 1f + 0.15f * swell; blades = 1f + 0.35f * swell; flames = 1f + 0.9f * swell; loops = 1f - 0.35f * swell; spin = 0.2f + 1.4f * swell; shake = swell * swell * 0.9f; glare = swell * 0.85f; nod = 0.12f * (1f - swell); rate = 22f;
            }
            else
                switch (turn)
                {
                    case EclipseTurn.Spiral:  // the crown whirls out what it throws
                        spin = 1.1f; mouth = 0.18f; eyes = 0.85f; blades = 1.06f; break;
                    case EclipseTurn.FranticSpiral:
                        spin = 2.6f * (MathX.Fmod(tt, 6f) < 3f ? 1f : -1f); mouth = 0.55f; eyes = 1.25f; blades = 1.12f; flames = 1.35f; shake = 0.3f; break;
                    case EclipseTurn.DarkSpiral:
                        spin = -1.5f; mouth = 0.12f; eyes = 0.55f; flames = 1.2f; break;
                    case EclipseTurn.CoronaRings:  // a shout with each ring
                    case EclipseTurn.EchoColossus:
                    case EclipseTurn.Totality:
                    {
                        float every = turn == EclipseTurn.CoronaRings ? 1f : turn == EclipseTurn.EchoColossus ? 1.6f : 1.4f, a = 0.5f + 0.5f * BmStrike(tt - 0.3f, every, 0.12f);
                        mouth = 0.15f + 0.75f * a; eyes = 0.75f + 0.45f * a; blades = 0.86f + 0.36f * a; flames = 0.9f + 0.5f * a; big = 0.97f + 0.07f * a; nod = -0.10f * a; spin = 0.4f; glare = 0.3f * a; rate = 28f;
                        if (turn == EclipseTurn.EchoColossus)
                            gaze = new Rgba(1f, 0.5f, 0.15f);
                        break;
                    }
                    case EclipseTurn.Flares:  // a loop lashed out with each
                    case EclipseTurn.SolarStorm:
                    {
                        float a = 0.5f + 0.5f * BmStrike(tt - 0.3f, turn == EclipseTurn.Flares ? 2f : 0.8f, 0.14f);
                        loops = 0.8f + 0.75f * a; flames = 1.1f + 0.6f * a; mouth = 0.65f * a; eyes = 0.8f + 0.4f * a; tip = 0.10f * Mathf.Sin(tt * 3.1f); spin = 0.3f; rate = 26f; break;
                    }
                    case EclipseTurn.LunarWake:  // its eyes on the moon
                        nod = -0.16f; look = -0.24f; eyes = 0.75f; spin = 0.2f; break;
                    case EclipseTurn.Gravity:  // breathing everything in
                    case EclipseTurn.EchoSingularity:
                        mouth = 0.75f + 0.06f * Mathf.Sin(t * 17f); eyes = 0.6f; blades = 0.80f; flames = 0.7f; loops = 0.75f; nod = 0.10f; spin = -0.7f; big = 1f + 0.03f * Mathf.Sin(t * 6f);
                        if (turn == EclipseTurn.EchoSingularity)
                            gaze = new Rgba(0.72f, 0.4f, 1f);
                        break;
                    case EclipseTurn.Crescents:  // its head thrown round with each
                    {
                        float a = BmStrike(tt - 0.3f, 1.2f, 0.16f);
                        look = 0.34f * a; tip = -0.16f * a; mouth = 0.25f; eyes = 0.8f; blades = 1f + 0.12f * a; spin = 0.5f; rate = 24f; break;
                    }
                    case EclipseTurn.ClosingUmbra:  // eyes narrowed as the dark comes in
                        eyes = 0.38f + 0.05f * Mathf.Sin(t * 3f); blades = 0.88f; flames = 0.75f; loops = 0.8f; mouth = 0f; nod = 0.12f; spin = 0.15f; break;
                    case EclipseTurn.EchoLich:
                        gaze = new Rgba(0.35f, 1f, 0.55f); eyes = 0.8f; mouth = 0.35f + 0.12f * Mathf.Sin(t * 8f); tip = 0.12f * Mathf.Sin(t * 1.6f); spin = 0.4f; break;
                    case EclipseTurn.EchoHerald:
                        gaze = new Rgba(0.45f, 0.85f, 1f); eyes = 1.15f; nod = -0.20f; mouth = 0.45f; flames = 1.4f; sway = 3f; spin = 0.5f; break;
                }
            if (total)
                shake += 0.2f;
            BmEaseFor(e.Id * 4, t, rate);
            float shut = eyes < 0.3f && swell <= 0f ? eyes : -1f;
            Vector3 v0 = BmEase(0, V3(shut >= 0f ? bmFlow.V[0].x : eyes, mouth, big)), v1 = BmEase(1, V3(nod, look, tip)), v2 = BmEase(2, V3(blades, flames, loops)), v3 = BmEase(3, V3(spin, shake, glare));
            eyes = shut >= 0f ? shut : v0.x; mouth = v0.y; big = v0.z; blades = v2.x; flames = v2.y; loops = v2.z; shake = v3.y; glare = Mathf.Clamp01(v3.z);
            if (bmFlowDt > 0f && bmFlowDt < 0.4f)
                bmFlow.V[9].x += v3.x * bmFlowDt;
            float round = bmFlow.V[9].x;

            Rgba skin = stage == 2 ? new Rgba(0.80f, 0.68f, 0.92f) : stage == 3 ? new Rgba(0.96f, 0.82f, 0.74f) : stage == 4 ? new Rgba(1f, 0.70f, 0.52f) : total ? new Rgba(0.86f, 0.32f, 0.26f) : Rgba.White;
            Rgba own = glare > 0.02f ? SunWhite.WithAlpha(glare) : stage == 2 ? UmbraViolet.WithAlpha(0.55f) : stage == 4 ? new Rgba(1f, 0.36f, 0.12f, 0.35f) : total ? TotalityRed.WithAlpha(0.75f) : default(Rgba);
            Vector3 c = V3(Mathf.Sin(t * 53f) * shake, Mathf.Cos(t * 47f) * shake, 30f + Mathf.Sin(t * 1.1f) * 1.2f);
            BmBone on = BmFacing(c), head = on.Turn(Vector3.zero, v1.x, v1.y, v1.z);
            if (bmeFace == null)
            {
                bmeFace = BmFaceAt; bmeFlame = BmFlameAt;
            }
            bmHot = own;
            BmHang("light", on, 0f, big * (1f + 0.25f * glare + 0.02f * Mathf.Sin(t * 3f)));

            // the crown, a little behind the face as it turns
            BmBone crown = on.Turn(Vector3.zero, v1.x * 0.5f, v1.y * 0.5f, v1.z);
            bmTint = skin;
            BmHang("rim", crown, 0f, big);
            for (int i = 0; i < 16; i++)
            {
                float a = round + i * MathX.Tau / 16f, out0 = 23.6f * big;
                if (i % 2 == 0)
                {
                    float l = (i % 4 == 0 ? 1f : 0.72f) * blades;
                    BmBone b = BmOnRim(crown, a, out0);
                    b.Y *= l;                     // (longer, no wider)
                    BmHang("blade", b, 0f, big);
                    continue;
                }
                float lick = flames * (0.86f + 0.22f * Mathf.Sin(t * 7f + i * 1.9f) + 0.10f * Mathf.Sin(t * 12.7f + i * 3.1f));
                bmeOn = BmOnRim(crown, a, out0);
                bmeOn.Y *= lick * big; bmeOn.Z *= big * (0.8f + 0.2f * flames);
                bmeSway = 2.6f * Mathf.Sin(t * 5f + i * 2.3f) - 2.5f * v3.x + sway;
                BmPlace(Vector3.zero, Vector3.right, Vector3.forward);
                bmWarp = bmeFlame;
                BmDraw(bmM.Part("tongue", bmLv), 1f, 0f);
            }
            for (int i = 0; i < 4 + (stage + 1) / 2; i++)  // the loops: thrown out, falling back, never quite the same
            {
                float live = Mathf.Sin(t * 0.7f + i * 2.1f), a = 0.59f + i * 1.571f + (i >= 4 ? 0.8f : 0f) + t * 0.05f, l = loops * (0.86f + 0.24f * live);
                BmBone b = BmOnRim(crown, a, 23f * big);
                b.Y *= Mathf.Max(0.15f, l); b.Z *= 0.9f + 0.15f * Mathf.Sin(t * 1.3f + i);
                BmHang("loop", b, 0f, big);
            }

            // the face, and the moon over it
            float away = 41f * (1f - cover) * (1f - cover * 0.15f);
            bmeOn = head; bmeOn.X *= big; bmeOn.Y *= big; bmeOn.Z *= big;
            bmeDrop = 3.2f * mouth;
            BmPlace(Vector3.zero, Vector3.right, Vector3.forward);
            bmWarp = bmeFace;
            if (cover < 0.97f)
                BmDraw(bmM.Part("face", bmLv), 1f, 0f);
            Rgba stare = gaze.R + gaze.G + gaze.B > 0f ? gaze.WithAlpha(0.85f) : own;
            for (int i = 0; i < (total ? 2 : 1); i++)  // (at Totality again over the moon, burning through it)
            {
                bool through = total && i == 1;
                float x = through ? 24.5f : 0f, up = through ? 2.4f : 3.4f, open = eyes * (through ? 1.25f : 1f);
                if (!through && cover >= 0.97f)
                    continue;
                BmBone b = head.Turn(Vector3.zero, 0f);
                b.O = head.At(V3(x, 0f, up) * big);
                b.Z *= Mathf.Max(0.06f, open);
                bmHot = through ? new Rgba(1f, 0.16f + 0.10f * Mathf.Sin(t * 6f), 0.08f, 0.9f) : stare;
                BmHang("eyes", b, through ? 14f : 0.5f, big);
                b.O = head.At(V3(through ? 24.5f : 0f, 0f, -9.4f - 1.4f * mouth) * big); b.Z = head.Z * Mathf.Max(0.05f, mouth);
                if (mouth > 0.06f || through)
                    BmHang("maw", b, through ? 14f : 0.5f, big);
            }
            bmHot = gaze.R + gaze.G + gaze.B > 0f ? gaze.WithAlpha(0.95f) : stage >= 4 ? new Rgba(1f, 0.30f, 0.15f, 0.75f) : stage == 2 ? UmbraViolet.WithAlpha(0.7f) : default(Rgba);
            bmTint = total ? new Rgba(1.25f, 0.70f, 0.70f) : Rgba.White;
            BmBone moon = on;
            moon.O = on.At(V3(24f, EclipseCoverDir.X * away, -EclipseCoverDir.Y * away) + V3(0f, Mathf.Sin(t * 0.6f), Mathf.Cos(t * 0.5f)) * (0.8f * (1f - cover)));
            BmHang("moon", moon.Turn(Vector3.zero, 0.12f * Mathf.Sin(t * 0.4f), 0.15f * Mathf.Sin(t * 0.3f), t * 0.05f), 6f, 1.16f * (1f + 0.03f * cover));
            MsDiamond(c, 20f * big, stage, cover, swell, t);
            m3Bias = 0f;
            return true;
        }
    }
}
