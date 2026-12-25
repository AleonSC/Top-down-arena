using UnityEngine;

namespace Arena
{
    /// The Devourer made in Blender (Docs/BlenderModels.md; Tools/Blender/devourer.py) in the 3D view, in place of the figure built in code
    /// (MsDevourer, SculptedBeasts.cs): a straight worm laid along a curve that crawls, bunches, rears and coils, and a maw that opens and
    /// shuts, its rings of teeth grinding against each other. Its skin yellows with bile, then darkens and splits.
    public partial class ArenaApp
    {
        // Its spine as it lies, how far down it each of those is and how thick it is there (PATH, FAR, RAD in devourer.py)
        static readonly Vector3[] DevourRest = { V3(13f, 0f, 27.5f), V3(4f, 0f, 24.5f), V3(-8f, 0f, 20.5f), V3(-22f, 2f, 18.5f), V3(-36f, 6f, 16f), V3(-49f, 6f, 12.5f), V3(-60f, 0f, 9f), V3(-69f, -7f, 6f), V3(-76f, -10f, 7f), V3(-80f, -9f, 12f) };
        static readonly float[] DevourFar = { 0f, 9.5f, 22.1f, 36.4f, 51.2f, 64.7f, 77.7f, 89.5f, 97.1f, 103.6f };
        static readonly float[] DevourThick = { 17f, 19f, 18.6f, 17.4f, 15.4f, 12.6f, 9.6f, 6.6f, 3.6f, 0.5f };
        static readonly float[] DevourNeck = { 1f, 0.92f, 0.64f, 0.30f, 0.08f, 0f, 0f, 0f, 0f, 0f };  // (how much of the head's move each takes)

        const int DevourSteps = 45;                          // (five to each stretch of the spine)
        readonly Vector3[] bmdSpine = new Vector3[10];
        readonly BmBone[] bmdLaid = new BmBone[DevourSteps + 1];
        BmBone bmdMouth;
        float bmdOpen, bmdSpin, bmdT, bmdFat, bmdGulp, bmdGulpBig, bmdBreath;  // (the maw's opening and a ring's turn; the body's girth, a lump in it 0-1 down it)
        System.Func<Vector3, float, Vector3> bmdBodyWarp, bmdMawWarp, bmdWormAt, bmdMawAt;
        System.Func<Vector3, Vector3> bmdBodyWay, bmdMawWay;  // (which way a corner's side faces there: null, as it was modelled)

        /// The spine's frame `u` (0-9) down it: x toward its head, y its left.
        BmBone BmSpine(float u)
        {
            u = Mathf.Clamp(u, 0f, 9f) * (DevourSteps / 9f);
            int i = Mathf.Min(DevourSteps - 1, (int)u);
            float f = u - i;
            BmBone a = bmdLaid[i], b = bmdLaid[i + 1];
            return new BmBone { O = Vector3.Lerp(a.O, b.O, f), X = Vector3.Lerp(a.X, b.X, f), Y = Vector3.Lerp(a.Y, b.Y, f), Z = Vector3.Lerp(a.Z, b.Z, f) };
        }

        void BmLaySpine()
        {
            for (int i = 0; i <= DevourSteps; i++)
            {
                int k = Mathf.Min(8, i / 5);
                float f = i / 5f - k, f2 = f * f, f3 = f2 * f;
                Vector3 b = bmdSpine[k], c = bmdSpine[k + 1], a = k > 0 ? bmdSpine[k - 1] : b * 2f - c, d = k < 8 ? bmdSpine[k + 2] : c * 2f - b;
                bmdLaid[i].O = (b * 2f + (c - a) * f + (a * 2f - b * 5f + c * 4f - d) * f2 + (b * 3f - a - c * 3f + d) * f3) * 0.5f;
            }
            Vector3 side = Vector3.up;
            for (int i = 0; i <= DevourSteps; i++)
            {
                Vector3 x = (bmdLaid[Mathf.Max(0, i - 1)].O - bmdLaid[Mathf.Min(DevourSteps, i + 1)].O).normalized;
                side = (side - x * Vector3.Dot(side, x)).normalized;
                Vector3 level = Vector3.Cross(Vector3.forward, x);  // (its back stays up, but where it stands on end)
                if (level.sqrMagnitude > 0.04f)
                    side = Vector3.Lerp(side, level.normalized * (Vector3.Dot(side, level) < 0f && (i > 0 || Mathf.Abs(x.z) > 0.6f) ? -1f : 1f), 0.6f).normalized;
                bmdLaid[i].X = x; bmdLaid[i].Y = side; bmdLaid[i].Z = Vector3.Cross(x, side);
            }
        }

        Vector3 BmWormAt(Vector3 p, float w)
        {
            float s = -p.x;
            int k = 0;
            while (k < 8 && s > DevourFar[k + 1])
                k++;
            float u = k + (s - DevourFar[k]) / (DevourFar[k + 1] - DevourFar[k]), over = Mathf.Max(0f, u - 9f) + Mathf.Min(0f, u), v = Mathf.Clamp(u / 9f, 0f, 1f), g = (v - bmdGulp) / 0.075f;
            float fat = 1f + (bmdFat + bmdBreath * Mathf.Sin(bmdT * 2.5f - v * 7f)) * Mathf.Sin(Mathf.PI * Mathf.Min(1f, v * 1.15f)) + bmdGulpBig * Mathf.Exp(-g * g);
            var b = BmSpine(u);
            Vector3 q = b.O + b.Y * (p.y * fat) + b.Z * (p.z * fat) - b.X * (over * (u > 9f ? 6.5f : 9.5f));
            q.z = Mathf.Max(0.4f, q.z);
            return q;
        }

        Vector3 BmMawAt(Vector3 p, float w)
        {
            float x = p.x - 2.7f, r = Mathf.Sqrt(p.y * p.y + p.z * p.z), a = Mathf.Atan2(p.y, p.z) + bmdSpin, k = Mathf.Clamp01((x + 9f) / 9f);
            r *= Mathf.Lerp(1f, Mathf.Lerp(0.66f, 1.10f, bmdOpen) + 0.035f * Mathf.Sin(a * 3f + bmdT * 5f), k * k * (3f - 2f * k));
            r = Mathf.Max(0.2f, r + w * Mathf.Lerp(-5.2f, 4.2f, bmdOpen));
            x += w * Mathf.Lerp(-2.4f, 1.5f, bmdOpen) + k * Mathf.Lerp(1.8f, -0.8f, bmdOpen);
            return bmdMouth.At(V3(x, Mathf.Sin(a) * r, Mathf.Cos(a) * r));
        }

        void BmWarped(string group, System.Func<Vector3, float, Vector3> warp, System.Func<Vector3, Vector3> way = null, float bias = 0f)
        {
            BmPlace(Vector3.zero, Vector3.right, Vector3.forward);
            bmWarp = warp; bmWarpWay = way;
            BmDraw(bmM.Part(group, bmLv), 1f, bias);
            bmWarp = null; bmWarpWay = null;
        }

        bool bmdMouthUnder;  // (under the floor: DevourMoves.cs)
        float bmdGreen, bmdRound, bmdHot, bmdUpper, bmdLower;  // (bile in its throat; how far its teeth have gone round; its throat's fire; its upper and lower hooks shut over it)

        bool BmDevourer(Enemy e, float t)
        {
            if (BmBoss("Devourer") == null)
                return false;
            if (DvMoves)
                DvPose(e, DvMotionOf(e, t), t);  // (DevourMoves.cs)
            else
                BmDevourPose(e, t);
            BmDevourParts(e, t);
            if (DvMoves)
                DvBreathes(e, DvMotionOf(e, t), t);
            return true;
        }

        /// Posed in code, when Blender's moves aren't there.
        void BmDevourPose(Enemy e, float t)
        {
            var s = e.Devour;
            bool shift = s != null && s.TransT > 0f;
            int stage = s == null ? 0 : (int)(shift ? s.TransTo : s.Stage);
            var turn = s == null || shift ? DevourTurn.Rest : s.Turn;
            float tt = s != null ? s.TurnT : 0f;
            bool full = s != null && s.SwallowId != 0;
            MsWalk(e, out _, out float amt, out V2 mv);
            float way = msSteps.TryGetValue(e.Id, out var walked) ? walked.Way * MathX.Tau / 60f : 0f;

            // what it's at: the head's move (ahead, up, to its left), where the maw looks (up, left), how open; the body bunched, stretched, coiled
            float ahead = 0f, up = 1.2f * Mathf.Sin(t * 1.7f), left = 2f * Mathf.Sin(t * 1.1f), look = 0.04f * Mathf.Sin(t * 1.9f), turnTo = 0f, open = 0.42f + 0.06f * Mathf.Sin(t * 2.5f);
            float bunch = 0f, coil = 0f, fat = stage == 1 ? 0.13f : 0f, breath = 0.03f, gulp = -1f, gulpBig = 0f, rate = 10f, shake = 0f, grind = 0.5f, green = 0f;
            if (stage >= (int)DevourStage.Ravenous)  // the Maw: never shut
                open = 0.86f + 0.05f * Mathf.Sin(t * 3.1f);
            if (shift)  // reared up, roaring, its skin changing
            {
                ahead = -14f; up = 21f; look = 0.35f; open = 1.15f; bunch = 0.6f; breath = 0.09f; shake = 0.8f; turnTo = 0.25f * Mathf.Sin(t * 7f); grind = 2f; gulp = MathX.Fmod(t * 1.3f, 1f); gulpBig = 0.15f;
            }
            else if (s != null && s.Lunging)
            {
                if (s.LungeWarn > 0f)  // drawn back like a spring
                {
                    ahead = -20f; up = 9f; look = -0.12f; open = 0.95f; bunch = 1f; grind = 1.6f; shake = 0.25f; rate = 9f;
                }
                else  // and let go, its maw shut on whoever's there
                {
                    float far = (e.Disp - s.LungeFrom).Length / Mathf.Max(1f, s.LungeLen);
                    ahead = 15f; up = -7f; look = -0.22f; open = far > 0.8f ? 0f : 1.15f; bunch = -1f; grind = 2f; rate = 34f;
                }
            }
            else if (full)  // someone in its throat
            {
                open = 0.02f + 0.10f * Mathf.Max(0f, Mathf.Sin(t * 9f)); up = 7f + 2f * Mathf.Sin(t * 8f); look = 0.25f; ahead = -5f; gulp = 0.20f + 0.03f * Mathf.Sin(t * 6f); gulpBig = 0.34f; shake = 0.3f; grind = 0f; rate = 16f;
            }
            else
                switch (turn)
                {
                    case DevourTurn.Spiral:  // its head going round with what it spits
                        left = 9f * Mathf.Sin(t * 2.8f); up = 8f + 5f * Mathf.Cos(t * 2.8f); turnTo = 0.22f * Mathf.Sin(t * 2.8f + 0.6f); look = 0.12f; open = 0.70f; grind = 2.4f; breath = 0.06f; break;
                    case DevourTurn.Snap:
                    case DevourTurn.Frenzy:  // between bites: chewing
                        open += 0.18f * Mathf.Sin(t * 11f); break;
                    case DevourTurn.Hungry:  // low to the floor, swallowing whatever comes
                        ahead = 5f; up = -5f + 1.5f * Mathf.Sin(t * 5f); look = -0.18f; open = 1f + 0.12f * Mathf.Sin(t * 5f); gulp = MathX.Fmod(t * 0.7f, 1f); gulpBig = 0.20f; grind = 1.4f; break;
                    case DevourTurn.Inhale:
                        if (s.InhaleT > 0f)  // braced, filling
                        {
                            float k = 1f - s.InhaleT / Game.InhaleTime;
                            ahead = 6f + Mathf.Sin(t * 31f) * 0.5f; up = 1f; look = -0.24f; left = 0f; open = 1.28f; fat += 0.05f + 0.16f * k; bunch = 0.35f; grind = 3f; gulp = MathX.Fmod(t * 1.6f, 1f); gulpBig = 0.10f; shake = 0.15f;
                        }
                        break;
                    case DevourTurn.Bile:  // thrown back, then lobbed
                    {
                        float a = 0.5f + 0.5f * BmStrike(tt - 0.3f, 1.5f, 0.16f);
                        ahead = Mathf.Lerp(-13f, 6f, a); up = Mathf.Lerp(17f, 5f, a); look = Mathf.Lerp(0.55f, 0.20f, a); open = Mathf.Lerp(0.30f, 1.15f, a); bunch = 0.7f * (1f - a); gulp = 0.45f * (1f - a); gulpBig = 0.22f; green = 0.4f + 0.6f * a; rate = 26f; break;
                    }
                    case DevourTurn.Burrow:
                    {
                        float since = tt >= 6f ? tt - 6f : tt >= 2.8f ? tt - 2.8f : -1f;
                        if (since < 0f)  // nosing into the floor
                        {
                            ahead = 2f; up = -10f; look = -0.75f; open = 0.9f; bunch = 0.8f; grind = 3f; shake = 0.5f;
                        }
                        else  // burst up out of it, and over
                        {
                            float k = TEase(since / 0.7f);
                            ahead = Mathf.Lerp(-22f, 0f, k); up = Mathf.Lerp(34f, 0f, k); look = Mathf.Lerp(0.95f, 0f, k); open = Mathf.Lerp(1.25f, 0.45f, k); bunch = 1f - k; shake = 0.6f * (1f - k); rate = 40f;
                        }
                        break;
                    }
                    case DevourTurn.Jaws:  // wide while the teeth show, shut as they fly
                    {
                        float a = s.JawsT > 0f ? -1f : BmStrike(tt - 0.9f, 3f, 0.10f), u = 0.5f + 0.5f * a;
                        ahead = Mathf.Lerp(-10f, 5f, u); up = Mathf.Lerp(12f, -3f, u); look = Mathf.Lerp(0.18f, -0.12f, u); open = Mathf.Lerp(1.25f, 0.05f, u); bunch = 0.5f * (1f - u); grind = 1.5f; rate = 30f; break;
                    }
                    case DevourTurn.Vomit:  // heaving, bile up its length and out
                        ahead = 7f; up = -2f + 1.5f * Mathf.Sin(t * 13f); left = 0f; look = -0.20f; open = 1.12f + 0.06f * Mathf.Sin(t * 13f); gulp = 1f - MathX.Fmod(t * 1.8f, 1f); gulpBig = 0.22f; green = 1f; grind = 0.4f; bunch = 0.2f; break;
                    case DevourTurn.LastMeal:  // coiled round itself in the middle, everything drawn in
                        coil = 1f; ahead = -6f; up = 9f + 2f * Mathf.Sin(t * 3f); left = 0f; look = 0.16f + 0.05f * Mathf.Sin(t * 4f); turnTo = 0.10f * Mathf.Sin(t * 2.2f); open = 1.18f + 0.10f * Mathf.Sin(t * 5f); grind = 3.4f; breath = 0.06f; shake = 0.2f; break;
                }
            BmEaseFor(e.Id * 4, t, rate);
            Vector3 v0 = BmEase(0, V3(ahead, left, up)), v1 = BmEase(1, V3(look, turnTo, open)), v2 = BmEase(2, V3(bunch, coil, fat)), v3 = BmEase(3, V3(gulpBig, green, breath));
            look = v1.x; turnTo = v1.y; bunch = v2.x; coil = v2.y;
            bmdT = t; bmdOpen = Mathf.Max(0f, v1.z); bmdFat = v2.z; bmdBreath = v3.z; bmdGulp = gulp; bmdGulpBig = gulp < 0f ? 0f : v3.x; bmdGreen = v3.y;
            if (bmFlowDt > 0f && bmFlowDt < 0.4f)
                bmFlow.V[9].x += grind * bmFlowDt;  // (how far its teeth have gone round)
            bmdRound = bmFlow.V[9].x; bmdHot = bmdExtra = 0f; bmdMouthUnder = false;
            bmdUpper = bmdLower = Mathf.Lerp(0.42f, -0.38f, bmdOpen);

            // its spine: the head's move fading down its neck, a crawl's wave behind it
            float squeeze = Mathf.Max(0f, bunch), taut = Mathf.Max(0f, -bunch);
            for (int i = 0; i < 10; i++)
            {
                Vector3 p = DevourRest[i];
                float k = DevourNeck[i], loose = Mathf.Min(1f, i / 4f), wave = Mathf.Sin(t * 1.6f + way - i * 0.95f);
                p.x = 13f + (p.x - 13f) * (1f - 0.24f * squeeze + 0.14f * taut);
                p.y = p.y * (1f - 0.8f * taut) + ((2.4f + 3f * amt) * wave * (1f - 0.8f * taut) + 13f * squeeze * Mathf.Sin(i * 1.45f + 0.4f)) * loose;
                p.z += Mathf.Max(0f, Mathf.Sin(way * 1.5f - i * 1.3f)) * 2.5f * amt * loose + 5f * squeeze * Mathf.Exp(-(i - 3.2f) * (i - 3.2f) * 0.5f);
                if (coil > 0.001f && i >= 2)  // round behind and under its head
                {
                    float a = 2.6f + (i - 2) * 0.80f + 0.05f * Mathf.Sin(t * 1.4f + i), far = 27f - 0.9f * (i - 2);
                    p = Vector3.Lerp(p, V3(-6f + Mathf.Cos(a) * far, Mathf.Sin(a) * far * 1.08f, DevourThick[i] * 0.95f + 1f), coil);
                }
                p += V3(v0.x, v0.y, v0.z) * k;
                p += V3(Mathf.Sin(t * 57f + i), Mathf.Cos(t * 49f + i * 2f), 0f) * (shake * 0.7f);
                bmdSpine[i] = p;
            }
            BmLaySpine();
            var neck = BmSpine(0f);
            float tilt = 0.40f + look + 0.45f * (Mathf.Atan2(neck.X.z, Mathf.Sqrt(neck.X.x * neck.X.x + neck.X.y * neck.X.y)) - 0.32f), yaw = Mathf.Atan2(neck.X.y, Mathf.Max(0.2f, neck.X.x)) * 0.5f + turnTo;
            Vector3 fore = V3(Mathf.Cos(yaw) * Mathf.Cos(tilt), Mathf.Sin(yaw) * Mathf.Cos(tilt), Mathf.Sin(tilt));
            bmdMouth = BmBone.Along(neck.O + (neck.X + fore) * 1.3f, fore, V3(-Mathf.Cos(yaw) * Mathf.Sin(tilt), -Mathf.Sin(yaw) * Mathf.Sin(tilt), Mathf.Cos(tilt)));
            if (bmdWormAt == null)
            {
                bmdWormAt = BmWormAt; bmdMawAt = BmMawAt;
            }
            bmdBodyWarp = bmdWormAt; bmdMawWarp = bmdMawAt; bmdBodyWay = bmdMawWay = null;
        }

        /// Its parts, laid along its spine and round its mouth as they are now.
        void BmDevourParts(Enemy e, float t)
        {
            var s = e.Devour;
            bool shift = s != null && s.TransT > 0f, full = s != null && s.SwallowId != 0;
            int stage = s == null ? 0 : (int)(shift ? s.TransTo : s.Stage);
            var turn = s == null || shift ? DevourTurn.Rest : s.Turn;
            float tt = s != null ? s.TurnT : 0f, flicker = 0.6f + 0.4f * Mathf.Sin(t * 7f);
            Rgba skin = stage == 0 ? Rgba.White : stage == 1 ? new Rgba(1.12f, 1.22f, 0.62f) : stage == 2 ? new Rgba(0.98f, 0.62f, 0.72f) : new Rgba(0.80f, 0.42f, 0.55f);
            if (shift)  // (from the last phase's skin to the next's)
                skin = Rgba.White.Mix(skin, 1f - Mathf.Clamp01(s.TransT * 0.5f));
            Rgba own = stage == 1 ? BileGreen.WithAlpha(0.75f) : stage >= 2 ? new Rgba(1f, 0.22f + 0.16f * flicker, 0.14f, stage == 3 ? 0.55f + 0.35f * flicker : 0.7f) : default(Rgba);
            bmTint = skin; bmHot = own;
            BmWarped("body", bmdBodyWarp, bmdBodyWay);
            Rgba ivory = Rgba.White.Mix(skin, 0.3f);
            bmTint = ivory;
            BmWarped("spines", bmdBodyWarp, bmdBodyWay);
            bmTint = skin;
            if (stage >= 2)
            {
                bmHot = stage == 3 ? new Rgba(1f, 0.55f + 0.3f * flicker, 0.25f, 0.6f) : default(Rgba);
                BmWarped("cracks", bmdBodyWarp, bmdBodyWay, 0.8f);
            }
            bmHot = own; bmdSpin = 0f;
            if (!bmdMouthUnder)
                BmDevourMaw(s, stage, turn, full, own, skin, ivory, t);

            if (full && game.Players.TryGetValue(s.SwallowId, out var inside))  // who it swallowed, shining through its side
            {
                var lump = BmSpine(bmdGulp * 9f);
                m3Bias = 26f;
                for (int i = 0; i < 3; i++)
                    MsGlow(lump.O.x, lump.O.y, lump.O.z, 14f - 4f * i, 15f - 4f * i, 14f - 4f * i, inside.Def.Color.WithAlpha(0.13f + 0.05f * Mathf.Sin(t * 8f)));
                m3Bias = 0f;
            }
            if (turn == DevourTurn.Vomit && tt > (DvMoves ? Game.DevourFirst : 0.1f))  // bile leaving it
                for (int i = 0; i < 9; i++)
                {
                    float p = MathX.Fmod(t * 3.2f + i / 9f, 1f), g = 2.2f + 2.4f * p, a = i * 2.4f;
                    Vector3 m = bmdMouth.At(V3(-3f + 30f * p, Mathf.Sin(a) * (3f + 5f * p), Mathf.Cos(a) * (3f + 5f * p))) + V3(0f, 0f, -12f * p * p);
                    MsGlow(m.x, m.y, Mathf.Max(1f, m.z), g, g, g, BileGreen.WithAlpha(0.95f - 0.6f * p));
                }
            if (stage == 1 && !bmdMouthUnder)  // and running from its lip
                for (int i = 0; i < 5; i++)
                {
                    float u = MathX.Fmod(t * 0.8f + i * 0.37f, 1f);
                    Vector3 lip = bmdMouth.At(V3(3f, (i - 2f) * 5f, -14f * Mathf.Lerp(0.66f, 1.1f, bmdOpen)));
                    MsGlow(lip.x, lip.y, Mathf.Max(1f, lip.z * (1f - u * u)), 1.3f, 1.3f, 2.6f - u, BileGreen.WithAlpha(1f - 0.4f * u));
                }
        }

        /// Its maw: the lips, the throat with whatever is in it, the rings of teeth going round against each other, and the hooks round it.
        void BmDevourMaw(DevourState s, int stage, DevourTurn turn, bool full, Rgba own, Rgba skin, Rgba ivory, float t)
        {
            BmWarped("maw", bmdMawWarp, bmdMawWay);
            if (full && game.Players.TryGetValue(s.SwallowId, out var eaten))
                bmHot = eaten.Def.Color.WithAlpha(0.9f);
            else if (bmdGreen > 0.05f)
                bmHot = BileGreen.WithAlpha(0.95f * bmdGreen);
            else if (bmdHot > 0.05f)
                bmHot = MawRed.WithAlpha(0.5f * bmdHot);
            BmWarped("throat", bmdMawWarp, bmdMawWay);
            bmHot = own; bmTint = ivory;
            for (int i = 0; i < 3; i++)
            {
                bmdSpin = (i == 1 ? -0.55f : i == 2 ? 0.9f : 0.30f) * bmdRound;
                BmWarped(i == 0 ? "teeth0" : i == 1 ? "teeth1" : "teeth2", bmdMawWarp, bmdMawWay);
            }
            float hang = 0.05f * Mathf.Sin(t * 4f);
            for (int i = 0; i < 4; i++)  // the four hooks: spread with it, closing over it
            {
                float a = (i < 2 ? 0.78f : 2.36f) * (i % 2 == 0 ? 1f : -1f), sn = Mathf.Sin(a), cs = Mathf.Cos(a), rr = 17.5f * (Mathf.Lerp(0.88f, 1.03f, bmdOpen) + bmdExtra);
                Vector3 o = bmdMouth.Way(V3(0f, sn, cs));
                var hook = new BmBone { O = bmdMouth.At(V3(-3.5f, sn * rr, cs * rr)), X = bmdMouth.X, Z = o, Y = Vector3.Cross(o, bmdMouth.X) };
                hook = hook.Turn(Vector3.zero, (i < 2 ? bmdUpper : bmdLower) + hang + 0.06f * Mathf.Sin(t * 3f + i * 1.7f));
                if (hook.O.z < 2f && DvMoves)
                    DvHook(hook);  // (as much of it as is out of the floor)
                else
                    BmHang("hook", hook, 0.3f);
            }
        }
    }
}
