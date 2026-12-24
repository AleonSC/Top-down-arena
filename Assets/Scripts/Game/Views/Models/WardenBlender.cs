using UnityEngine;

namespace Arena
{
    /// The Warden made in Blender (Docs/BlenderModels.md; Tools/Blender/warden.py, drawn by BlenderModel.cs) in the 3D view, a trial in place
    /// of the figure built in code (MsWarden, SculptedRulers.cs), with the same poses and reach. Beside those poses: he leans and turns
    /// from the waist into each move, his elbows bend in one piece, his coat streams. F1, World: Blender Warden switches between the two.
    public partial class ArenaApp
    {
        static bool wardenBlenderRead, wardenBlender;

        internal static bool WardenBlender
        {
            get
            {
                if (!wardenBlenderRead)
                {
                    wardenBlenderRead = true;
                    wardenBlender = PlayerPrefs.GetInt("warden_blender", 1) != 0;
                }
                return wardenBlender;
            }
            set
            {
                wardenBlenderRead = true;
                wardenBlender = value;
                PlayerPrefs.SetInt("warden_blender", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        float wbLean, wbTwist, wbDrop, wbFlare, wbHem, wbT;  // (this frame's, for the parts that hang on the body and its coat)
        System.Func<Vector3, float, Vector3> wbSkirt;
        const float WbInside = -5f;  // his legs are drawn this much farther off than they are: always inside the coat

        /// A point of the upper body at rest, where the lean and the turn from the waist take it.
        Vector3 WbUp(Vector3 p)
        {
            float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((p.z - 19.5f) / 11.5f)), c = Mathf.Cos(wbLean * w), s = Mathf.Sin(wbLean * w), dz = p.z - 19f;
            float x = p.x * c + dz * s, z = 19f + dz * c - p.x * s, ct = Mathf.Cos(wbTwist), st = Mathf.Sin(wbTwist);
            return V3(x * ct - p.y * st, x * st + p.y * ct, z + wbDrop);
        }

        void BmWarden(BmModel m, Enemy e, WdPose pose, float k, float recoil, float crouch, float flare, float t)
        {
            int lv = BmLevel;
            bool kneel = pose == WdPose.Kneel;
            float b = kneel ? -9f : -crouch * 9f, hip = 18f + b;
            if (kneel)  // one knee down
            {
                BmLeg(m, lv, V3(0f, -5f, 8f), V3(14f, -7.4f, 4f), -1, 0f, -0.1f);
                Vector3 knee = V3(4.6f, 7.6f, 4.4f), ankle = V3(-6f, 8f, 3.6f), h0 = V3(0f, 5.6f, 9.5f);
                BmPlace(h0, knee - h0, V3(-1f, 0f, -0.4f)); BmDraw(m.Part("thigh", lv), 1f, WbInside);
                BmPlace(knee, ankle - knee, V3(0f, 0f, 1f)); BmDraw(m.Part("shin", lv), 1.3f, WbInside);
                BmPlace(ankle, V3(-1f, 0f, -0.1f), V3(0f, 0f, -1f)); BmDraw(m.Part("footR", lv), 1f, -14f);  // (tucked under the coat behind him)
            }
            else
                b += BmLegs(m, lv, e, hip);
            // how each move takes his back and shoulders: a lean from the waist, a turn (toward his right +)
            float lean = 0.02f * Mathf.Sin(t * 2.2f), twist = 0f, nod = -0.16f;  // (chin up)
            switch (pose)
            {
                case WdPose.Walk: lean += 0.04f + 0.34f * flare; break;
                case WdPose.Gun: lean += 0.12f - 0.16f * recoil; twist = 0.45f; break;
                case WdPose.Radio: twist = 0.12f; nod = -0.2f; break;
                case WdPose.Point: lean += 0.06f; twist = -0.28f; break;
                case WdPose.Cover: lean -= 0.14f; twist = 0.3f; nod = 0.24f; break;
                case WdPose.Shield: lean += 0.16f; break;
                case WdPose.WindUp: lean += 0.24f + 0.16f * flare; twist = 0.34f; nod = -0.24f; break;
                case WdPose.Slam: lean += Mathf.Lerp(-0.14f, 0.42f, k); twist = Mathf.Lerp(0.38f, -0.3f, k); break;
                case WdPose.Throw: lean += Mathf.Lerp(-0.16f, 0.26f, k); twist = Mathf.Lerp(0.42f, -0.34f, k); break;
                case WdPose.Kneel: lean += 0.2f; nod = 0.16f; break;
                case WdPose.Brace: lean += 0.14f; break;
                case WdPose.Spread: lean -= 0.05f + 0.13f * k; nod = -0.18f - 0.18f * k; break;
                case WdPose.Dazed: lean += 0.16f + 0.05f * Mathf.Sin(t * 5f); nod = 0.24f; break;
                case WdPose.Keys: twist = 0.24f; break;
            }
            wbLean = lean; wbTwist = twist; wbDrop = b; wbFlare = flare; wbT = t;
            wbHem = Mathf.Max(1.3f, 4.4f + b * 0.35f);

            if (wbSkirt == null)
                wbSkirt = BmWardenSkirt;
            BmRest(Vector3.zero); bmWarp = wbSkirt;
            BmDraw(m.Part("skirt", lv));
            BmPlace(V3(0f, 0f, b), V3(Mathf.Cos(twist), Mathf.Sin(twist), 0f), V3(0f, 0f, 1f));
            bmBend = lean; bmBendX = 0f; bmBendZ = 19f;
            BmDraw(m.Part("body", lv));
            // his head, on the collar, mostly level whatever his back does
            float pitch = lean * 0.45f + nod, yaw = twist * 0.25f + (pose == WdPose.Cover ? 0.25f : 0f), cp = Mathf.Cos(pitch);
            Vector3 neck = WbUp(V3(0.2f, 0f, 37f));
            BmPlace(neck, V3(cp * Mathf.Cos(yaw), cp * Mathf.Sin(yaw), -Mathf.Sin(pitch)), V3(0f, 0f, 1f));
            bmO = neck - (bmX * 0.2f + bmZ * 37f);
            BmDraw(m.Part("head", lv), 1f, 0.6f);

            MsWardenHands(pose, k, recoil, b, t, out Vector3 L, out Vector3 R);
            Vector3 up = V3(0f, 0f, 1f), aim = V3(1f, 0f, 0f), pumpAt = Vector3.zero;
            if (pose == WdPose.Gun)  // both hands on the shotgun: the left on its pump
            {
                R = V3(4.6f - recoil * 4f, 9.4f, 25.5f + b);
                aim = V3(1f, -0.17f - 0.04f * k, 0.03f + 0.10f * recoil).normalized;
                pumpAt = R + aim * (18.6f - 5f * k);
                L = pumpAt - up * 1.2f;
            }
            else if (pose == WdPose.Spin)
                aim = V3(0f, 1f, 0f);
            Vector3 tool = pose == WdPose.Gun || pose == WdPose.Throw || pose == WdPose.Shield ? up
                : pose == WdPose.Spin ? V3(0f, -1f, 0.1f) : pose == WdPose.Point ? V3(1f, -0.18f, 0.1f) : pose == WdPose.WindUp ? V3(-0.85f, 0.4f, 0.45f)
                : pose == WdPose.Slam ? Vector3.Lerp(V3(-0.5f, 0.1f, 0.9f), V3(0.75f, 0f, -0.55f), k) : pose == WdPose.Dazed ? V3(0.7f, 0.2f, -0.6f)
                : pose == WdPose.Spread ? V3(0.4f, 0.4f, 0.8f) : V3(0.9f, 0.1f, 0.35f);
            tool = tool.normalized;
            bool baton = pose != WdPose.Gun && pose != WdPose.Shield && pose != WdPose.Throw, spin = pose == WdPose.Spin;
            bool open = pose == WdPose.Spread || pose == WdPose.Dazed || pose == WdPose.Cover || pose == WdPose.Slam || pose == WdPose.Point;  // (his left)
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 h = s > 0 ? R : L, sh = WbUp(V3(0f, s * 13f, 32f));
                BmArm(m.Part("arm", lv), sh, h, V3(-0.4f, s, -0.5f), out Vector3 end);
                bool flat = s < 0 ? open : pose == WdPose.Throw && k >= 0.85f;
                if (flat)
                    BmPlace(h, end, pose == WdPose.Cover ? V3(1f, 0f, 0.3f) : up);
                else
                {
                    Vector3 grip = s > 0 ? (spin ? aim : pose == WdPose.Gun ? V3(-0.35f, 0f, 1f) : tool) : spin ? tool : pose == WdPose.Gun ? aim : up;
                    grip = grip.normalized;
                    Vector3 ahead = end - grip * Vector3.Dot(end, grip);
                    if (ahead.sqrMagnitude < 0.04f)
                        ahead = V3(0f, 0f, -1f) + grip * grip.z;
                    BmPlace(h, ahead, grip);
                }
                BmDraw(m.Part((flat ? "palm" : "fist") + (s > 0 ? "R" : "L"), lv), 1f, 0.4f);
            }
            if (pose == WdPose.Gun || spin)
            {
                BmPlace(R, aim, up); BmDraw(m.Part("gun", lv));
                BmPlace(spin ? R + aim * 18.6f : pumpAt, aim, up); BmDraw(m.Part("pump", lv));
                if (!spin)
                    MsMuzzle(R + aim * 35f + up * 2.6f, aim, up, recoil);
            }
            if (baton)
            {
                Vector3 h = spin ? L : R, tip = h + tool * 20f;
                BmPlace(h, tool, up); BmDraw(m.Part("baton", lv));
                float lit = pose == WdPose.Point || spin || pose == WdPose.WindUp || pose == WdPose.Slam ? 1f : 0.6f;
                MsGlow(tip.x, tip.y, tip.z, 5f, 5f, 5f, WdTip.WithAlpha(0.26f * lit));
            }
            if (pose == WdPose.Radio)
            {
                BmPlace(L + V3(0.6f, 0f, 1.6f), V3(0.8f, -0.6f, 0f), V3(0f, -0.12f, 1f)); BmDraw(m.Part("radio", lv));
                MsRadioCall(L + V3(1f, -2.8f, 17f), t);
            }
            if (pose == WdPose.Throw && k < 0.85f)
            {
                BmPlace(R + V3(0f, 0f, 1.5f), V3(1f, 0f, 0f), up); BmDraw(m.Part("can", lv));
            }
            BmWardenKeys(m, lv, pose == WdPose.Keys ? L + V3(3.4f, 0f, -2.2f) : V3(-8.8f - 2.5f * flare, 11.8f * (1f + 0.18f * flare), 15.8f + b + 1.5f * flare), pose == WdPose.Keys ? 1.6f : 0.9f,
                pose == WdPose.Keys ? k * 0.9f + Mathf.Sin(t * 14f) * 0.25f : Mathf.Sin(t * 3.1f) * 0.3f + flare * Mathf.Sin(t * 20f) * 0.4f);
            if (pose == WdPose.Shield)
                MsWardenShield(e, b);
            if (pose == WdPose.Dazed)
                for (int i = 0; i < 4; i++)
                {
                    Vector3 p = MsRound(t * 6f + i * MathX.Tau / 4f, 13f, 60f + b);
                    MsGlow(p.x, p.y, p.z, 1.6f, 1.6f, 1.6f, new Rgba(1f, 0.95f, 0.6f));
                }
        }

        /// The greatcoat's skirts: from the belt to the shins, stirring, streaming back as he dashes, folded lower as he crouches.
        Vector3 BmWardenSkirt(Vector3 p, float w)
        {
            float r = Mathf.Sqrt(p.x * p.x + p.y * p.y), back = r < 0.01f ? 0.5f : 0.5f - 0.5f * p.x / r, side = r < 0.01f ? 0f : p.y / r;
            float wave = Mathf.Sin(wbT * (3f + wbFlare * 13f) + side * 3f + back * 4f + w * 1.5f) * (0.35f + 1.2f * wbFlare) * w, far = Mathf.Pow(w, 1.3f);
            float top = 18.6f + wbDrop, wide = 1f - wbDrop * 0.012f * w, knees = -wbDrop * 2.6f * w * (1f - w) * Mathf.Max(0f, 1f - 2f * back);  // (his knees push it out as he crouches)
            return V3(p.x * wide * (1f + 0.25f * wbFlare * w) + knees - back * wbFlare * 11f * far + wave * p.x / Mathf.Max(1f, r), p.y * wide * (1f + 0.35f * wbFlare * w) + wave * side,
                Mathf.Lerp(top, wbHem, w) + (p.z - (18.6f - 14.2f * w)) + wbFlare * 6f * back * far);
        }

        void BmWardenKeys(BmModel m, int lv, Vector3 c, float s, float jangle)
        {
            BmPlace(c, V3(1f, 0f, 0f), V3(0f, 0f, 1f)); bmScale = s;
            BmDraw(m.Part("ring", lv));
            for (int i = 0; i < 3; i++)
            {
                float a = -1.57f + jangle + (i - 1) * 0.45f;
                Vector3 d = MsArcYZ(a, 1f);
                BmPlace(c + d * (2.8f * s), V3(1f, 0f, 0.1f * i), -d); bmScale = s;
                BmDraw(m.Part("key", lv));
            }
        }

        /// Two legs walking as MsLegs has them; how far the body bobs with the step.
        float BmLegs(BmModel m, int lv, Enemy e, float hip)
        {
            const float stride = 9f, gap = 6.6f;
            MsWalk(e, out float swing, out float amt, out V2 mv);
            for (int s = -1; s <= 1; s += 2)
            {
                float k = swing * s * stride * amt, up = Mathf.Max(0f, Mathf.Cos(swing * 1.57f)) * (s * swing > 0f ? 3f : 0f) * amt;
                BmLeg(m, lv, V3(0f, s * gap * 0.8f, hip), V3(mv.X * k, s * gap * 1.1f + mv.Y * k, 4f + up), s, up * 0.09f, s * 0.14f);
            }
            return Mathf.Abs(swing) * amt * 1.3f;
        }

        /// One leg from the hip to the ankle, its knee ahead; the foot's toes down by `pitch`, turned out by `yaw`.
        void BmLeg(BmModel m, int lv, Vector3 hip, Vector3 foot, int side, float pitch, float yaw)
        {
            Vector3 d = foot - hip, ahead = V3(1f, 0.12f * side, 0f);
            float dist = Mathf.Max(0.1f, d.magnitude), half = Mathf.Max(7.5f, dist * 0.505f);
            Vector3 dir = d / dist, bend = (ahead - dir * Vector3.Dot(ahead, dir)).normalized;
            Vector3 knee = (hip + foot) * 0.5f + bend * Mathf.Sqrt(Mathf.Max(0f, half * half - dist * dist * 0.25f));
            BmPlace(hip, knee - hip, -bend); BmDraw(m.Part("thigh", lv), half / 7.5f, WbInside);
            BmPlace(knee, foot - knee, -bend); BmDraw(m.Part("shin", lv), half / 7.5f, WbInside);
            BmPlace(foot, V3(Mathf.Cos(yaw), Mathf.Sin(yaw), -pitch), V3(0f, 0f, 1f)); BmDraw(m.Part(side > 0 ? "footR" : "footL", lv));
        }
    }
}
