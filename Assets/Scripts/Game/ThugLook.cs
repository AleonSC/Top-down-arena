using UnityEngine;

namespace Arena
{
    /// The Thug from above, the Heavyweight: a bruiser in a tank top (`col`, reddening as it enrages) over an orange jumpsuit, an
    /// inmate number across its back, one arm a full sleeve of tattoos, huge taped fists with bloodied knuckles, half a cuff
    /// swinging on its chain. Its boots step, its shoulders roll and the whole torso turns into the punch; braced for the charge
    /// its forearms come up and steel slides onto its shoulders. Its skin flushes and its veins swell as it loses health.
    /// The floor tells are in PrisonLook.cs (DrawThugFloor), the 3D view's Thug in Views/Models/ThugModel.cs (made in Blender).
    public partial class ArenaApp
    {
        static readonly V2 ThugSun = new V2(-0.5f, -0.86f);  // where the light comes from (up is -y)
        static readonly Rgba ThugFlush = new Rgba(1f, 0.3f, 0.2f), ThugBoot = new Rgba(0.66f, 0.47f, 0.31f), ThugShade = new Rgba(0.3f, 0.1f, 0.2f),
            ThugInkBlue = new Rgba(0.16f, 0.24f, 0.45f), ThugTapeEdge = new Rgba(0.62f, 0.58f, 0.5f), ThugBlood = new Rgba(0.75f, 0.12f, 0.1f);

        /// Where everything is this frame. F/S: ahead and to its right, turned with the torso (which swings into the punch).
        sealed class ThugPose
        {
            public V2 Pos, F, S, C, Look, LookS;                    // C: the middle of the shoulders; Look: where the head faces
            public readonly V2[] Shoulder = new V2[2], Elbow = new V2[2], Fist = new V2[2];
            public float R, Rot, Step, Boots, Breath, Wind, Ext, Brace, Rage, Hit, T;
        }

        readonly ThugPose thugPose = new ThugPose();

        Rgba ThugTone(Rgba c, ThugPose q) => c.Mix(Rgba.White, q.Hit);
        Rgba ThugSkinOf(ThugPose q) => ThugTone(RioterSkin.Mix(ThugFlush, 0.42f * q.Rage), q);

        ThugPose ThugPoseOf(Enemy e, V2 pos, float r, float t)
        {
            var q = thugPose;
            q.T = t; q.R = r; q.Pos = pos;
            q.Step = q.Boots = ThugStride(e, r);
            q.Breath = Mathf.Sin(t * (2.2f + 3f * Game.BruteRage(e)) + e.Id * 1.7f);
            q.Wind = Game.PunchWindT(e);
            float j = Game.PunchJabT(e);
            q.Ext = j < 0f ? 0f : 1f - Mathf.Max(0f, j - 0.6f) * 1.5f;
            q.Brace = !Game.ThugArmored(e) ? 0f : e.LarderStage == Game.ThugAiming ? Mathf.Clamp01(Game.ChargeBuildT(e) * 5f) : 1f;
            q.Rage = Game.BruteRage(e);
            q.Hit = e.Flash > 0f || JuiceFlash(e) ? 0.65f * HitFlashMix(e) : 0f;  // (the whole body flashes, so softer than a one-part one)
            if (q.Wind > 0f || q.Ext > 0f || q.Brace > 0f)
            {   // planted (its boots run under it once it's off)
                q.Step = 0f;
                if (!Game.ThugRushing(e))
                    q.Boots = 0f;
            }
            float wind = q.Wind * q.Wind * (3f - 2f * q.Wind);
            q.Rot = e.Facing + 0.1f * q.Step - 0.55f * wind + 0.6f * q.Ext;  // (S is on the turn's minus side)
            V2.Axes(q.Rot, out q.F, out q.S);
            V2.Axes(e.Facing, out q.Look, out q.LookS);
            float shake = q.Brace * 0.02f + (q.Wind > 0.75f ? 0.03f : 0f);  // straining
            q.C = pos + q.Look * (r * (-0.2f + 0.03f * Mathf.Abs(q.Step) + 0.12f * q.Ext - 0.1f * wind + 0.06f * q.Brace)) + q.LookS * (r * shake * Mathf.Sin(t * 47f));
            for (int i = 0; i < 2; i++)
            {
                float k = i == 0 ? -1f : 1f;
                V2 sh = q.C + q.S * (k * r * (0.9f - 0.05f * q.Brace)) + q.F * (r * (0.16f + 0.14f * q.Brace));
                V2 el = sh + q.S * (k * r * (0.36f + 0.02f * q.Breath)) + q.F * (r * (0.36f - 0.1f * k * q.Step));
                V2 fi = el + q.F * (r * (0.66f - 0.14f * k * q.Step)) - q.S * (k * r * 0.34f);
                if (i == 1)
                {   // the right: cocked by the ear, then thrown down the middle
                    el = V2.Lerp(el, sh + q.S * (r * 0.5f) - q.F * (r * 0.32f), wind);
                    fi = V2.Lerp(fi, sh + q.S * (r * 0.52f) + q.F * (r * 0.34f), wind);
                    el = V2.Lerp(el, sh + q.F * (r * 0.85f) - q.S * (r * 0.12f), q.Ext);
                    fi = V2.Lerp(fi, pos + q.Look * (r * 2.65f) + q.LookS * (r * 0.1f), q.Ext);
                }
                else
                {   // the left comes up as a guard, then swings back
                    fi = V2.Lerp(fi, pos + q.Look * (r * 1.12f) - q.LookS * (r * 0.42f), wind * 0.9f);
                    el = V2.Lerp(el, sh - q.S * (r * 0.42f) - q.F * (r * 0.1f), q.Ext);
                    fi = V2.Lerp(fi, sh - q.S * (r * 0.22f) + q.F * (r * 0.5f), q.Ext);
                }
                el = V2.Lerp(el, sh + q.S * (k * r * 0.24f) + q.F * (r * 0.46f), q.Brace);  // braced: forearms up in front
                fi = V2.Lerp(fi, pos + q.Look * (r * 1.12f) + q.LookS * (k * r * 0.4f), q.Brace);
                q.Shoulder[i] = sh; q.Elbow[i] = el; q.Fist[i] = fi;
            }
            return q;
        }

        /// How far into its step it is, -1 to 1 (0 standing): by the ground it covers, so its boots don't slide (MsStepOn, SculptedEnemies.cs).
        float ThugStride(Enemy e, float r)
        {
            MsStepOn(e, r / MsUnits);
            return msSteps.TryGetValue(e.Id, out var s) && s.Speed >= 6f ? Mathf.Clamp01(s.Speed / 40f) * Mathf.Sin(s.Way * MathX.Tau / 80f) : 0f;
        }

        void DrawThugTop(Enemy e, V2 pos, float r, Rgba col, float t)
        {
            var q = ThugPoseOf(e, pos, r, t);
            ThugLegs(q);
            Rgba skin = ThugSkinOf(q), dark = skin.Mix(ThugShade, 0.4f), tape = ThugTone(ThugTape, q),
                knuckle = tape.Mix(ThugBlood, 0.25f + 0.6f * q.Rage);
            for (int i = 0; i < 2; i++)
            {
                ThugBareArm(q, i, skin);
                V2 a = q.Shoulder[i], b = q.Elbow[i], c = q.Fist[i];
                if (i == 0)  // a full sleeve of tattoos
                    for (int k = 0; k < 3; k++)
                    {
                        ThugBand(a, b, 0.52f + k * 0.22f, r * (0.25f - 0.015f * k), k == 1 ? 1.2f : 2.4f, ThugInkBlue.WithAlpha(0.8f));
                        ThugBand(b, c, 0.16f + k * 0.13f, r * 0.23f, k == 1 ? 2.4f : 1.2f, ThugInkBlue.WithAlpha(0.8f));
                    }
                V2 wrist = V2.Lerp(b, c, 0.5f);
                ThugLimb(wrist, c, r * 0.235f, r * 0.21f, tape);  // taped to the forearm
                for (int k = 0; k < 3; k++)
                    ThugBand(b, c, 0.5f + k * 0.13f, r * 0.21f, 1.1f, ThugTapeEdge);
                if (i == 1)
                {   // the snapped cuff, its chain swinging
                    ThugBand(b, c, 0.44f, r * 0.27f, 4.6f, RioterInk);
                    ThugBand(b, c, 0.44f, r * 0.25f, 2.6f, RioterChain);
                    ThugChain(V2.Lerp(b, c, 0.44f) + q.S * (r * 0.26f), q.S - q.F * 0.8f, 3, r * 0.17f, -0.6f + q.Step - 2f * q.Ext);
                }
                ThugFist(q, i, 1.08f, tape, knuckle);
            }
            ThugOval(q.C, r * 0.72f, r * 1.02f, q.Rot, skin);  // the shoulders and back
            Oval(q.C - q.F * (r * 0.1f), r * 0.6f, r * 0.74f, q.Rot, col.Mix(ThugShade, 0.36f));  // the tank top over them
            Oval(q.C - q.F * (r * 0.11f) + ThugSun * (r * 0.05f), r * 0.55f, r * 0.68f, q.Rot, col);
            Oval(q.C + q.F * (r * 0.42f), r * 0.3f, r * 0.42f, q.Rot, dark);  // cut low at the neck: straps either side
            Oval(q.C + q.F * (r * 0.44f), r * 0.28f, r * 0.38f, q.Rot, skin);
            for (int i = 0; i < 2; i++)
            {
                float k = i == 0 ? -1f : 1f;
                ThugOval(q.Shoulder[i], r * 0.4f, r * 0.35f, q.Rot, skin);  // the delts
                ThugArc(q, k, q.C + q.S * (k * r * 0.36f) - q.F * (r * 0.02f), r * 0.3f, 1.6f, col.Mix(ThugShade, 0.5f), 1.7f, 2.9f);  // a shoulder blade
                if (q.Rage > 0.3f)
                    ThugVein(q.Shoulder[i], q.S * k, r, ThugFlush.WithAlpha((q.Rage - 0.3f) * 1.2f));
            }
            ThugNumber(ThugInmate(e), q.C - q.F * (r * 0.2f), q, r * 0.44f, RioterNumber);
            ThugPauldrons(q);
            V2 h = ThugHead(q, skin);
            Circle(h - q.Look * (r * 0.05f), r * 0.21f, new Rgba(0.35f, 0.25f, 0.22f, 0.28f), 24);  // stubble
            Line(h - q.Look * (r * 0.14f) - q.LookS * (r * 0.16f), h + q.Look * (r * 0.1f) - q.LookS * (r * 0.06f), 1.2f, dark);  // a scar
            if (q.Brace > 0f)  // a cold sheen round it: it takes half damage
                Arc(pos, r * 1.55f, 2.2f, ThugPlate.WithAlpha(q.Brace * (0.35f + 0.35f * (0.5f + 0.5f * Mathf.Sin(t * 8f + e.Id)))), 32);
        }

        // --- parts ---

        /// A two-tone oval: ink, its shaded side, then the lit side pushed towards the light. rx along `rot`, ry across.
        void ThugOval(V2 c, float rx, float ry, float rot, Rgba col, float ink = RioterInkW, float shade = 0.34f)
        {
            float m = Mathf.Min(rx, ry);
            if (ink > 0f)
                Oval(c, rx + ink, ry + ink, rot, RioterInk);
            Oval(c, rx, ry, rot, col.Mix(ThugShade, shade));
            Oval(c + ThugSun * (m * 0.13f), rx - m * 0.14f, ry - m * 0.14f, rot, col);
        }

        /// A tapered limb with round ends.
        void ThugTaper(V2 a, V2 b, float wa, float wb, Rgba col)
        {
            V2 d = (b - a).Normalized(), n = d.Orthogonal();
            Circle(a, wa, col, 24);
            Circle(b, wb, col, 24);
            SetColor(col);
            Quad(a + n * wa, b + n * wb, b - n * wb, a - n * wa);
        }

        void ThugLimbInk(V2 a, V2 b, float wa, float wb) => ThugTaper(a, b, wa + RioterInkW, wb + RioterInkW, RioterInk);

        void ThugLimb(V2 a, V2 b, float wa, float wb, Rgba col)
        {
            ThugTaper(a, b, wa, wb, col.Mix(ThugShade, 0.34f));
            float m = Mathf.Min(wa, wb);
            ThugTaper(a + ThugSun * (m * 0.2f), b + ThugSun * (m * 0.2f), wa - m * 0.22f, wb - m * 0.22f, col);
        }

        /// A band round a limb at `u` of the way along it (a tattoo, a tape edge).
        void ThugBand(V2 a, V2 b, float u, float half, float width, Rgba col)
        {
            V2 d = (b - a).Normalized(), n = d.Orthogonal(), c = V2.Lerp(a, b, u);
            Line(c - n * half, c + n * half, width, col);
        }

        /// Boots stepping out from under it, and the orange jumpsuit's hips behind the shoulders.
        void ThugLegs(ThugPose q)
        {
            float r = q.R;
            for (int k = -1; k <= 1; k += 2)
            {
                float reach = 0.88f * k * q.Boots + (q.Wind + q.Ext > 0f ? -0.42f * k : 0f) + (q.Brace > 0f && q.Boots == 0f ? (k > 0 ? -0.75f : 0.3f) * q.Brace : 0f);
                V2 foot = q.Pos + q.LookS * (k * r * 0.36f) + q.Look * (r * reach), knee = q.Pos - q.Look * (r * 0.35f) + q.LookS * (k * r * 0.4f);
                ThugLimbInk(knee, foot, r * 0.26f, r * 0.24f);
                ThugLimb(knee, foot, r * 0.26f, r * 0.24f, ThugTone(ThugJumpsuit, q));
                ThugLimbInk(foot, foot + q.Look * (r * 0.42f), r * 0.23f, r * 0.21f);
                ThugLimb(foot, foot + q.Look * (r * 0.42f), r * 0.23f, r * 0.21f, ThugTone(ThugBoot, q));
            }
            ThugOval(q.C - q.F * (r * 0.54f), r * 0.5f, r * 0.8f, q.Rot, ThugTone(ThugJumpsuit, q));
        }

        /// A bare arm, thick at the shoulder and the forearm.
        void ThugBareArm(ThugPose q, int i, Rgba skin)
        {
            float r = q.R;
            ThugLimbInk(q.Shoulder[i], q.Elbow[i], r * 0.3f, r * 0.23f);
            ThugLimbInk(q.Elbow[i], q.Fist[i], r * 0.27f, r * 0.2f);
            ThugLimb(q.Shoulder[i], q.Elbow[i], r * 0.3f, r * 0.23f, skin);
            ThugLimb(q.Elbow[i], q.Fist[i], r * 0.27f, r * 0.2f, skin);
        }

        /// A fist seen from above: a slab, four knuckles at the front, the thumb on the inside. Glowing amber as it's drawn back.
        void ThugFist(ThugPose q, int i, float size, Rgba col, Rgba knuckle)
        {
            float r = q.R * size;
            V2 c = q.Fist[i], d = (c - q.Elbow[i]).Normalized(), n = d.Orthogonal() * (i == 0 ? 1f : -1f);  // n: to the inside
            if (i == 1)
            {
                float hot = Mathf.Max(q.Wind * (0.55f + 0.35f * Mathf.Sin(q.T * 30f)), q.Ext * 0.55f);
                if (hot > 0.02f)
                    Circle(c, r * 0.72f, PunchTell.WithAlpha(0.3f * hot), 28);
                col = col.Mix(PunchTell, hot);
                knuckle = knuckle.Mix(PunchTell, hot);
            }
            float rot = d.Angle;
            V2 front = c + d * (r * 0.2f);  // the row of knuckles, a straight ridge
            Cap(front - n * (r * 0.29f), front + n * (r * 0.29f), r * 0.32f + RioterInkW * 2f, RioterInk);
            ThugOval(c - d * (r * 0.02f), r * 0.33f, r * 0.43f, rot, col);
            Cap(front - n * (r * 0.29f), front + n * (r * 0.29f), r * 0.32f, knuckle.Mix(ThugShade, 0.34f));
            Cap(front - n * (r * 0.28f) + ThugSun * (r * 0.03f), front + n * (r * 0.28f) + ThugSun * (r * 0.03f), r * 0.24f, knuckle);
            for (int k = -1; k <= 1; k++)  // the gaps between the fingers
                Line(front + n * (k * r * 0.17f) + d * (r * 0.02f), front + n * (k * r * 0.17f) + d * (r * 0.16f), 1.2f, knuckle.Mix(ThugShade, 0.75f));
            Cap(c + n * (r * 0.42f) - d * (r * 0.12f), c + n * (r * 0.36f) + d * (r * 0.12f), r * 0.17f + RioterInkW * 2f, RioterInk);  // the thumb, tucked along the inside
            Cap(c + n * (r * 0.42f) - d * (r * 0.12f), c + n * (r * 0.36f) + d * (r * 0.12f), r * 0.17f, col);
        }

        /// The bald, thick-necked head: ears, a roll at the neck, the brow and nose.
        V2 ThugHead(ThugPose q, Rgba skin, float size = 1f)
        {
            float r = q.R * size;
            V2 h = q.C + q.Look * (q.R * (0.7f + 0.08f * q.Brace)), f = q.Look, s = q.LookS;
            ThugOval(h - f * (r * 0.2f), r * 0.26f, r * 0.33f, q.Rot, skin, RioterInkW, 0.42f);  // the neck, as wide as the head
            for (int k = -1; k <= 1; k += 2)
            {
                Circle(h + s * (k * r * 0.29f), r * 0.09f + RioterInkW, RioterInk, 16);
                Circle(h + s * (k * r * 0.29f), r * 0.08f, skin.Mix(ThugShade, 0.2f), 16);
            }
            Circle(h + f * (r * 0.28f), r * 0.07f + RioterInkW, RioterInk, 16);  // the nose, just past the brow
            ThugOval(h, r * 0.3f, r * 0.27f, q.Look.Angle, skin);
            Circle(h + f * (r * 0.28f), r * 0.06f, skin, 16);
            for (int k = -1; k <= 1; k += 2)  // the scowl: brows meeting low in the middle
                Cap(h + f * (r * 0.22f) + s * (k * r * 0.03f), h + f * (r * 0.17f) + s * (k * r * 0.2f), r * 0.07f, RioterInk);
            return h;
        }

        /// Steel pauldrons sliding on as it braces for the charge (it takes half damage), with rivets and a running glint.
        void ThugPauldrons(ThugPose q)
        {
            if (q.Brace <= 0f)
                return;
            float r = q.R, glint = Mathf.Repeat(q.T * 1.4f, 1f);
            for (int i = 0; i < 2; i++)
            {
                float k = i == 0 ? -1f : 1f, on = q.Brace;
                V2 c = q.Shoulder[i] + q.S * (k * r * (0.04f + 0.5f * (1f - on))) - q.F * (r * 0.04f);
                float rot = q.Rot - k * 0.2f;
                V2.Axes(rot, out V2 f, out V2 s);
                ThugOval(c, r * 0.48f, r * 0.36f, rot, ThugPlate.WithAlpha(on), RioterInkW * 1.2f, 0.45f);
                Cap(c - f * (r * 0.3f) + s * (k * r * 0.12f), c + f * (r * 0.3f) + s * (k * r * 0.12f), r * 0.07f, new Rgba(0.34f, 0.38f, 0.48f, on));
                for (int j = -1; j <= 1; j++)
                    Circle(c + f * (j * r * 0.24f) - s * (k * r * 0.12f), r * 0.045f, new Rgba(0.9f, 0.94f, 1f, on), 12);
                V2 g = c + f * (r * (0.7f * glint - 0.35f));
                Line(g - s * (r * 0.2f), g + s * (r * 0.2f), 1.6f, Rgba.White.WithAlpha(on * 0.8f * Mathf.Sin(glint * MathX.Pi)));
            }
        }

        /// A chain of flat links from `a`, `n` long, trailing `dir` and swinging.
        void ThugChain(V2 a, V2 dir, int n, float link, float swing)
        {
            V2 p = a;
            float ang = dir.Angle;
            for (int k = 0; k < n; k++)
            {
                ang += swing * 0.22f;
                V2 d = V2.FromAngle(ang), c = p + d * (link * 0.5f);
                bool flat = k % 2 == 0;
                Oval(c, link * 0.72f + 0.9f, (flat ? link * 0.46f : link * 0.24f) + 0.9f, ang, RioterInk);
                Oval(c, link * 0.72f, flat ? link * 0.46f : link * 0.24f, ang, RioterChain);
                if (flat)
                    Oval(c, link * 0.36f, link * 0.16f, ang, RioterInk);
                p += d * (link * 0.95f);
            }
        }

        /// An arc on its `k` side, from `a0` to `a1` measured from straight ahead round that side.
        void ThugArc(ThugPose q, float k, V2 c, float R, float w, Rgba col, float a0, float a1) => Arc(c, R, w, col, 16, q.Rot - k * a0, -k * (a1 - a0));

        /// Swollen veins branching over a shoulder.
        void ThugVein(V2 c, V2 outw, float r, Rgba col)
        {
            V2 n = outw.Orthogonal();
            Line(c - n * (r * 0.22f), c + outw * (r * 0.06f), 1.5f, col);
            Line(c + outw * (r * 0.06f), c + n * (r * 0.24f) + outw * (r * 0.02f), 1.5f, col);
            Line(c + outw * (r * 0.06f), c + n * (r * 0.05f) + outw * (r * 0.2f), 1.2f, col);
        }

        static readonly byte[] ThugSegs = { 0x77, 0x24, 0x5D, 0x6D, 0x2E, 0x6B, 0x7B, 0x25, 0x7F, 0x6F };  // top, up-left, up-right, mid, low-left, low-right, bottom

        /// Its back's art is drawn the way up you'd read it on screen: 1 facing up, -1 facing down (coming at you from above).
        static float ThugUpright(ThugPose q) => q.Look.Y > 0.05f ? -1f : 1f;

        /// A two-digit inmate number stencilled across the back.
        void ThugNumber(int n, V2 c, ThugPose q, float h, Rgba col)
        {
            float u = ThugUpright(q);
            V2 up = q.F * (u * h * 0.5f), rt = q.S * (u * h * -0.26f);  // (its right hand side is -S)
            for (int k = 0; k < 2; k++)
            {
                V2 m = c + rt * (k == 0 ? -1.6f : 1.6f);
                int g = ThugSegs[k == 0 ? n / 10 % 10 : n % 10];
                float w = h * 0.17f;
                if ((g & 1) != 0) Line(m + up - rt, m + up + rt, w, col);
                if ((g & 2) != 0) Line(m + up - rt, m - rt, w, col);
                if ((g & 4) != 0) Line(m + up + rt, m + rt, w, col);
                if ((g & 8) != 0) Line(m - rt * (g == 0x6D ? 0.2f : 1f), m + rt, w, col);  // (a 3's middle bar is short)
                if ((g & 16) != 0) Line(m - rt, m - up - rt, w, col);
                if ((g & 32) != 0) Line(m + rt, m - up + rt, w, col);
                if ((g & 64) != 0) Line(m - up - rt, m - up + rt, w, col);
            }
        }
    }
}
