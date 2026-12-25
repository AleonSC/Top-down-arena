using UnityEngine;

namespace Arena
{
    /// The standing bosses as sculpted figures in the 3D view (Docs/Models3D.md; the kit: Sculpt.cs), posed from the same state as their
    /// top-down looks:
    ///   Warden  a greatcoat and a peaked cap, his baton, shotgun, radio and keys (WardenBodyLook.cs)
    ///   Storm Herald  a hooded caller, rod spires on its shoulders, a crackling staff (HeraldBodyLook.cs)
    ///   Reapers of Dusk and Dawn, the Dual Reaper  torn cloaks and pointed scythes (ReaperBodyLook.cs)
    /// (In a figure's frame its right is y, so an angle there is its facing less the world's.)
    public partial class ArenaApp
    {
        float WardenFacing(Enemy e, float t)
        {
            if (WdMoves)
                return WdMotionOf(e, t).Face;  // (WardenMoves.cs)
            WardenPose(e, t, out float face, out _, out _, out _, out _, out float tilt);
            return face + tilt;
        }

        /// The Warden: a tall officer in a navy greatcoat with crimson trim, a pose for each move.
        void MsWarden(Enemy e, Rgba col, float t)
        {
            const float broad = 1.26f;
            if (WdMoves)
            {
                BmWardenMove(BmModel.Get("Warden"), e, WdMotionOf(e, t), t);  // (moves animated in Blender: WardenMoves.cs, WardenBlender.cs)
                return;
            }
            var pose = WardenPose(e, t, out _, out float k, out float recoil, out float crouch, out float flare, out _);
            var made = WardenBlender ? BmModel.Get("Warden") : null;
            if (made != null)
            {
                BmWarden(made, e, pose, k, recoil, crouch, flare, t);  // (the one made in Blender: WardenBlender.cs)
                return;
            }
            bool kneel = pose == WdPose.Kneel;
            Rgba coat = WdCoat.Mix(Rgba.White, 0.05f), lit = WdCoatLit, deep = WdCoat.Mix(MsBoot, 0.45f);
            float b = -crouch * 9f, hip = 18f + b;
            if (kneel)                                                                 // one knee down
            {
                b = -9f; hip = 10f;
                MsArm(V3(0f, -5f, hip), V3(12f, -7f, 4f), V3(0.6f, 0f, 1f), 18f, 4.4f, 3.8f, 3.4f, deep, deep);
                MsBlob(14f, -7f, 2.8f, 6f, 3.8f, 2.8f, MsBoot);
                MsLimb(V3(0f, 6f, hip), V3(5f, 8f, 3.4f), 4.4f, 3.8f, deep);
                MsLimb(V3(5f, 8f, 3.4f), V3(-10f, 8f, 3f), 3.8f, 3f, deep);
                MsBlob(-12f, 8f, 3f, 3f, 3.6f, 4.4f, MsBoot);
            }
            else
                b += MsLegs(e, hip, 6.6f, 3.9f, deep, deep, MsBoot);
            // the greatcoat: its skirts to the shin, open at the front, streaming back as he dashes; the torso
            msGloss = 0.12f;
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 8; i++)
                {
                    float a = s * (0.42f + i * 0.385f), bk = 0.5f - 0.5f * Mathf.Cos(a), w = Mathf.Sin(t * (4f + flare * 14f) + i * 1.1f + s) * (0.4f + 1.3f * flare);
                    MsE(V3(Mathf.Cos(a) * 9.4f, Mathf.Sin(a) * 11.6f, 18f + b), V3(Mathf.Cos(a) * (13f + flare * 4f) - bk * flare * 11f, Mathf.Sin(a) * (15f + flare * 6f) + w, Mathf.Max(1.5f, 5f + flare * 6f * bk + b * 0.3f + w * 0.5f)));
                }
                MsSheet(coat);
                m3Bias = 1f;
                for (int i = 0; i < 8; i++)                                              // its crimson hem
                {
                    float a = s * (0.42f + i * 0.385f), bk = 0.5f - 0.5f * Mathf.Cos(a), w = Mathf.Sin(t * (4f + flare * 14f) + i * 1.1f + s) * (0.4f + 1.3f * flare);
                    Vector3 lo = V3(Mathf.Cos(a) * (13.2f + flare * 4f) - bk * flare * 11f, Mathf.Sin(a) * (15.2f + flare * 6f) + w, Mathf.Max(1.5f, 5f + flare * 6f * bk + b * 0.3f + w * 0.5f));
                    MsE(Vector3.Lerp(lo, V3(Mathf.Cos(a) * 9.4f, Mathf.Sin(a) * 11.6f, 18f + b), 0.14f), lo);
                }
                MsSheet(WdTrim, 1f);
                m3Bias = 0f;
            }
            MsO(0f, 14f + b, 8.8f, 11f); MsO(0f, 19f + b, 8.6f, 10.8f); MsO(0.6f, 27f + b, 10f, 13.8f); MsO(0f, 33f + b, 7.6f, 12f); MsO(0f, 36.4f + b, 3.6f, 4.6f);
            MsLathe(coat, 18);
            m3Bias = 1f;
            MsO(0f, 16f + b, 9.7f, 11.9f); MsO(0f, 19.4f + b, 9.7f, 11.9f); MsLathe(MsBoot, 18);   // the belt
            MsBlob(3f, 0f, 27.4f + b, 8.4f, 10.4f, 7f, lit);                                          // the lit chest
            m3Bias = 2f;
            MsLimb(V3(7.4f, -9.4f, 33.4f + b), V3(10.4f, 6f, 20f + b), 1.6f, 1.6f, WdTrim, 7);        // the sash
            msGloss = 0.9f;
            MsBox(9.9f, 0f, 17.7f + b, 0.9f, 2.4f, 1.7f, 0.4f, WdGold);
            for (int i = 0; i < 3 && msSeg >= 0.6f; i++)
                for (int s = -1; s <= 1; s += 2)
                    MsBlob(11.2f - i * 0.4f, s * 4f, 23f + i * 3.6f + b, 0.8f, 1f, 1f, WdGold);
            for (int i = 0; i < 2 && msSeg >= 0.6f; i++)                                             // medals
                MsBlob(10.2f, 6.4f + i * 2.4f, 30.4f + b, 0.8f, 1f, 1.5f, i == 0 ? WdGold : WdTrim);
            MsO(0.4f, 34.4f + b, 6f, 7f); MsO(0.2f, 37.4f + b, 4.8f, 5.4f); MsLathe(WdTrim, 14);        // the crimson collar
            m3Bias = 0f;
            for (int s = -1; s <= 1; s += 2)                                                         // the epaulettes, fringed
            {
                MsBlob(0f, s * 14f, 33.4f + b, 5.4f, 5f, 4f, coat);
                MsBox(0f, s * 14.8f, 36.4f + b, 4f, 4.4f, 1f, 0.6f, WdGold);
                for (int i = -2; i <= 2 && msSeg >= 0.6f; i++)
                    MsLimb(V3(i * 1.6f, s * 18.8f, 36f + b), V3(i * 1.7f, s * 20f, 32f + b), 0.8f, 0.7f, WdGold.Mix(MsBoot, 0.2f), 5);
            }
            MsWardenHands(pose, k, recoil, b, t, out Vector3 L, out Vector3 R);
            msGloss = 0.12f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 h = s > 0 ? R : L, sh = V3(0f, s * 11f * broad, 32f + b), cuff = Vector3.Lerp(sh, h, 0.86f);
                MsArm(sh, h, V3(-0.4f, s, -0.5f), 24f, 4f, 3.5f, 3.1f, coat, coat);
                m3Bias = 1f;
                MsLimb(cuff, h, 3.5f, 3.5f, WdTrim, 8);
                m3Bias = 1.6f;
                MsBlob(h.x, h.y, h.z, 3.3f, 3.3f, 3.1f, WdGlove.Mix(Rgba.White, 0.08f));
                m3Bias = 0f;
            }
            MsWardenKit(pose, k, recoil, b, L, R, t);
            MsKeyRing(pose == WdPose.Keys ? L + V3(4f, 0f, -1f) : V3(-7.4f, 10.4f, 16f + b), pose == WdPose.Keys ? 1.7f : 1f, pose == WdPose.Keys ? k * 0.9f + Mathf.Sin(t * 14f) * 0.25f : Mathf.Sin(t * 3.1f) * 0.3f);
            if (pose == WdPose.Shield)
                MsWardenShield(e, b);
            MsPeakedCap(WdCrown.Mix(Rgba.White, 0.05f), WdTrim, WdGold, b + 1.6f, pose == WdPose.Cover ? 0.3f : 0f);
            if (pose == WdPose.Dazed)
                for (int i = 0; i < 4; i++)
                {
                    Vector3 p = MsRound(t * 6f + i * MathX.Tau / 4f, 12f, 57f + b);
                    MsGlow(p.x, p.y, p.z, 1.6f, 1.6f, 1.6f, new Rgba(1f, 0.95f, 0.6f));
                }
        }

        /// Where his hands are: as the top-down pose has them, at the height each move wants.
        void MsWardenHands(WdPose pose, float k, float recoil, float b, float t, out Vector3 L, out Vector3 R)
        {
            const float k0 = MsUnits / 30f;
            WdHands(pose, k, recoil, t, out Vector2 hl, out Vector2 hr);
            float zl = 19f, zr = 20f;
            switch (pose)
            {
                case WdPose.Gun: zl = 25f; zr = 24f; break;
                case WdPose.Spin: zl = zr = 31f; break;
                case WdPose.Radio: zl = 38f; break;
                case WdPose.Point: zr = 31f; break;
                case WdPose.Cover: zl = 44f; zr = 17f; break;
                case WdPose.Shield: zl = zr = 25f; break;
                case WdPose.WindUp: zl = 27f; zr = 32f; break;
                case WdPose.Slam: zr = Mathf.Lerp(48f, 11f - b, k); break;
                case WdPose.Throw: zl = 27f; zr = 30f + 18f * Mathf.Sin(Mathf.Lerp(MathX.Pi * 0.85f, 0f, k)); break;
                case WdPose.Kneel: case WdPose.Brace: zl = zr = 23f; break;
                case WdPose.Spread: zl = zr = 30f + 8f * k; break;
                case WdPose.Dazed: zl = zr = 16f; break;
                case WdPose.Keys: zl = 36f; break;
            }
            L = V3(hl.x * k0, hl.y * k0, zl + b); R = V3(hr.x * k0, hr.y * k0, zr + b);
            if (pose == WdPose.Spin) { L.y *= 0.92f; R.y *= 0.92f; }
        }

        /// The Warden's riot shield, standing before him: see-through, steel-rimmed, more cracks as it wears (its reach on the floor: WardenLook.cs).
        void MsWardenShield(Enemy e, float b, float lift = 0f)
        {
            int crack = Game.WardenShieldCrack(e.Warden);
            float mid = WardenFacing(e, 0f) - e.Warden.Aux, R = 23.5f + 7f, wide = 1f, z0 = 4f + lift, z1 = 47f + b + lift;
            Rgba steel = new Rgba(0.8f, 0.88f, 1f), rim = steel.Mix(MsBoot, 0.45f);
            msGloss = 1f;
            for (int i = 0; i <= 10; i++)
                MsE(MsRound(mid - wide + wide * i / 5f, R + 1f, z0), MsRound(mid - wide + wide * i / 5f, R - 1f, z1));
            MsSheet(steel.WithAlpha(0.42f - 0.05f * crack), 4f);
            m3Bias = 5f;
            for (int i = 0; i < 8; i++)
            {
                float a = mid - wide + wide * i / 4f, c = a + wide / 4f;
                MsLimb(MsRound(a, R + 1f, z0), MsRound(c, R + 1f, z0), 1.3f, 1.3f, rim, 6);
                MsLimb(MsRound(a, R - 1f, z1), MsRound(c, R - 1f, z1), 1.3f, 1.3f, rim, 6);
            }
            for (int s = -1; s <= 1; s += 2)
                MsLimb(MsRound(mid + s * wide, R + 1f, z0), MsRound(mid + s * wide, R - 1f, z1), 1.3f, 1.3f, rim, 6);
            for (int i = 0; i < 8; i++)                                                              // a dark band across it
                MsE(MsRound(mid - wide + wide * i / 3.5f, R + 0.6f, 17f), MsRound(mid - wide + wide * i / 3.5f, R + 0.5f, 22f));
            MsSheet(WdCoat, 6f, false);
            m3Bias = 7f;
            for (int i = 0; i < crack * 3; i++)
            {
                float a = mid - 0.85f + i * 0.53f % 1.7f, z = 12f + i * 11.3f % 28f;
                Vector3 o = MsRound(a, R + 0.6f, z);
                MsVein(o, MsRound(a + 0.12f, R + 0.6f, z + 7f), 0.7f, Rgba.White);
                MsVein(o, MsRound(a - 0.15f, R + 0.6f, z + 3f), 0.6f, Rgba.White);
                MsVein(o, MsRound(a + 0.03f, R + 0.6f, z - 6f), 0.6f, Rgba.White);
            }
            m3Bias = 0f;
        }

        /// What the Warden holds in the pose: the riot shotgun, the baton with its lit tip, the radio, the gas can.
        void MsWardenKit(WdPose pose, float k, float recoil, float b, Vector3 L, Vector3 R, float t)
        {
            msGloss = 0.9f;
            if (pose == WdPose.Gun || pose == WdPose.Spin)
            {
                bool gun = pose == WdPose.Gun;
                Vector3 from = R, d = gun ? (V3(L.x + 8f, L.y - 0.6f, L.z + 1.6f) - R).normalized : V3(0f, 1f, 0f), up = V3(0f, 0f, 1f);
                float reach = gun ? 26f : 24f;
                MsLimb(from - d * 9f - up * 1.5f, from + d * 1f, 2.6f, 2f, WdWood, 8);                 // the stock
                MsLimb(from + up * 1.2f, from + d * 13f + up * 1.6f, 2.4f, 2.2f, WdGunMetal, 8);
                MsLimb(from + d * 12f + up * 2.4f, from + d * (reach + 6f) + up * 2.4f, 1.3f, 1.3f, WdGunDark.Mix(Rgba.White, 0.1f), 7);
                MsLimb(from + d * 12f, from + d * (reach + 1f), 1.1f, 1.1f, WdGunDark, 6);
                Vector3 pump = from + d * (18f - 4f * k);
                MsLimb(pump, pump + d * 6f, 2.2f, 2.2f, WdWood, 8);
                if (gun)
                    MsMuzzle(from + d * (reach + 8f) + up * 2.4f, d, up, recoil);
            }
            if (pose == WdPose.Radio)
            {
                MsBox(L.x + 1f, L.y - 1f, L.z + 2f, 1.6f, 2.2f, 4.4f, 0.6f, WdGunMetal);
                MsLimb(L + V3(1f, -2f, 6f), L + V3(1f, -2.4f, 16f), 0.6f, 0.4f, MsSteel, 5);
                m3Bias = 2f;
                MsGlow(L.x + 2.8f, L.y - 1f, L.z + 4f, 0.8f, 0.8f, 0.8f, Mathf.Sin(t * 16f) > 0f ? new Rgba(1f, 0.29f, 0.29f) : new Rgba(0.29f, 0.06f, 0.06f));
                m3Bias = 0f;
                MsRadioCall(L + V3(1f, -2.4f, 17f), t);
            }
            if (pose == WdPose.Throw && k < 0.85f)
            {
                MsLimb(R + V3(0f, 0f, 0f), R + V3(0f, 0f, 9f), 3.6f, 3.6f, WdCan, 10);
                m3Bias = 1f;
                MsLimb(R + V3(0f, 0f, 3.4f), R + V3(0f, 0f, 5f), 3.9f, 3.9f, new Rgba(0.78f, 0.83f, 0.54f), 10);
                m3Bias = 0f;
            }
            if (pose == WdPose.Gun || pose == WdPose.Shield || pose == WdPose.Throw)
                return;
            // the baton
            Vector3 h = pose == WdPose.Spin ? L : R, dir = pose == WdPose.Spin ? V3(0f, -1f, 0.1f) : pose == WdPose.Point ? V3(1f, -0.18f, 0.1f) : pose == WdPose.WindUp ? V3(-0.85f, 0.4f, 0.45f)
                : pose == WdPose.Slam ? Vector3.Lerp(V3(-0.5f, 0.1f, 0.9f), V3(0.75f, 0f, -0.55f), k) : pose == WdPose.Dazed ? V3(0.7f, 0.2f, -0.6f) : pose == WdPose.Spread ? V3(0.4f, 0.4f, 0.8f) : V3(0.9f, 0.1f, 0.35f);
            dir = dir.normalized;
            float len = pose == WdPose.Spin ? 26f : 21f, lit = pose == WdPose.Point || pose == WdPose.Spin || pose == WdPose.WindUp || pose == WdPose.Slam ? 1f : 0.6f;
            MsBaton(h, dir, len);
            Vector3 tip = h + dir * len;
            m3Bias = 1f;
            MsGlow(tip.x, tip.y, tip.z, 2.2f, 2.2f, 2.2f, WdTip);
            m3Bias = 0f;
            MsGlow(tip.x, tip.y, tip.z, 5.4f, 5.4f, 5.4f, WdTip.WithAlpha(0.28f * lit));
        }

        /// The shotgun's flash at its muzzle `m`, just after a shot.
        void MsMuzzle(Vector3 m, Vector3 d, Vector3 up, float recoil)
        {
            if (recoil <= 0.55f)
                return;
            float q = (recoil - 0.55f) / 0.45f;
            Vector3 w = Vector3.Cross(up, d);
            MsGlow(m.x, m.y, m.z, 4.4f * q, 4.4f * q, 4.4f * q, Rgba.White);
            for (int i = 0; i < 5; i++)
                MsVein(m, m + (d * (i == 0 ? 1.8f : 0.8f) + w * Mathf.Cos(i * 1.57f) * (i == 0 ? 0f : 0.8f) + up * Mathf.Sin(i * 1.57f) * (i == 0 ? 0f : 0.8f)) * (9f * q), 2.4f * q, new Rgba(1f, 0.86f, 0.55f));
        }

        /// The radio's call going out from the top of its aerial.
        void MsRadioCall(Vector3 at, float t)
        {
            for (int i = 0; i < 2; i++)
            {
                float u = MathX.Fmod(t * 1.6f + i * 0.5f, 1f), rr = 3f + u * 16f;
                MsBand(at, V3(0f, 1f, 0f), V3(0f, 0f, 1f), rr, rr + 1.3f, new Rgba(1f, 0.35f, 0.35f, 0.7f * (1f - u)));
            }
        }

        /// The Warden's ring of keys, `s` its size.
        void MsKeyRing(Vector3 c, float s, float jangle)
        {
            msGloss = 1f;
            const int n = 8;
            for (int i = 0; i < n; i++)
                MsLimb(c + MsArcYZ(MathX.Tau * i / n, 2.8f * s), c + MsArcYZ(MathX.Tau * (i + 1) / n, 2.8f * s), 0.6f * s, 0.6f * s, WdGold, 5);
            for (int i = 0; i < 3; i++)
            {
                float a = -1.57f + jangle + (i - 1) * 0.45f;
                Vector3 p = c + MsArcYZ(a, 2.8f * s), q = c + MsArcYZ(a, 8f * s);
                MsLimb(p, q, 0.6f * s, 0.6f * s, WdGold.Mix(MsBoot, 0.15f), 5);
                MsLimb(q, q + V3(0f, 1.8f * s, 0f), 0.6f * s, 0.6f * s, WdGold, 5);
            }
        }

        /// A crackling arc from `a` to `b`: a new crooked path each `seed`.
        void MsArcing(Vector3 a, Vector3 b, float w, Rgba col, int seed, int n)
        {
            Vector3 d = b - a, prev = a;
            float j = d.magnitude * 0.16f;
            for (int i = 1; i <= n; i++)
            {
                Vector3 p = i == n ? b : a + d * (i / (float)n) + V3(HHash(seed + i * 3) - 0.5f, HHash(seed + i * 5) - 0.5f, HHash(seed + i * 7) - 0.5f) * (2f * j);
                MsVein(prev, p, w, col);
                prev = p;
            }
        }

        /// The Storm Herald: a hooded caller in a torn storm cloak, two lightning-rod spires on its shoulders with an arc between them, and a
        /// staff with a crackling head, posed for each turn (HeraldPoseOf).
        void MsHerald(Enemy e, Rgba col, float t)
        {
            if (BmHerald(e, t))  // (HeraldBlender.cs)
                return;
            var s = e.Herald;
            int stage = s == null ? 0 : (int)s.Stage, seed = (int)(t * 14f) + e.Id;
            float wind = s == null || s.TransT > 0f ? 0f : s.Wind;
            Rgba ink = HeraldInk(stage), lit = HeraldLit(stage), core = HeraldCore(stage), robe = ink.Mix(lit, 0.2f), deep = ink.Mix(lit, 0.08f), trim = ink.Mix(lit, 0.6f);
            var pose = HeraldPoseOf(s, out float k, out float flash);
            // the staff: which way it points along the floor, how far up, where the hands are (its right hand is the staff's, as from above)
            float ang = 0f, up = 0.3f, spread = 1f, low = 0f, len = 27f, tail = 17f, eyes = 1f;
            Vector3 hand = V3(11f, -14f, 25f), other = V3(8f, 13f, 21f);
            bool sky = false, crack = false, orb = false, level = false;
            switch (pose)
            {
                case HeraldPose.Idle: hand.x += 5f * flash; break;
                case HeraldPose.Call:
                    up = Mathf.Lerp(0.3f, 1.45f, k); hand = Vector3.Lerp(hand, V3(8f, -9f, 47f), k); other = Vector3.Lerp(other, V3(4f, 19f, 38f), k);
                    spread = 1f + 0.2f * k; eyes = 1f + 0.5f * k; sky = flash > 0f && k > 0.5f; break;
                case HeraldPose.Plant: up = 1.5f; hand = V3(17f, -3f, 27f); other = V3(17f, 3f, 21f); low = 3f; tail = 26f; crack = true; break;
                case HeraldPose.Conduct: level = true; hand = V3(13f, -15f, 30f); other = V3(13f, 15f, 30f); spread = 1.25f; eyes = 1.3f; break;
                case HeraldPose.Slam:
                    crack = flash > 0f; up = 1.5f; tail = 26f;
                    hand = crack ? V3(17f, -3f, 27f) : Vector3.Lerp(hand, V3(14f, -4f, 45f), k);
                    other = crack ? V3(17f, 3f, 21f) : Vector3.Lerp(other, V3(14f, 4f, 38f), k);
                    if (!crack) up = Mathf.Lerp(0.3f, 1.5f, k);
                    low = 3f * flash; spread = 1f + 0.35f * flash; break;
                case HeraldPose.Sweep: ang = e.Facing - (wind > 0f ? MathX.Pi : 0f); hand = MsRound(ang, 15f + 4f * flash, 27f); break;
                case HeraldPose.Gather: hand = V3(16f, -5f, 26f); other = V3(16f, 5f, 26f); up = 0.75f; len = 21f; orb = true; eyes = 1f + 0.4f * k; break;
                case HeraldPose.Downburst:
                    float down = wind >= 0f ? 0f : MathX.Pi, rel = MathX.Fmod(e.Facing - down + MathX.Pi * 3f, MathX.Tau) - MathX.Pi;
                    up = Mathf.Lerp(1.45f, 0f, k); ang = rel * k; hand = Vector3.Lerp(V3(10f, -8f, 47f), MsRound(rel, 16f, 24f), k); sky = flash > 0f; spread = 1.1f; break;
                case HeraldPose.Front: ang = Mathf.Lerp(1f, -1f, k); up = 1f; hand = MsRound(ang, 14f, 38f); sky = flash > 0f; break;
                case HeraldPose.Mark:
                    if (s != null && game.Players.TryGetValue(s.CondId, out var c))
                        ang = e.Facing - (c.Disp - e.Disp).Angle;
                    hand = MsRound(ang, 16f, 29f); up = 0.05f; len = 31f; eyes = 1.2f + 0.3f * k; break;
                case HeraldPose.Hunch:
                    spread = Mathf.Lerp(1.2f, 0.65f, k); low = 8f * k; eyes = Mathf.Lerp(1.8f, 0.4f, k); up = Mathf.Lerp(1.45f, 0.5f, k);
                    hand = Vector3.Lerp(V3(8f, -9f, 47f), V3(9f, -8f, 24f), k); other = Vector3.Lerp(other, V3(9f, 7f, 22f), k); break;
            }
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float hover = 2f + Mathf.Sin(t * 2.2f) * 1.2f, b = hover - low;
            hand.z += b; other.z += b;
            // robe and mantle
            msGloss = 0.15f;
            MsO(-2f - amt * 3f, 1.6f + hover, 12f * spread, 13f * spread); MsO(-1f, 8f + b * 0.6f, 10f, 11f); MsO(0f, 18f + b, 7.8f, 9f); MsO(0.5f, 28f + b, 8.4f, 12f); MsO(0f, 34f + b, 5.6f, 8f); MsO(0f, 37f + b, 3f, 4f);
            MsLathe(robe, 20, 0, 0.11f, t * 0.2f);
            m3Bias = 1f;
            MsO(0f, 17f + b, 8.6f, 9.8f); MsO(0f, 19.6f + b, 8.6f, 9.8f); MsLathe(trim, 18);
            m3Bias = 0f;
            // the torn cloak, streaming downwind
            V2 w0 = V2.FromAngle(e.Facing) * (wind * 0.9f);                                       // (the wind, in its own frame)
            Vector3 back = V3(-1f + w0.X, w0.Y, 0f).normalized, side = V3(-back.y, back.x, 0f);
            float clen = 15f + 3f * stage + Mathf.Abs(wind) * 8f;
            for (int half = -1; half <= 1; half += 2)
            {
                for (int i = 0; i <= 8; i++)
                {
                    float u = i / 8f, um = half * u, z = i % 2 == 0 ? 2f : 8f, fl = Mathf.Sin(t * 7f + i * 1.3f + half) * 1.8f;
                    Vector3 top = V3(-4f, 0f, 35f + b) + side * (um * 13f) + back * (5f * (1f - u * u)) - V3(0f, 0f, 3f * u);
                    MsE(top, V3(-3f, 0f, z + hover + fl * 0.6f + Mathf.Abs(wind) * 9f) + side * (um * 21f * spread + fl * 0.4f) + back * (clen * (1f - 0.3f * u * u) + fl));
                }
                MsSheet(deep.Mix(lit, 0.1f));
            }
            // mantle and pauldrons, the spires
            MsO(0f, 28f + b, 10f, 15f); MsO(0f, 33f + b, 8.4f, 12.4f); MsO(0.5f, 37.4f + b, 4.6f, 5.8f);
            m3Bias = 0.6f; MsLathe(deep.Mix(lit, 0.16f), 18, 0, 0.07f); m3Bias = 0f;
            msGloss = 0.8f;
            Vector3 tl = V3(-5f, 17f, 55f + b), tr = V3(-5f, -17f, 55f + b);
            for (int q = -1; q <= 1; q += 2)
            {
                MsBlob(-0.5f, q * 13.6f, 33.6f + b, 6.4f, 5.6f, 4.8f, HeraldIron.Mix(lit, 0.2f));
                MsLimb(V3(-1.6f, q * 14.4f, 36f + b), V3(-5f, q * 17f, 53f + b), 1.7f, 1f, HeraldIron, 7);
                for (int i = 0; i < 3 && msSeg >= 0.6f; i++)                                          // its insulator rings
                {
                    Vector3 p = Vector3.Lerp(V3(-1.6f, q * 14.4f, 36f + b), V3(-5f, q * 17f, 53f + b), 0.28f + i * 0.2f);
                    MsBlob(p.x, p.y, p.z, 2.9f - i * 0.4f, 2.9f - i * 0.4f, 0.9f, trim);
                }
                float g = 2.2f + 0.5f * Mathf.Sin(t * 14f + q);
                MsGlow(-5f, q * 17f, 55f + b, g, g, g, core);
                MsGlow(-5f, q * 17f, 55f + b, g * 2.4f, g * 2.4f, g * 2.4f, core.WithAlpha(0.22f));
            }
            if (Mathf.Sin(t * 5f) > -0.3f || stage >= 2 || pose == HeraldPose.Conduct || pose == HeraldPose.Hunch)
                MsArcing(tl, tr, 0.9f, core, seed, 6);
            // sleeves, then the staff
            for (int q = -1; q <= 1; q += 2)
            {
                Vector3 h = q < 0 ? hand : other;
                msGloss = 0.15f;
                MsArm(V3(0f, q * 11f, 32f + b), h, V3(-0.3f, q * 0.8f, -0.6f), 25f, 3.8f, 4.2f, 4.8f, robe, robe);
                MsBlob(h.x, h.y, h.z, 2.7f, 2.7f, 2.6f, HeraldIron.Mix(lit, 0.35f));
            }
            Vector3 d = level ? V3(0f, -1f, 0f) : V3(Mathf.Cos(ang) * Mathf.Cos(up), Mathf.Sin(ang) * Mathf.Cos(up), Mathf.Sin(up)), foot = level ? other + V3(0f, 9f, 0f) : hand - d * tail, head = hand + d * (level ? 9f : len);
            if (foot.z < 1f && d.z > 0.1f)
                foot = hand - d * ((hand.z - 1f) / d.z);
            msGloss = 0.8f;
            MsLimb(foot, head, 1.3f, 1.4f, HeraldStaff, 7);
            for (int i = 0; i < 3; i++)                                                           // three prongs hold its spark
            {
                Vector3 u1 = Vector3.Cross(d, Mathf.Abs(d.z) > 0.8f ? V3(1f, 0f, 0f) : V3(0f, 0f, 1f)).normalized, u2 = Vector3.Cross(d, u1), o = u1 * Mathf.Cos(i * 2.09f) + u2 * Mathf.Sin(i * 2.09f);
                MsLimb(head, head + o * 4.4f + d * 4f, 1f, 0.8f, HeraldIron, 5);
                MsSpike(head + o * 4.4f + d * 4f, head + o * 2.4f + d * 10f, 0.9f, HeraldIron, 5);
            }
            Vector3 sp = head + d * 5f;
            float hot = 2.8f + 0.5f * stage + 2f * flash;
            m3Bias = orb ? 5f : 0f;
            MsGlow(sp.x, sp.y, sp.z, hot, hot, hot, Rgba.White);
            MsGlow(sp.x, sp.y, sp.z, hot * 2.6f, hot * 2.6f, hot * 2.6f, core.WithAlpha(0.3f));
            for (int i = 0; i < 2 + stage + (flash > 0f ? 2 : 0); i++)
            {
                float a = t * 4f + i * 2.3f;
                MsArcing(sp, sp + V3(Mathf.Cos(a), Mathf.Sin(a), Mathf.Sin(a * 1.7f)) * (8f + 2f * stage), 0.7f, core, seed + i * 5, 3);
            }
            if (level)
            {
                MsArcing(sp, tr, 0.8f, core, seed + 3, 4);
                MsArcing(foot, tl, 0.8f, core, seed + 4, 4);
                MsGlow(foot.x, foot.y, foot.z, 2.6f, 2.6f, 2.6f, core);
            }
            if (orb)                                                                              // the ball lightning swelling
            {
                float o = 2f + 7f * k;
                MsGlow(sp.x, sp.y, sp.z, o, o, o, core);
                MsGlow(sp.x, sp.y, sp.z, o * 1.9f, o * 1.9f, o * 1.9f, core.WithAlpha(0.25f + 0.15f * k));
            }
            m3Bias = 0f;
            if (crack)                                                                            // the floor alive round the planted staff
                for (int i = 0; i < 5; i++)
                {
                    Vector3 f = V3(foot.x, foot.y, 1f);
                    MsArcing(f, f + MsRound(i * 1.26f + 0.4f, 11f + 7f * flash, 0f), 0.8f, core, seed + i * 3, 3);
                }
            if (sky)                                                                              // the sky answering
                MsArcing(sp + V3(0f, 0f, 120f), sp, 1f + 1.2f * flash, StormWhite, seed + 17, 10);
            // the hood: two eyes glowing out of the cowl
            MsHood(ink.Mix(lit, 0.34f), trim, core, b + 0.6f);
            if (eyes > 1.05f)
                for (int q = -1; q <= 1; q += 2)
                    MsGlow(9.6f, q * 1.9f, 41.4f + b, 1.6f * eyes, 2f * eyes, 1.8f * eyes, core.WithAlpha(0.35f));
            if (pose == HeraldPose.Hunch)                                                         // charge crawling over it as it changes
                for (int i = 0; i < 4; i++)
                    MsArcing(MsRound(HHash(seed + i) * MathX.Tau, 14f, 6f + 28f * HHash(seed + i * 9)), MsRound(HHash(seed + i * 4) * MathX.Tau, 16f, 6f + 28f * HHash(seed + i * 2)), 0.7f, core, seed + i, 4);
        }

        /// A Reaper's pointed scythe: held at `grip` along `d`, its blade hanging toward `o` and curling back; the edge lit by `glint`.
        void MsReaperScythe(Vector3 grip, Vector3 d, Vector3 o, float len, Rgba col, float glint)
        {
            Vector3 foot = grip - d * (len * 0.4f), head = grip + d * (len * 0.6f);
            msGloss = 0.5f;
            MsLimb(foot, head + d * 2f, 1.4f, 1.6f, new Rgba(0.32f, 0.26f, 0.24f), 7);
            MsLimb(grip - d * 3.4f, grip + d * 3.4f, 1.9f, 1.9f, ReaperBone.Darkened(0.35f), 7);
            MsSpike(foot, foot - d * 4f, 1.4f, col.Darkened(0.2f), 6);
            MsBlob(head.x, head.y, head.z, 3f, 3f, 3f, col.Darkened(0.25f));
            msGloss = 1f;
            float rb = len * 0.56f, w = len * 0.17f;
            Vector3 c = head - d * rb;
            for (int pass = 0; pass < 2; pass++)                                                  // the blade, then its bright edge
            {
                for (int i = 0; i <= 10; i++)
                {
                    float u = i / 10f, wu = w * Mathf.Pow(1f - u, 0.8f) + 0.1f, a = 1.6f * u;
                    Vector3 r = d * Mathf.Cos(a) + o * Mathf.Sin(a);
                    MsE(c + r * (pass == 0 ? rb + wu * 0.4f : rb - wu * 0.4f), c + r * (rb - wu * 0.7f));
                }
                MsSheet(pass == 0 ? col : Rgba.White.Mix(col, 0.25f * (1f - glint)), pass == 0 ? 0f : 1.5f, pass == 0);
            }
            if (glint > 0f)
            {
                Vector3 tip = c + (d * Mathf.Cos(1.6f) + o * Mathf.Sin(1.6f)) * rb;
                MsGlow(tip.x, tip.y, tip.z, 3f * glint, 3f * glint, 3f * glint, Rgba.White);
            }
        }

        /// Dusk's crescent moon or Dawn's sun, standing at `c`, seen along x.
        void MsReaperSigil(Vector3 c, float s, bool dusk, Rgba col, float t)
        {
            if (dusk)
            {
                for (int i = 0; i <= 10; i++)
                {
                    float a = -2.2f + 4.4f * i / 10f + 1.57f, w = s * 0.42f * Mathf.Sin(MathX.Pi * (0.06f + 0.88f * i / 10f));
                    MsE(c + MsArcYZ(a, s), c + MsArcYZ(a, s) + MsArcYZ(a + MathX.Pi, w));
                }
                MsSheet(col, 2f, false);
                return;
            }
            m3Bias = 2f;
            MsGlow(c.x, c.y, c.z, 1.4f, s * 0.55f, s * 0.55f, col);
            for (int i = 0; i < 8; i++)
                MsVein(c + MsArcYZ(t * 0.6f + i * 0.785f, s * 0.7f), c + MsArcYZ(t * 0.6f + i * 0.785f, s * 1.25f), 0.8f, col);
            m3Bias = 0f;
        }

        /// A pointed hood with a black void in it, its eyes glowing, its point hanging back; `at` its middle.
        void MsReaperHood(Vector3 at, float yaw, float s, Rgba robe, Rgba rim, Rgba eye)
        {
            msGloss = 0.15f;
            MsPart(at, 0.16f, yaw);
            MsBlob(0f, 0f, 0f, 8f * s, 7.6f * s, 8.6f * s, robe);
            MsLimb(V3(-3f, 0f, 3f) * s, V3(-10f, 0f, 7f) * s, 6f * s, 3.4f * s, robe, 10);
            MsSpike(V3(-9.4f, 0f, 6.8f) * s, V3(-19f, 0f, 3f) * s, 3.4f * s, robe, 8);
            m3Bias = 1f;
            const int n = 12;
            for (int i = 0; i < n; i++)                                                            // the glowing hem round its face
            {
                float a = MathX.Tau * i / n, c = MathX.Tau * (i + 1) / n;
                MsLimb(V3(5.4f, Mathf.Cos(a) * 5.6f, Mathf.Sin(a) * 6.8f - 0.6f) * s, V3(5.4f, Mathf.Cos(c) * 5.6f, Mathf.Sin(c) * 6.8f - 0.6f) * s, 0.8f * s, 0.8f * s, rim, 5);
            }
            m3Bias = 2f;
            MsGlow(5.6f * s, 0f, -0.7f * s, 3f * s, 5f * s, 6f * s, new Rgba(0.03f, 0.02f, 0.05f));
            m3Bias = 3.4f;
            for (int q = -1; q <= 1; q += 2)
            {
                MsBlob(V3(8.4f, q * 2.2f, 0.6f) * s, Vector3.right, V3(0f, 1f, q * 0.45f).normalized, V3(0f, -q * 0.45f, 1f).normalized, 0.8f * s, 1.9f * s, 0.9f * s, eye, false);
                MsGlow(8.8f * s, q * 2.2f * s, 0.6f * s, 0.6f * s, 0.7f * s, 0.6f * s, Rgba.White);
                MsGlow(8.6f * s, q * 2.2f * s, 0.6f * s, 1.4f * s, 3f * s, 2.2f * s, eye.WithAlpha(0.3f));
            }
            m3Bias = 0f;
            MsWhole();
        }

        /// A torn cloak round the figure, afloat: `half` 0 all the way round, else only that side of it (the Dual Reaper's Dawn or Dusk half).
        void MsReaperCloak(float b, float sway, float drag, Rgba robe, Rgba rim, float wide, int half, float t)
        {
            msGloss = 0.12f;
            const int n = 20;
            int parts = half == 0 ? 2 : 1;
            for (int q = 0; q < parts; q++)
            {
                float from = half == 0 ? q * MathX.Pi : half > 0 ? -MathX.Pi / 2f : MathX.Pi / 2f;
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = 0; i <= n / 2; i++)
                    {
                        float a = from + MathX.Pi * i / (n / 2), bk = half == 0 ? 0.5f - 0.5f * Mathf.Cos(a) : 0.4f, fl = Mathf.Sin(t * 5f + a * 4f) * sway;
                        Vector3 hi = MsRound(a, 6.6f * wide, 34f + b), lo = V3(Mathf.Cos(a) * (12f + 5f * bk) * wide - drag * bk, Mathf.Sin(a) * (13.6f + 2f * bk) * wide + fl * bk, (i % 2 == 0 ? 1.5f : 8f) + b * 0.5f + Mathf.Abs(fl) * 0.3f);
                        hi.y *= 1.35f;
                        if (pass == 0)
                            MsE(hi, lo);
                        else
                            MsE(Vector3.Lerp(lo, hi, 0.06f) + MsRound(a, 0.3f, 0f), lo + MsRound(a, 0.3f, 0f));
                    }
                    MsSheet(pass == 0 ? robe : rim, pass == 0 ? 0f : 1f, pass == 0);
                }
            }
            MsO(0f, 9f + b, 8f * wide, 9f * wide); MsO(0f, 20f + b, 8f * wide, 9.4f * wide); MsO(0f, 32f + b, 7f * wide, 10f * wide); MsO(0f, 36f + b, 3f, 4f);
            MsLathe(robe.Darkened(0.3f), 14);
        }

        /// Which way a Twin Reaper stands: at its reap while it has one, at the other as they fuse.
        float TwinFacing(Enemy e, float t)
        {
            var R = game.Reapers;
            if (R != null && R.Trans == 1)
                return (Game.ArenaMid - e.Disp).Angle;
            var rp = R == null ? null : e.Type == EnemyType.ReaperOfDusk ? R.ReapA : R.ReapB;
            return rp != null && R.Stage == ReaperStage.Sundered && rp.Phase > 0 ? rp.A : e.Facing;
        }

        /// The Reaper of Dusk or of Dawn: a torn cloak afloat, a pointed hood, a long scythe in its right hand (Dusk) or its left (Dawn), and its
        /// moon or sun on its back.
        void MsTwin(Enemy e, Rgba col, float t)
        {
            if (BmTwin(e, t))  // (ReaperBlender.cs)
                return;
            bool dusk = e.Type == EnemyType.ReaperOfDusk;
            var R = game.Reapers;
            var rp = R == null ? null : dusk ? R.ReapA : R.ReapB;
            bool reaping = rp != null && R.Stage == ReaperStage.Sundered && rp.Phase > 0, fusing = R != null && R.Trans == 1, bursting = R != null && R.Trans == 2 && R.TransT >= Game.SplitBurst && R.TransT < Game.SplitBurst + 0.6f;
            float hand = dusk ? 1f : -1f, b = 4f + Mathf.Sin(t * 2.4f + (dusk ? 0f : 2f)) * 1.6f;
            Rgba own = e.Def.Color, robe = own.Mix(ReaperInk, 0.74f), rim = own.Mix(Rgba.White, 0.1f), eye = bursting ? Rgba.White : e.Phase == 1 ? new Rgba(1f, 0.3f, 0.22f) : e.Phase == 2 ? new Rgba(0.92f, 0.94f, 1f) : own.Mix(Rgba.White, 0.3f);
            bool dash = reaping && rp.Phase == 2 || fusing || bursting;
            MsReaperCloak(b, dash ? 4f : 1.6f, dash ? 20f : 5f, robe, rim, 1f, 0, t);
            MsO(0f, 27f + b, 9.4f, 14f); MsO(0f, 32.5f + b, 7.8f, 11.6f); MsO(0.5f, 37f + b, 4.6f, 5.8f);
            m3Bias = 1f; MsLathe(robe.Mix(own, 0.14f), 18, 0, 0.12f); m3Bias = 0f;
            for (int q = -1; q <= 1; q += 2)                                                      // bone pauldrons
                MsSpike(V3(-1f, q * 10f, 33f + b), V3(-4f, q * 19f, 40f + b), 4f, ReaperBone.Darkened(0.12f), 7);
            MsReaperSigil(V3(dash ? -14f : -12.6f, 0f, 24f + b), 6f, dusk, own.Mix(Rgba.White, 0.25f), t);
            // the scythe: across the front at rest, drawn back on a mark, leading the dash, then swung
            float aim = 0.5f * hand, tilt = 1.2f, glint = reaping && rp.Phase == 1 ? 0.5f + 0.5f * Mathf.Sin(t * 14f) : 0f;
            if (reaping)
            {
                aim = rp.Phase == 1 ? -1.3f * hand : rp.Phase == 2 ? 0.2f * hand : -hand * (1.3f - 2.6f * Mathf.Clamp01(rp.T / 0.25f));
                tilt = rp.Phase == 1 ? 0.5f : 0.05f;
            }
            if (fusing)
            {
                aim = -0.25f * hand;
                tilt = 0.9f;
                glint = Mathf.Clamp01(R.TransT / Game.FuseMerge);
            }
            Vector3 d = V3(Mathf.Cos(aim) * Mathf.Cos(tilt), Mathf.Sin(aim) * Mathf.Cos(tilt), Mathf.Sin(tilt)), side = MsRound(aim + hand * MathX.Pi / 2f, 1f, 0f);
            Vector3 o = (side + Vector3.Cross(side, d) * (reaping && rp.Phase > 1 ? 0f : -0.35f * hand)).normalized, grip = MsRound(aim * 0.4f, 11f, 26f + b) + V3(0f, hand * 11f, 0f), far = grip - d * 8f;
            if (!reaping && !fusing)                                                              // (at rest: upright, the blade out to its side)
            {
                o = (V3(-0.3f, hand, 0f) - d * Vector3.Dot(V3(-0.3f, hand, 0f), d)).normalized;
                grip = V3(11f, hand * 14f, 27f + b);
                far = grip - d * 9f;
            }
            Rgba bone = ReaperBone.Darkened(0.1f);
            msGloss = 0.12f;
            for (int q = -1; q <= 1; q += 2)
            {
                Vector3 h = q == (int)hand ? grip : far;
                MsArm(V3(0f, q * 10f, 31f + b), h, V3(-0.3f, q * 0.8f, -0.6f), 25f, 3.6f, 4.2f, 5f, robe, robe);
                MsBlob(h.x, h.y, h.z, 2.6f, 2.6f, 2.4f, bone);
            }
            MsReaperScythe(grip, d, o, 52f, own.Mix(Rgba.White, 0.3f), glint);
            MsReaperHood(V3(2f, 0f, 43f + b), 0f, 1f, robe, rim, eye);
        }

        float DualFacing(Enemy e, float t)
        {
            var R = game.Reapers;
            return R != null && R.Turn == ReaperTurn.Lasers ? R.Laser : R != null && R.Turn == ReaperTurn.Chase ? R.Heading : t * 0.4f;
        }

        /// The Dual Reaper: Dawn's half ahead, Dusk's behind, back to back in one torn cloak with a gold seam; two hoods, two scythes held like a
        /// pinwheel. It unfurls out of the merge and shakes apart as it splits.
        void MsDual(Enemy e, Rgba col, float t)
        {
            var R = game.Reapers;
            float birth = DualBirth(), crack = R != null && R.Trans == 2 ? Mathf.Clamp01(R.TransT / Game.SplitBurst) : 0f, b = 4f + Mathf.Sin(t * 2.4f) * 1.4f;
            mU *= 0.35f + 0.65f * EaseOutBack(birth);
            if (BmDual(e, birth, crack, t))  // (ReaperBlender.cs)
                return;
            Vector3 shake = V3(Mathf.Sin(t * 61f), Mathf.Cos(t * 53f), 0f) * (2.4f * crack);
            float warn = R != null && R.Turn == ReaperTurn.Chase && !R.Trapped && R.Leap <= 0f && R.SwingT <= Game.SwingWarn ? 1f : 0f;
            bool angry = R != null && R.Trapped && R.ShieldFrac <= 0f || crack > 0.5f;
            for (int h = 0; h < 2; h++)
            {
                Rgba own = h == 0 ? DawnCol : DuskCol, robe = own.Mix(ReaperInk, 0.7f), rim = own.Mix(Rgba.White, 0.1f), eye = angry ? new Rgba(1f, 0.3f, 0.22f) : birth < 0.85f ? robe : own.Mix(Rgba.White, 0.3f);
                float f = h == 0 ? 1f : -1f;
                msFo = shake + V3(f * (0.6f + 3f * crack), 0f, 0f);
                MsReaperCloak(b, 1.8f, 0f, robe, rim, 1.12f, h == 0 ? 1 : -1, t);
                msFo = Vector3.zero;
                Vector3 at = shake + V3(f * 5f, 0f, b);
                MsBlob(at.x, at.y, at.z + 31f, 6.4f, 13f, 5f, robe.Mix(own, 0.14f));
                for (int q = -1; q <= 1; q += 2)
                    MsSpike(at + V3(0f, q * 11f, 33f), at + V3(f * 2f, q * 19f, 40f), 3.8f, ReaperBone.Darkened(0.12f), 7);
                // its scythe, out to its own right
                float a = (h == 0 ? 0f : MathX.Pi) - 0.45f, tl = warn > 0f ? 0.1f : 0.3f;
                Vector3 grip = shake + V3(f * 6f, f * 20f, 26f + b), d = V3(Mathf.Cos(a) * Mathf.Cos(tl), Mathf.Sin(a) * Mathf.Cos(tl), Mathf.Sin(tl)), o = MsRound(a - MathX.Pi / 2f, 1f, 0f);
                msGloss = 0.12f;
                MsArm(at + V3(0f, f * 11f, 31f), grip, V3(0f, f, -0.7f), 22f, 3.8f, 4.2f, 5f, robe, robe);
                MsBlob(grip.x, grip.y, grip.z, 2.6f, 2.6f, 2.4f, ReaperBone.Darkened(0.1f));
                Vector3 free = shake + V3(f * 12f, -f * 13f, 25f + b);
                MsArm(at + V3(0f, -f * 11f, 31f), free, V3(0f, -f, -0.7f), 22f, 3.8f, 4.2f, 5f, robe, robe);
                MsClaw(free, V3(f, 0f, 0f), ReaperBone.Darkened(0.1f));
                MsReaperScythe(grip, d, o, 46f, own.Mix(Rgba.White, 0.3f), warn);
                MsReaperHood(at + V3(f * 1.5f, 0f, 42f), h == 0 ? 0f : MathX.Pi, 0.94f, robe, rim, eye);
            }
            // the gold seam between them, burning white as it splits
            m3Bias = 3f;
            Rgba seam = new Rgba(1f, 0.94f, 0.78f).Mix(Rgba.White, crack);
            for (int q = -1; q <= 1; q += 2)
                MsVein(shake + V3(0f, q * 12f, 31f + b), shake + V3(0f, q * 17f, 5f), 1.1f + 2.2f * crack, seam);
            m3Bias = 0f;
            if (crack > 0f)
                MsGlow(shake.x, shake.y, 24f, 5f + 14f * crack, 20f, 24f, seam.WithAlpha(0.3f * crack));
        }
    }
}
