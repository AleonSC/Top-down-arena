using UnityEngine;

namespace Arena
{
    /// MOCKUPS, not in the game yet: four new top-down looks for the Thug, for the owner to pick from. `ThugLook` 0 (the
    /// default) keeps today's body (PrisonLook.cs DrawThugBody); 1 Heavyweight, 2 Yard King, 3 Iron Yard, 4 Solitary.
    /// They share one pose (ThugPoseOf: boots stepping, shoulders rolling, the whole torso turning into the punch, forearms
    /// up when braced) and two-tone shading lit from the top left; each has its own torso, fists, head and way of showing
    /// rage. The floor tells (punch wedge, charge lane) and all timings stay as they are. Preview: Tools/Preview/ShotThugLooks.cs.
    public partial class ArenaApp
    {
        public static int ThugLook;

        static readonly V2 ThugSun = new V2(-0.5f, -0.86f);  // where the light comes from (up is -y)
        static readonly Rgba ThugFlush = new Rgba(1f, 0.3f, 0.2f), ThugBoot = new Rgba(0.66f, 0.47f, 0.31f), ThugShade = new Rgba(0.3f, 0.1f, 0.2f),
            ThugInkBlue = new Rgba(0.16f, 0.24f, 0.45f), ThugGold = new Rgba(1f, 0.8f, 0.3f), ThugCanvas = new Rgba(0.88f, 0.84f, 0.73f),
            ThugLeather = new Rgba(0.5f, 0.3f, 0.18f), ThugHawk = new Rgba(1f, 0.33f, 0.2f), ThugIron = new Rgba(0.33f, 0.35f, 0.41f);

        /// Where everything is this frame. F/S: ahead and to its right, turned with the torso (which swings into the punch).
        sealed class ThugPose
        {
            public V2 Pos, F, S, C, Look, LookS;                    // C: the middle of the shoulders; Look: where the head faces
            public readonly V2[] Shoulder = new V2[2], Elbow = new V2[2], Fist = new V2[2];
            public float R, Rot, Step, Wind, Ext, Brace, Rage, Hit, T;
        }

        readonly ThugPose thugPose = new ThugPose();

        Rgba ThugTone(Rgba c, ThugPose q) => c.Mix(Rgba.White, q.Hit);
        Rgba ThugSkinOf(ThugPose q) => ThugTone(RioterSkin.Mix(ThugFlush, 0.42f * q.Rage), q);

        ThugPose ThugPoseOf(Enemy e, V2 pos, float r, float t)
        {
            var q = thugPose;
            q.T = t; q.R = r; q.Pos = pos;
            q.Step = Mathf.Sin(t * 5f + e.Id * 1.7f);
            q.Wind = Game.PunchWindT(e);
            float j = Game.PunchJabT(e);
            q.Ext = j < 0f ? 0f : 1f - Mathf.Max(0f, j - 0.6f) * 1.5f;
            q.Brace = !Game.ThugArmored(e) ? 0f : e.LarderStage == Game.ThugAiming ? Mathf.Clamp01(Game.ChargeBuildT(e) * 5f) : 1f;
            q.Rage = Game.BruteRage(e);
            q.Hit = e.Flash > 0f || JuiceFlash(e) ? 0.65f * HitFlashMix(e) : 0f;  // (the whole body flashes, so softer than a one-part one)
            if (q.Wind > 0f || q.Ext > 0f || q.Brace > 0f)
                q.Step = 0f;  // planted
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
                V2 el = sh + q.S * (k * r * 0.36f) + q.F * (r * (0.36f - 0.1f * k * q.Step));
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

        void DrawThugLook(Enemy e, V2 pos, float r, Rgba col, float t)
        {
            var q = ThugPoseOf(e, pos, r, t);
            ThugLegs(q);
            switch (ThugLook)
            {
                case 1: DrawThugHeavyweight(e, q, col); break;
                case 2: DrawThugYardKing(e, q); break;
                case 3: DrawThugIronYard(e, q, col); break;
                default: DrawThugSolitary(e, q); break;
            }
            if (q.Brace > 0f)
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
                float reach = 0.88f * k * q.Step + (q.Wind + q.Ext > 0f ? -0.42f * k : 0f) + (q.Brace > 0f ? (k > 0 ? -0.75f : 0.3f) * q.Brace : 0f);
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

        // --- 1 Heavyweight: today's Thug, finished ---

        void DrawThugHeavyweight(Enemy e, ThugPose q, Rgba col)
        {
            float r = q.R;
            Rgba skin = ThugSkinOf(q), dark = skin.Mix(ThugShade, 0.4f), tape = ThugTone(ThugTape, q), knuckle = tape.Mix(new Rgba(0.75f, 0.12f, 0.1f), 0.25f + 0.6f * q.Rage);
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
                    ThugBand(b, c, 0.5f + k * 0.13f, r * 0.21f, 1.1f, new Rgba(0.62f, 0.58f, 0.5f));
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
            ThugNumber(10 + e.Id * 37 % 90, q.C - q.F * (r * 0.2f), q, r * 0.44f, RioterNumber);
            ThugPauldrons(q);
            V2 h = ThugHead(q, skin);
            Circle(h - q.Look * (r * 0.05f), r * 0.21f, new Rgba(0.35f, 0.25f, 0.22f, 0.28f), 24);  // stubble
            Line(h - q.Look * (r * 0.14f) - q.LookS * (r * 0.16f), h + q.Look * (r * 0.1f) - q.LookS * (r * 0.06f), 1.2f, dark);  // a scar
        }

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

        // --- 2 Yard King: shirtless, a skull across its back that burns as it enrages, a red mohawk, chained fists ---

        void DrawThugYardKing(Enemy e, ThugPose q)
        {
            float r = q.R;
            Rgba skin = ThugSkinOf(q), dark = skin.Mix(ThugShade, 0.42f), suit = ThugTone(ThugJumpsuit, q);
            float burn = q.Rage * (0.8f + 0.2f * Mathf.Sin(q.T * (6f + 8f * q.Rage)));
            Rgba ink = ThugInkBlue.Mix(new Rgba(1f, 0.16f, 0.08f), burn).WithAlpha(0.88f);
            Arc(q.C - q.F * (r * 0.5f), r * 0.4f, 1.6f, suit.Mix(ThugShade, 0.5f), 16, q.Rot + MathX.Pi - 0.9f, 1.8f);  // the jumpsuit, rolled down to its waist
            for (int i = 0; i < 2; i++)
            {
                ThugBareArm(q, i, skin);
                V2 b = q.Elbow[i], c = q.Fist[i];
                for (int k = 0; k < 4; k++)
                {   // barbed wire round the forearms
                    V2 at = V2.Lerp(b, c, 0.08f + 0.1f * k), d = (c - b).Normalized(), n = d.Orthogonal();
                    Line(at - n * (r * 0.23f), at + d * (r * 0.1f) + n * (r * 0.23f), 1.2f, ink);
                }
                ThugFist(q, i, 1.05f, skin, skin);
                V2 dir = (c - b).Normalized(), nn = dir.Orthogonal();
                for (int k = 0; k < 5; k++)
                {   // chain wound round the knuckles
                    V2 at = c + dir * (r * 0.1f) + nn * (r * (0.34f - 0.17f * k));
                    Oval(at, r * 0.16f + 0.9f, r * 0.1f + 0.9f, dir.Angle + (k % 2 == 0 ? 0.35f : -0.35f), RioterInk);
                    Oval(at, r * 0.16f, r * 0.1f, dir.Angle + (k % 2 == 0 ? 0.35f : -0.35f), ThugTone(RioterChain, q));
                    Oval(at, r * 0.07f, r * 0.03f, dir.Angle, RioterInk);
                }
                ThugBand(b, c, 0.62f, r * 0.25f, 5f, RioterInk);
                ThugBand(b, c, 0.62f, r * 0.23f, 3f, ThugTone(RioterChain, q));
                float side = i == 0 ? -1f : 1f;
                ThugChain(V2.Lerp(b, c, 0.62f) + q.S * (side * r * 0.24f), q.S * side - q.F * (0.7f + 1.2f * q.Ext), 4, r * 0.2f, side * (-0.7f + 0.8f * q.Step * side));
            }
            ThugOval(q.C, r * 0.72f, r * 1.02f, q.Rot, skin);
            float up = ThugUpright(q);
            V2 sk = q.C - q.F * (r * (up > 0f ? 0.14f : 0.24f)), U = q.F * up;  // U: the tattoo's up
            for (int k = -1; k <= 1; k += 2)
            {   // the lats, then the wings spread either side of the skull
                ThugArc(q, k, q.C + q.S * (k * r * 0.42f) - q.F * (r * 0.06f), r * 0.46f, 1.6f, dark, 1.5f, 2.8f);
                for (int j = 0; j < 4; j++)
                {
                    V2 root = sk + U * (r * (0.14f - 0.11f * j)) + q.S * (k * r * 0.24f), end = root + q.S * (k * r * (0.46f - 0.09f * j)) + U * (r * (0.16f - 0.13f * j));
                    ThugTaper(root, end, r * 0.06f, r * 0.02f, ink);
                }
            }
            Circle(sk + U * (r * 0.06f), r * 0.27f, ink, 28);  // the skull
            Line(sk - U * (r * 0.14f), sk - U * (r * 0.36f), r * 0.3f, ink);
            Rgba hole = skin.Mix(new Rgba(1f, 0.95f, 0.55f), burn);
            for (int k = -1; k <= 1; k += 2)
                Circle(sk + q.S * (k * r * 0.115f) + U * (r * 0.01f), r * 0.085f, hole, 16);
            Line(sk - U * (r * 0.11f), sk - U * (r * 0.18f), r * 0.06f, hole);
            for (int k = -1; k <= 1; k++)
                Line(sk - U * (r * 0.26f) + q.S * (k * r * 0.085f), sk - U * (r * 0.38f) + q.S * (k * r * 0.085f), 1.2f, hole);
            for (int i = 0; i < 2; i++)
                ThugOval(q.Shoulder[i], r * 0.4f, r * 0.35f, q.Rot, skin);
            ThugPauldrons(q);
            V2 h = ThugHead(q, skin);
            Arc(h - q.Look * (r * 0.08f), r * 0.36f, 3.4f, RioterInk, 24, q.Look.Angle + MathX.Pi - 1.15f, 2.3f);  // a gold chain round the neck
            Arc(h - q.Look * (r * 0.08f), r * 0.36f, 2f, ThugTone(ThugGold, q), 24, q.Look.Angle + MathX.Pi - 1.15f, 2.3f);
            Rgba hawk = ThugTone(ThugHawk, q);
            V2 fr = h + q.Look * (r * 0.22f), bk = h - q.Look * (r * 0.34f);  // the mohawk, spiky down both sides
            ThugLimbInk(fr, bk, r * 0.09f, r * 0.11f);
            for (int j = 0; j < 4; j++)
                for (int k = -1; k <= 1; k += 2)
                {
                    V2 at = V2.Lerp(fr, bk, 0.12f + 0.27f * j);
                    V2 tip = at + q.LookS * (k * r * 0.2f) - q.Look * (r * 0.12f);
                    SetColor(RioterInk);
                    Tri(at + q.Look * (r * 0.1f), tip + (tip - at) * 0.22f, at - q.Look * (r * 0.14f));
                    SetColor(hawk.Mix(ThugShade, k > 0 ? 0.3f : 0f));
                    Tri(at + q.Look * (r * 0.06f), tip, at - q.Look * (r * 0.09f));
                }
            ThugLimb(fr, bk, r * 0.09f, r * 0.11f, hawk);
        }

        // --- 3 Iron Yard: the prison gym. Dumbbell fists, a lifting belt, weight plates on its back that swing onto its shoulders to charge ---

        void DrawThugIronYard(Enemy e, ThugPose q, Rgba col)
        {
            float r = q.R;
            Rgba skin = ThugSkinOf(q), dark = skin.Mix(ThugShade, 0.4f), top = col.Mix(new Rgba(0.12f, 0.13f, 0.2f), 0.55f), belt = ThugTone(ThugLeather, q);
            for (int i = 0; i < 2; i++)
            {
                ThugBareArm(q, i, skin);
                V2 b = q.Elbow[i], c = q.Fist[i], d = (c - b).Normalized(), n = d.Orthogonal();
                ThugBand(b, c, 0.5f, r * 0.24f, r * 0.26f, RioterInk);  // a sweatband
                ThugBand(b, c, 0.5f, r * 0.22f, r * 0.19f, ThugTone(ThugHawk, q));
                float hot = i == 1 ? Mathf.Max(q.Wind * (0.55f + 0.35f * Mathf.Sin(q.T * 30f)), q.Ext * 0.8f) : 0f;
                if (hot > 0.02f)
                    Circle(c, r * 0.86f, PunchTell.WithAlpha(0.28f * hot), 28);
                Rgba iron = ThugTone(ThugIron.Mix(ThugPlate, 0.4f), q).Mix(PunchTell, hot * 0.8f);
                for (int k = -1; k <= 1; k += 2)
                {   // the dumbbell's heads, either side of the fist
                    V2 hd = c + n * (k * r * 0.46f) + d * (r * 0.04f);
                    ThugHex(hd, d, n, r * 0.33f + RioterInkW, r * 0.18f + RioterInkW, RioterInk);
                    ThugHex(hd, d, n, r * 0.33f, r * 0.18f, iron.Mix(ThugShade, 0.4f));
                    ThugHex(hd + ThugSun * (r * 0.035f), d, n, r * 0.27f, r * 0.13f, iron);
                    Line(hd - d * (r * 0.16f) + ThugSun * (r * 0.09f), hd + d * (r * 0.16f) + ThugSun * (r * 0.09f), 1.4f, new Rgba(0.75f, 0.8f, 0.9f, 0.75f));
                }
                ThugFist(q, i, 0.86f, skin, skin);
            }
            ThugOval(q.C - q.F * (r * 0.66f), r * 0.48f, r * 0.76f, q.Rot, ThugTone(ThugJumpsuit, q));
            ThugOval(q.C - q.F * (r * 0.48f), r * 0.42f, r * 0.78f, q.Rot, belt);  // the lifting belt, high on the hips
            ThugOval(q.C, r * 0.72f, r * 1.02f, q.Rot, skin);
            Oval(q.C - q.F * (r * 0.1f), r * 0.58f, r * 0.62f, q.Rot, top.Mix(ThugShade, 0.4f));  // a dark stringer vest
            Oval(q.C - q.F * (r * 0.11f) + ThugSun * (r * 0.04f), r * 0.53f, r * 0.56f, q.Rot, top);
            Oval(q.C + q.F * (r * 0.42f), r * 0.3f, r * 0.4f, q.Rot, skin);
            for (int i = 0; i < 2; i++)
            {
                ThugOval(q.Shoulder[i], r * 0.4f, r * 0.35f, q.Rot, skin);
                if (q.Rage > 0.3f)
                    ThugVein(q.Shoulder[i], q.S * (i == 0 ? -1f : 1f), r, ThugFlush.WithAlpha((q.Rage - 0.3f) * 1.2f));
            }
            float b2 = q.Brace * q.Brace * (3f - 2f * q.Brace);
            for (int i = 0; i < 2; i++)
            {   // two plates stacked on its back like a shell, parting onto the shoulders to charge
                float k = i == 0 ? -1f : 1f;
                V2 rest = q.C - q.F * (r * (0.2f - 0.05f * i)) + q.S * (r * (0.05f * k + 0.05f * q.Step * i));
                V2 at = V2.Lerp(rest, q.Shoulder[i] + q.S * (k * r * 0.08f), b2);
                ThugLine(q.C + q.F * (r * 0.34f) + q.S * (k * r * 0.4f), at + q.S * (k * r * 0.3f) + q.F * (r * 0.3f), q);  // the straps they hang by
                ThugWeight(at, r * (0.56f - 0.04f * b2), q, k * (0.5f + 2.6f * b2), b2);
            }
            V2 h = ThugHead(q, skin);
            Arc(h, r * 0.265f, r * 0.09f + 2f, RioterInk, 28, q.Look.Angle + 0.6f, MathX.Tau - 1.2f);  // a red headband
            Arc(h, r * 0.265f, r * 0.09f, ThugTone(ThugHawk, q), 28, q.Look.Angle + 0.6f, MathX.Tau - 1.2f);
            Line(h - q.Look * (r * 0.16f), h + q.Look * (r * 0.02f), 1.2f, dark);
        }

        /// The chain a plate hangs by.
        void ThugLine(V2 a, V2 b, ThugPose q)
        {
            Line(a, b, 3.6f, RioterInk);
            DashedLine(a, b, 2f, RioterChain);
        }

        /// A six-sided dumbbell head seen from above: `a` half its length along d, `b` half its thickness along n.
        void ThugHex(V2 c, V2 d, V2 n, float a, float b, Rgba col)
        {
            SetColor(col);
            Quad(c + d * a + n * (b * 0.55f), c + d * (a * 0.7f) + n * b, c + d * (a * 0.7f) - n * b, c + d * a - n * (b * 0.55f));
            Quad(c + d * (a * 0.7f) + n * b, c - d * (a * 0.7f) + n * b, c - d * (a * 0.7f) - n * b, c + d * (a * 0.7f) - n * b);
            Quad(c - d * (a * 0.7f) + n * b, c - d * a + n * (b * 0.55f), c - d * a - n * (b * 0.55f), c - d * (a * 0.7f) - n * b);
        }

        /// A barbell plate: rim, dished face, its lettering, an orange ring and the hole. `lit` 1 when it's armour.
        void ThugWeight(V2 c, float R, ThugPose q, float turn, float lit)
        {
            Rgba iron = ThugTone(ThugIron.Mix(ThugPlate, 0.25f + 0.45f * lit), q);
            ThugOval(c, R, R, 0f, iron, RioterInkW * 1.2f, 0.45f);
            Circle(c, R * 0.72f, iron.Mix(RioterInk, 0.42f), 28);
            Circle(c - ThugSun * (R * 0.05f), R * 0.66f, iron.Mix(RioterInk, 0.2f), 28);
            float a = q.Rot + turn;
            for (int k = 0; k < 2; k++)
                Arc(c, R * 0.52f, R * 0.13f, RioterNumber.WithAlpha(0.85f), 12, a + k * MathX.Pi - 0.55f, 1.1f);
            Arc(c, R * 0.84f, R * 0.12f, ThugTone(ThugJumpsuit, q).Mix(ThugShade, 0.12f), 36);  // its painted ring
            Circle(c, R * 0.24f, iron.Mix(Rgba.White, 0.3f), 20);
            Circle(c, R * 0.13f, RioterInk, 16);
            if (lit > 0f)
                Arc(c, R * 0.92f, 1.6f, Rgba.White.WithAlpha(0.8f * lit), 14, q.T * 5f, 1.4f);
        }

        // --- 4 Solitary: a straitjacket whose straps snap one by one as it loses health, a steel muzzle, sleeves torn at the fists ---

        void DrawThugSolitary(Enemy e, ThugPose q)
        {
            float r = q.R;
            Rgba skin = ThugSkinOf(q), cloth = ThugTone(ThugCanvas, q), seam = cloth.Mix(ThugShade, 0.42f), strap = ThugTone(ThugLeather, q), steel = ThugTone(ThugPlate, q);
            for (int i = 0; i < 2; i++)
            {
                V2 a = q.Shoulder[i], b = q.Elbow[i], c = q.Fist[i], d = (c - b).Normalized(), n = d.Orthogonal();
                float side = i == 0 ? -1f : 1f;
                ThugLimbInk(a, b, r * 0.33f, r * 0.27f);
                ThugLimbInk(b, c, r * 0.29f, r * 0.24f);
                ThugLimb(a, b, r * 0.33f, r * 0.27f, cloth);
                ThugLimb(b, V2.Lerp(b, c, 0.72f), r * 0.29f, r * 0.27f, cloth);
                ThugBand(a, b, 0.7f, r * 0.24f, 1.2f, seam);
                ThugBand(b, c, 0.14f, r * 0.27f, 1.2f, seam);
                ThugBand(b, c, 0.34f, r * 0.28f, r * 0.2f, RioterInk);  // a strap round the forearm, its end trailing
                ThugBand(b, c, 0.34f, r * 0.27f, r * 0.13f, strap);
                ThugTail(V2.Lerp(b, c, 0.34f) + q.S * (side * r * 0.27f), q.S * side - q.F * (0.9f + q.Ext + q.Brace), r * 0.62f, q, side, strap, steel);
                for (int k = -1; k <= 1; k++)
                {   // the cuff, torn into points round the fist
                    V2 at = V2.Lerp(b, c, 0.7f) + n * (k * r * 0.17f);
                    SetColor(cloth.Mix(ThugShade, k == 0 ? 0f : 0.2f));
                    Tri(at - n * (r * 0.1f), at + n * (r * 0.1f), at + d * (r * 0.24f));
                }
                ThugFist(q, i, 1.12f, skin, skin.Mix(new Rgba(0.8f, 0.15f, 0.12f), 0.15f));
                Rgba wrap = i == 1 ? cloth.Mix(PunchTell, q.Wind * 0.5f) : cloth;
                for (int k = 0; k < 2; k++)
                {   // strips of the canvas wound round the hand
                    V2 at = c - d * (r * (0.2f - 0.19f * k)), tilt = d * (r * 0.05f * (k == 0 ? 1f : -1f));
                    Line(at - n * (r * 0.44f) - tilt, at + n * (r * 0.44f) + tilt, r * 0.14f + 1.6f, RioterInk);
                    Line(at - n * (r * 0.44f) - tilt, at + n * (r * 0.44f) + tilt, r * 0.14f, wrap);
                }
            }
            ThugOval(q.C, r * 0.73f, r * 1.03f, q.Rot, cloth);
            float tear = Mathf.Clamp01(q.Rage * 1.15f);
            if (tear > 0.05f)
            {   // the canvas splitting down its back, the flushed skin showing through
                V2 top = q.C + q.F * (r * 0.32f), low = q.C - q.F * (r * 0.7f), mid = q.C - q.F * (r * 0.16f);
                for (int pass = 0; pass < 2; pass++)
                {
                    float w = r * (0.06f + 0.5f * tear) - pass * 1.6f;
                    SetColor(pass == 0 ? RioterInk : skin.Mix(ThugFlush, 0.25f));
                    V2 a1 = mid + q.F * (r * 0.14f), a2 = mid - q.F * (r * 0.14f);  // a jagged diamond
                    Quad(top, a1 + q.S * w, a2 + q.S * (w * 0.72f), low);
                    Quad(top, a1 - q.S * (w * 0.76f), a2 - q.S * w, low);
                }
                Line(top - q.F * (r * 0.08f), low + q.F * (r * 0.1f), 1.4f, skin.Mix(ThugShade, 0.45f));
            }
            else
                Line(q.C + q.F * (r * 0.3f), q.C - q.F * (r * 0.7f), 1.4f, seam);  // the closed back seam
            for (int j = 0; j < 3; j++)
            {   // three straps: the first snaps at a third of its health gone, then two thirds, the last near death
                V2 m = q.C + q.F * (r * (0.14f - 0.28f * j));
                float half = r * (j == 0 ? 0.78f : j == 1 ? 0.92f : 0.74f), snapAt = 0.24f + 0.28f * j;
                if (q.Rage < snapAt)
                {
                    float strain = Mathf.Clamp01((q.Rage - snapAt + 0.2f) * 5f) * 0.6f * Mathf.Sin(q.T * 40f + j);
                    V2 off = q.F * strain;
                    Line(m - q.S * half + off, m + q.S * half + off, r * 0.13f + 2f, RioterInk);
                    Line(m - q.S * half + off, m + q.S * half + off, r * 0.13f, strap);
                    ThugBuckle(m + q.S * (r * (j == 1 ? -0.22f : 0.22f)) + off, q, r, steel);
                }
                else
                    for (int k = -1; k <= 1; k += 2)
                    {   // snapped: two ends whipping about
                        V2 root = m + q.S * (k * half * 0.92f);
                        ThugTail(root, q.S * k - q.F * (0.5f + 0.35f * j), r * (0.5f + 0.06f * j), q, k * (j % 2 == 0 ? 1f : -1f), strap, k > 0 ? steel : strap);
                    }
            }
            for (int i = 0; i < 2; i++)
            {
                float k = i == 0 ? -1f : 1f;
                ThugOval(q.Shoulder[i], r * 0.41f, r * 0.36f, q.Rot, cloth);
                ThugArc(q, k, q.Shoulder[i], r * 0.27f, 1.2f, seam, -2.6f, -0.6f);  // the sleeve's stitching
            }
            Arc(q.C + q.F * (r * 0.56f), r * 0.4f, r * 0.15f + 2f, RioterInk, 22, q.Rot + MathX.Pi - 1.25f, 2.5f);  // the high collar
            Arc(q.C + q.F * (r * 0.56f), r * 0.4f, r * 0.15f, cloth, 22, q.Rot + MathX.Pi - 1.25f, 2.5f);
            ThugPauldrons(q);
            V2 h = ThugHead(q, skin);
            V2 f = q.Look, s = q.LookS;
            Line(h - f * (r * 0.28f), h + f * (r * 0.2f), r * 0.1f + 1.8f, RioterInk);  // the muzzle's harness over the skull
            Line(h - f * (r * 0.28f), h + f * (r * 0.2f), r * 0.1f, strap);
            Line(h - s * (r * 0.28f) - f * (r * 0.02f), h + s * (r * 0.28f) - f * (r * 0.02f), r * 0.1f + 1.8f, RioterInk);
            Line(h - s * (r * 0.28f) - f * (r * 0.02f), h + s * (r * 0.28f) - f * (r * 0.02f), r * 0.1f, strap);
            Oval(h + f * (r * 0.27f), r * 0.17f + RioterInkW, r * 0.24f + RioterInkW, f.Angle, RioterInk);  // the muzzle
            Oval(h + f * (r * 0.27f), r * 0.17f, r * 0.24f, f.Angle, steel.Mix(ThugShade, 0.3f));
            Oval(h + f * (r * 0.26f) + ThugSun * (r * 0.02f), r * 0.13f, r * 0.2f, f.Angle, steel);
            for (int k = -1; k <= 1; k++)
                Line(h + f * (r * 0.2f) + s * (k * r * 0.1f), h + f * (r * 0.4f) + s * (k * r * 0.08f), 1.3f, RioterInk);
            if (q.Rage > 0.5f)
                for (int k = 0; k < 3; k++)
                {   // breath steaming out of it
                    float u = Mathf.Repeat(q.T * 0.9f + k / 3f, 1f);
                    Circle(h + f * (r * (0.5f + 0.75f * u)) + s * (r * 0.26f * (k - 1) * u), r * (0.07f + 0.16f * u), new Rgba(1f, 0.9f, 0.86f, 0.42f * (1f - u) * (q.Rage - 0.3f)), 16);
                }
        }

        void ThugBuckle(V2 c, ThugPose q, float r, Rgba steel)
        {
            float a = r * 0.11f, b = r * 0.1f;
            SetColor(RioterInk);
            Quad(c + q.F * (a + 1.3f) + q.S * (b + 1.3f), c + q.F * (a + 1.3f) - q.S * (b + 1.3f), c - q.F * (a + 1.3f) - q.S * (b + 1.3f), c - q.F * (a + 1.3f) + q.S * (b + 1.3f));
            SetColor(steel);
            Quad(c + q.F * a + q.S * b, c + q.F * a - q.S * b, c - q.F * a - q.S * b, c - q.F * a + q.S * b);
            Line(c - q.S * (b * 0.6f), c + q.S * (b * 0.6f), 1.5f, RioterInk);
        }

        /// A loose strap end, whipping behind it, with a metal tip.
        void ThugTail(V2 root, V2 dir, float len, ThugPose q, float side, Rgba strap, Rgba tip)
        {
            const int n = 4;
            float ang = dir.Angle, w = q.R * 0.12f;
            for (int pass = 0; pass < 2; pass++)
            {
                V2 p = root;
                for (int k = 0; k < n; k++)
                {
                    float a = ang + side * 0.16f * k + 0.3f * (k + 1) / n * Mathf.Sin(q.T * 10f - k * 0.9f + side);  // (t*10: twice the stride, so it loops with it)
                    V2 to = p + V2.FromAngle(a) * (len / n);
                    Cap(p, to, pass == 0 ? w + 2f : w, pass == 0 ? RioterInk : k == n - 1 ? tip : strap);
                    p = to;
                }
            }
        }
    }
}
