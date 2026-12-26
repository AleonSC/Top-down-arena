using UnityEngine;

namespace Arena
{
    /// The beasts and bones an ability calls in, sculpted in the 3D view (Docs/Models3D.md step 6): zones, not minions, so each look
    /// calls its figure here in place of its flat body (MsThingBegin: SculptedDeployables.cs). The Mammoth, the Tidal Tusker, the
    /// Tortoise Oracle, the Land Shark, the Stampede, Honey Raid's giant bee and the Bone Phalanx.
    public partial class ArenaApp
    {
        /// The Mammoth: a shaggy hump of wool on four pillars, its brow and curled tusks, the trunk swinging. `up`: off the floor.
        void MsMammoth(Zone z, V2 at, float s, float a, float form, float stomp, float up)
        {
            if (!MsThingBegin(z.Id, at, z.Aim, s, MfViolet.Mix(MfWoolLight, 0.35f * form), 100f, 0, a, 0.5f * (1f - form), up))
                return;
            if (BmAb("Mammoth"))
            {
                AbMammoth(form, stomp);  // (AbilityHerd.cs)
                MsThingEnd();
                return;
            }
            Rgba wool = MfWool.Mix(MfViolet, 0.6f * (1f - form)), lo = MfWoolDark, hi = MfWoolLight;
            float b = Mathf.Abs(Mathf.Sin(stomp)) * 1.6f;
            msGloss = 0.05f;
            for (int i = 0; i < 4; i++)
            {
                float sd = i % 2 == 0 ? -1f : 1f, x = i < 2 ? -24f : 18f, ph = stomp + (i == 0 || i == 3 ? 0f : Mathf.PI), k = Mathf.Sin(ph) * 6f, lift = Mathf.Max(0f, Mathf.Cos(ph)) * 5f;
                Vector3 hip = V3(x, sd * 15f, 32f + b), foot = V3(x + k, sd * 17f, 4f + lift);
                MsLimb(hip, Vector3.Lerp(hip, foot, 0.55f), 11f, 9f, wool, 10); MsLimb(Vector3.Lerp(hip, foot, 0.5f), foot, 9f, 8.4f, lo, 10);
                MsBlob(foot.x + 1f, foot.y, foot.z - 1.4f, 9f, 8.6f, 3.4f, lo);
                for (int n = -1; n <= 1; n++)
                    MsBlob(foot.x + 8.4f, foot.y + n * 4f, foot.z - 2f, 2f, 1.9f, 1.9f, MfTusk);
            }
            MsBlob(-14f, 0f, 45f + b, 27f, 24f, 22f, wool); MsBlob(10f, 0f, 50f + b, 24f, 24f, 24f, wool);
            MsBlob(8f, 0f, 68f + b, 17f, 16f, 12f, lo);                                                      // the hump
            for (int i = 0; i < 22; i++)                                                                      // the skirt of wool hanging round it
            {
                float q = i * MathX.Tau / 22f, w = 1f + 0.05f * Mathf.Sin(i * 2.7f), sw = Mathf.Sin(stomp + i) * 1.2f, x = -3f + Mathf.Cos(q) * 35f * w, y = Mathf.Sin(q) * 22.6f * w;
                MsSpike(V3(x * 0.96f, y * 0.96f, 40f + b), V3(x * 1.02f + sw, y * 1.05f, 20f + (i % 3) * 3f + b), 7.4f, i % 2 == 0 ? lo : wool, 6);
            }
            for (int i = 0; i < 12; i++)                                                                      // locks along its back
            {
                float x = -34f + i * 5f, y = Mathf.Sin(i * 2.3f) * 11f, h = 62f + b + (i > 6 ? 9f : 0f) - Mathf.Abs(i - 7f) * 1.2f;
                MsSpike(V3(x + 4f, y, h), V3(x - 7f, y * 1.3f, h - 5f), 4.6f, i % 3 == 0 ? hi : wool, 6);
            }
            MsLimb(V3(-39f, 0f, 48f + b), V3(-47f, Mathf.Sin(stomp) * 4f, 30f + b), 3f, 1.6f, lo, 6); MsBlob(-47.4f, Mathf.Sin(stomp) * 4f, 28f + b, 2.6f, 2.6f, 4f, lo);
            float nod = Mathf.Sin(stomp * 0.8f) * 0.05f;
            MsPart(V3(34f, 0f, 58f + b), 0.12f + nod);                                                        // the head
            MsBlob(4f, 0f, 0f, 15f, 15f, 16f, wool); MsBlob(0f, 0f, 13f, 11f, 10.4f, 8f, lo); MsBlob(1f, 0f, 19f, 5.6f, 6f, 5f, hi);
            for (int s1 = -1; s1 <= 1; s1 += 2)
            {
                MsBlob(V3(-3f, s1 * 15f, -1f), V3(0.8f, s1 * 0.5f, 0f), V3(-s1 * 0.5f, 0.8f, 0f), Vector3.forward, 7f, 3f, 8.4f, lo);
                m3Bias = 1.5f; MsBlob(15f, s1 * 8f, 2.4f, 2f, 2f, 2.2f, lo); m3Bias = 3f; MsGlow(16.6f, s1 * 8.4f, 2.6f, 1.1f, 1.2f, 1.3f, MfEye); m3Bias = 0f;
                Vector3 p = V3(12f, s1 * 8f, -9f);                                                            // a tusk: down, out, then curled up and in
                msGloss = 0.8f;
                MsBlob(p.x - 1f, p.y, p.z, 4.6f, 4.6f, 4.6f, wool);
                for (int i = 1; i <= 7; i++)
                {
                    float u = i / 7f, iu = 1f - u;
                    Vector3 q = V3(12f * iu * iu * iu + 3f * iu * iu * u * 28f + 3f * iu * u * u * 46f + u * u * u * 38f, s1 * (8f * iu * iu * iu + 3f * iu * iu * u * 17f + 3f * iu * u * u * 17f + u * u * u * 4f), -9f * iu * iu * iu + 3f * iu * iu * u * -26f + 3f * iu * u * u * -20f + u * u * u * 2f);
                    if (i < 7) MsLimb(p, q, 3.7f - 2.4f * (u - 1f / 7f), 3.7f - 2.4f * u, MfTusk, 8); else MsSpike(p, q, 1.6f, MfTusk, 7);
                    p = q;
                }
                msGloss = 0.05f;
            }
            Vector3 t0 = V3(15f, 0f, -5f);                                                                    // the trunk
            float sway = Mathf.Sin(stomp * 0.8f) * 4f;
            for (int i = 1; i <= 6; i++)
            {
                float u = i / 6f;
                Vector3 q = V3(15f + 9f * Mathf.Sin(u * 2.4f) + 6f * u * u, sway * u * u, -5f - 33f * u + 8f * u * u * u);
                MsLimb(t0, q, 6.4f - 3.2f * (u - 1f / 6f), 6.4f - 3.2f * u, i % 2 == 0 ? lo : lo.Mix(wool, 0.4f), 9);
                t0 = q;
            }
            MsThingEnd();
        }

        /// The Tidal Tusker: a spirit elephant; `k` its size, `lift` how far its front has reared (0..1), the trunk after its target.
        void MsTusker(Zone z, TkView v, float k, float rear, float alpha, float t)
        {
            if (!MsThingBegin(z.Id, v.Disp, v.Face, TkSize * k, TkSpirit, 80f, 0, alpha, v.Hurt > 0f ? 0.6f : 0f))
                return;
            if (BmAb("TidalTusker"))
            {
                AbTusker(z, v, rear, t);
                MsThingEnd();
                return;
            }
            float st = Mathf.Sin(v.Step * 0.14f), ct = Mathf.Cos(v.Step * 0.14f);
            Rgba skin = TkSkin, dark = TkSkinDark, light = TkSkinLight;
            msGloss = 0.45f;
            float rc = Mathf.Cos(rear * 0.55f), rs = Mathf.Sin(rear * 0.55f);  // (rearing: everything turns up round the hind feet)
            System.Func<Vector3, Vector3> turn = p => V3((p.x + 20f) * rc - (p.z - 4f) * rs - 20f, p.y, 4f + (p.x + 20f) * rs + (p.z - 4f) * rc);
            for (int i = 0; i < 4; i++)
            {
                float s = i % 2 == 0 ? -1f : 1f, ph = i == 0 || i == 3 ? 1f : -1f;
                Vector3 hip = turn(V3(i < 2 ? 13f : -16f, s * 11f, 24f)), foot = V3((i < 2 ? 13f : -17f) + st * 4f * ph, s * 13f, 3f + Mathf.Max(0f, ct * ph) * 2f * Mathf.Min(1f, v.Step));
                if (i < 2 && rear > 0.05f)
                    foot = Vector3.Lerp(foot, hip + V3(9f, 0f, -12f), Mathf.Clamp01(rear * 1.5f));
                MsLimb(hip, foot, 7.4f, 6f, dark, 10); MsBlob(foot.x + 0.6f, foot.y, foot.z - 1f, 6.8f, 6.4f, 2.6f, dark);
                for (int o = -1; o <= 1; o++)
                    MsBlob(foot.x + 6.4f, foot.y + o * 3f, foot.z - 1.4f, 1.4f, 1.4f, 1.3f, TkIvory);
            }
            MsPart(turn(V3(-3f, 0f, 34f)), -rear * 0.55f);
            MsBlob(-6f, 0f, 0f, 23f, 18.6f, 18f, skin); MsBlob(9f, 0f, 2f, 18f, 17.4f, 17.6f, skin.Mix(light, 0.15f));
            m3Bias = 1f;
            MsBlob(-4f, 0f, 9.4f, 11.6f, 16.4f, 10.4f, TkSpirit.Mix(skin, 0.45f));                             // the spirit blanket, its trim and clasp
            for (int s = -1; s <= 1; s += 2)
                MsHoop2(V3(-4f + s * 10.4f, 0f, 2f), Vector3.right, 18f, 0.9f, TkSpirit, 14);
            m3Bias = 3f; MsBlob(-4f, 0f, 20.4f, 3f, 3f, 1.4f, Rgba.Gold); m3Bias = 0f;
            float sw = Mathf.Sin(t * 5f);
            MsLimb(V3(-28f, 0f, 4f), V3(-34f, sw * 3f, -8f), 1.8f, 1.1f, dark, 6); MsBlob(-34.4f, sw * 3.2f, -10f, 1.8f, 1.8f, 3f, TkInk);
            MsWhole();
            MsPart(turn(V3(27f, 0f, 44f)), -rear * 0.4f);                                                     // the head
            MsBlob(0f, 0f, 0f, 12f, 12.4f, 13f, skin.Mix(light, 0.2f));
            float fl = v.Flap * 0.6f + Mathf.Sin(t * 3f) * 0.12f;
            for (int s = -1; s <= 1; s += 2)
            {
                MsBlob(-1f, s * 4.6f, 9f, 6.6f, 5.4f, 5.4f, skin.Mix(light, 0.35f));                           // the domes of its brow
                float ea = 0.5f + fl;                                                                        // an ear: a broad leaf swinging on its root
                Vector3 o = V3(-Mathf.Sin(ea), s * Mathf.Cos(ea), 0f), nrm = V3(Mathf.Cos(ea), s * Mathf.Sin(ea), 0f), c = V3(-1f, s * 9f, 2f) + o * 12f;
                MsBlob(c, o, nrm, Vector3.forward, 13f, 1.7f, 15f, skin.Mix(light, 0.3f));
                m3Bias = 1f; MsBlob(c + nrm * 1.3f, o, nrm, Vector3.forward, 9f, 1f, 10.6f, TkPink.Mix(skin, 0.4f)); m3Bias = 0f;
                m3Bias = 2f; MsBlob(8.6f, s * 7.6f, 2.6f, 1.8f, 1.6f, 1.8f, TkEye); MsGlow(10f, s * 8f, 3.2f, 0.6f, 0.6f, 0.6f, MWhite); m3Bias = 0f;
                msGloss = 1f;
                Vector3 a0 = V3(8f, s * 6f, -6f), a1 = V3(17f, s * 8.6f, -10f), a2 = V3(25f, s * 5.6f, -5f);
                MsLimb(a0, a1, 2.6f, 2f, TkIvory, 8); MsSpike(a1, a2, 2f, TkIvory, 7);
                msGloss = 0.45f;
            }
            float off = rear > 0.05f ? 0f : MathX.WrapPi(v.Trunk - v.Face);                                // the trunk: out toward what it sprays, curled up as it rears
            Vector3 prev = V3(10f, 0f, 0f);
            for (int i = 1; i <= 8; i++)
            {
                float u = i / 8f, g = off * u, far = 10f + 24f * u;
                Vector3 q = rear > 0.05f ? V3(10f + 14f * Mathf.Sin(u * 2.2f), 0f, 22f * u * u) : V3(10f + Mathf.Cos(g) * (far - 10f), Mathf.Sin(g) * (far - 10f), -12f * Mathf.Sin(u * MathX.Pi * 0.9f) - 2f * u);
                MsLimb(prev, q, 4.8f - 2.2f * (u - 0.125f), 4.8f - 2.2f * u, i % 2 == 0 ? skin.Mix(light, 0.35f) : skin.Mix(dark, 0.25f), 9);
                prev = q;
            }
            m3Bias = 1f; MsBlob(prev.x, prev.y, prev.z, 3f, 3f, 3f, z.Side != 0 ? TkFoam : light);
            MsThingEnd();
        }

        /// The Tortoise Oracle: a domed shell of raised scutes with a clock let into the top one, an old bearded head looking round.
        void MsTortoise(int id, V2 at, float t, float alpha)
        {
            if (!MsThingBegin(id, at, -MathX.Pi * 0.5f, 1f, ToMint, 100f, 0, alpha))
                return;
            if (BmAb("TortoiseOracle"))
            {
                AbTortoise(t);
                MsThingEnd();
                return;
            }
            float b = Mathf.Sin(t * 0.8f) * 1.2f, turn = Mathf.Sin(t * 0.35f) * 0.35f;
            Rgba skin = ToSkin, old = ToSkin.Mix(ToShell, 0.4f);
            msGloss = 0.12f;
            for (int i = 0; i < 4; i++)
            {
                float s = i % 2 == 0 ? -1f : 1f, x = i < 2 ? 27f : -29f;
                MsLimb(V3(x * 0.8f, s * 26f, 13f), V3(x, s * 37f, 6f), 9f, 8.4f, skin, 9); MsBlob(x + 1f, s * 39f, 3.6f, 9.4f, 8f, 4f, old);
                for (int c = -1; c <= 1; c++)
                    MsSpike(V3(x + 8f, s * 39f + c * 4f, 3f), V3(x + 12.4f, s * 39f + c * 4.6f, 1f), 1.6f, new Rgba(0.86f, 0.84f, 0.7f), 5);
            }
            MsSpike(V3(-42f, 0f, 10f), V3(-58f, 0f, 3f), 5f, skin, 7);
            MsBlob(0f, 0f, 14f + b, 49f, 45f, 8f, old);                                                       // the rim of the shell, then its dome
            for (int i = 0; i < 14; i++)
            {
                float a = i * MathX.Tau / 14f;
                MsBlob(Mathf.Cos(a) * 46f, Mathf.Sin(a) * 42f, 15f + b, 8.4f, 8.4f, 4f, i % 2 == 0 ? ToShell : ToShell.Mix(ToScute, 0.3f));
            }
            msGloss = 0.4f;
            MsBlob(0f, 0f, 15f + b, 45f, 41f, 29f, ToShell);
            m3Bias = 2f;
            for (int ring = 0; ring < 2; ring++)                                                              // the scutes: six round the top one, ten lower
            {
                int n = ring == 0 ? 6 : 10;
                float tilt = ring == 0 ? 0.68f : 1.14f;
                for (int i = 0; i < n; i++)
                {
                    float a = (i + ring * 0.5f) * MathX.Tau / n, c = Mathf.Cos(a), s = Mathf.Sin(a), ct = Mathf.Cos(tilt), st = Mathf.Sin(tilt);
                    Vector3 p = V3(c * st * 45f, s * st * 41f, 15f + b + ct * 29f), up = V3(c * st / 45f, s * st / 41f, ct / 29f).normalized, side = V3(-s, c, 0f), fwd = Vector3.Cross(side, up);
                    MsBlob(p, fwd, side, up, ring == 0 ? 11f : 9.4f, ring == 0 ? 12f : 10.4f, 3.4f, i % 2 == 0 ? ToShell.Mix(ToScute, 0.34f) : ToShell.Mix(ToScute, 0.18f));
                    if (ring == 0) { m3Bias = 3f; MsBlob(p + up * 2f, fwd, side, up, 5.4f, 6f, 2.4f, ToScute.Mix(ToShell, 0.35f)); m3Bias = 2f; }
                }
            }
            m3Bias = 4f;
            MsBlob(0f, 0f, 43f + b, 14f, 14f, 3.4f, ToShell.Darkened(0.2f));                                  // the clock on it
            m3Bias = 6f;
            MsHoop2(V3(0f, 0f, 46f + b), Vector3.forward, 11.6f, 1.2f, ToGold, 16);
            for (int i = 0; i < 12; i++)
                MsGlow(Mathf.Cos(i * MathX.Tau / 12f) * 9f, Mathf.Sin(i * MathX.Tau / 12f) * 9f, 46.6f + b, 0.8f, 0.8f, 0.6f, ToMint);
            m3Bias = 8f;
            float h0 = t * 0.6f + MathX.Pi * 0.5f, h1 = t * 0.05f + MathX.Pi * 0.5f;
            MsVein(V3(0f, 0f, 47.4f + b), V3(Mathf.Cos(h0) * 8.6f, Mathf.Sin(h0) * 8.6f, 47.4f + b), 0.9f, ToMint); MsVein(V3(0f, 0f, 47.4f + b), V3(Mathf.Cos(h1) * 5.4f, Mathf.Sin(h1) * 5.4f, 47.4f + b), 1.1f, ToMint);
            m3Bias = 0f; msGloss = 0.12f;
            Vector3 n0 = V3(38f, 0f, 17f + b), n1 = V3(38f + 17f * Mathf.Cos(turn), 17f * Mathf.Sin(turn), 27f + b);
            MsLimb(n0, n1, 8.4f, 7f, old, 9);
            for (int i = 0; i < 2; i++)                                                                       // folds of the neck
                MsBlob(Vector3.Lerp(n0, n1, 0.35f + i * 0.35f), Vector3.right, Vector3.up, Vector3.forward, 5f, 8.8f - i, 8.8f - i, i == 0 ? skin : old);
            MsPart(n1 + V3(3f, 0f, 3f), 0.12f, turn);
            MsBlob(3f, 0f, 0f, 12f, 9.6f, 9f, skin.Mix(MWhite, 0.06f)); MsBlob(11f, 0f, -2f, 6f, 6.4f, 5f, skin);
            m3Bias = 1.5f;
            for (int s = -1; s <= 1; s += 2)
            {
                bool shut = t % 4.2f < 0.18f;
                MsBlob(8f, s * 6.6f, 3f, 3.2f, 2.8f, 3f, old);
                m3Bias = 3f; if (!shut) { MsBlob(9.4f, s * 7.8f, 3f, 1.7f, 1.5f, 1.8f, new Rgba(0.05f, 0.07f, 0.06f)); MsGlow(10.6f, s * 8.6f, 3.8f, 0.5f, 0.5f, 0.5f, ToMint); }
                MsLimb(V3(8f, s * 5f, 6.4f), V3(5f, s * 10.4f, 5.4f), 1.2f, 0.7f, new Rgba(0.9f, 0.92f, 0.86f), 5);  // its brows
                m3Bias = 1.5f;
            }
            m3Bias = 0f;
            for (int i = -2; i <= 2; i++)                                                                     // the beard
                MsSpike(V3(10f - Mathf.Abs(i), i * 2.2f, -5f), V3(9f + Mathf.Sin(t * 1.2f + i) * 0.8f, i * 1.6f, -17f + Mathf.Abs(i) * 2.6f), 2.2f, new Rgba(0.9f, 0.92f, 0.86f), 6);
            MsThingEnd();
        }

        /// The Land Shark in the air at `at`, `up` off the floor, its nose `pitch` up, its jaws `open` wide.
        void MsLandShark(Zone z, V2 at, float up, float pitch, float size, float open, float t)
        {
            if (!MsThingBegin(z.Id, at, z.Aim, 1.15f * size, SharkFoam, 110f, 0, 1f, 0f, up))
                return;
            if (BmAb("LandShark"))
            {
                AbLandShark(pitch, open, t);
                MsThingEnd();
                return;
            }
            float wag = Mathf.Sin(t * 14f) * 5f;
            msGloss = 0.8f;
            MsPart(V3(0f, 0f, 16f), -pitch);
            MsBlob(2f, 0f, 0f, 36f, 14.6f, 14.6f, SharkBody); MsBlob(4f, 0f, -4.4f, 33f, 12.8f, 11.4f, SharkBelly);
            MsLimb(V3(-24f, 0f, 0f), V3(-50f, wag * 0.4f, 1f), 10.4f, 4.4f, SharkBody, 11); MsLimb(V3(-50f, wag * 0.4f, 1f), V3(-64f, wag, 2f), 4.4f, 2.6f, SharkBody, 8);
            for (int s = 0; s < 2; s++)                                                                       // the tail's two lobes, the back fin
            {
                float h = s == 0 ? 27f : -18f;
                MsE(V3(-56f, wag * 0.6f, 2f), V3(-66f, wag, 2f)); MsE(V3(-70f, wag * 1.2f, 2f + h * 0.6f), V3(-78f, wag * 1.3f, 2f + h * 0.5f)); MsE(V3(-84f, wag * 1.5f, 2f + h), V3(-86f, wag * 1.5f, 2f + h * 0.94f));
                MsSheet(SharkBody);
            }
            MsSpike(V3(-2f, 0f, 10f), V3(-20f, 0f, 38f), 7f, SharkBody, 5); MsSpike(V3(6f, 0f, 9f), V3(-10f, 0f, 27f), 6f, SharkBody.Mix(MWhite, 0.1f), 5);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 r = V3(10f, s * 11f, -5f);                                                            // a side fin
                MsE(r + V3(7f, 0f, 0f), r - V3(7f, 0f, 0f)); MsE(r + V3(-2f, s * 15f, -7f), r + V3(-13f, s * 13f, -6f)); MsE(r + V3(-14f, s * 25f, -12f), r + V3(-16f, s * 24.6f, -12f));
                MsSheet(SharkBody);
                m3Bias = 1.5f;
                for (int g = 0; g < 3; g++)
                    MsVein(V3(17f - g * 5f, s * (13f + g * 0.4f), 5f), V3(15f - g * 5f, s * (13.4f + g * 0.4f), -5f), 0.8f, SharkEdge);
                m3Bias = 3f;
                MsBlob(41f, s * 8.6f, 5.6f, 2.6f, 2f, 2.6f, SharkEdge); MsGlow(42.6f, s * 10f, 6.4f, 0.9f, 0.8f, 0.9f, SharkTooth);
                m3Bias = 0f;
            }
            Vector3 n = V3(28f, 0f, 3f);                                                                      // the snout, and the jaw dropped open
            MsLimb(n, V3(56f, 0f, 3f), 11.6f, 5f, SharkBody, 11); MsBlob(60f, 0f, 3f, 6f, 4.6f, 4.2f, SharkBody);
            float ja = 0.1f + 0.62f * open;
            Vector3 jd = V3(Mathf.Cos(ja), 0f, -Mathf.Sin(ja)), j0 = V3(27f, 0f, -5f), j1 = j0 + jd * 26f;
            MsLimb(j0, j1, 8.6f, 4.2f, SharkBelly, 10);
            if (open > 0.05f)
            {
                m3Bias = 1f;
                MsBlob(Vector3.Lerp(j0, V3(48f, 0f, -2f), 0.5f) + jd * 4f, jd, Vector3.up, V3(Mathf.Sin(ja), 0f, Mathf.Cos(ja)), 13f, 6.6f, 5f * open + 1f, SharkMouth);
            }
            m3Bias = 2f;
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 6; i++)
                {
                    float q = i / 5f, y = s * Mathf.Lerp(8f, 2.4f, q);
                    Vector3 a = V3(35f + q * 25f, y, -2.6f + q * 1.4f), c = j0 + jd * (9f + q * 17f) + V3(0f, y * 0.86f, 5f - q * 1.6f);
                    MsSpike(a, a + V3(-0.6f, 0f, -6f), 1.7f, SharkTooth, 4); MsSpike(c, c + V3(-0.4f, 0f, 5.4f), 1.5f, SharkTooth, 4);
                }
            MsThingEnd();
        }

        /// One beast of the Stampede: 0 a bison, 1 a boar, 2 a stag, spirit green with bone horns.
        void MsStampeder(int id, V2 at, float ang, int kind, float run, float a)
        {
            if (!MsThingBegin(id, at, ang, kind == 0 ? 1f : 0.86f, StampedeLight, 44f, 0, a))
                return;
            if (BmAb(herdNames[kind]))
            {
                AbStampeder(kind, run);
                MsThingEnd();
                return;
            }
            float sn = Mathf.Sin(run * 1.6f), cs = Mathf.Cos(run * 1.6f), b = Mathf.Abs(cs) * 2.2f, pitch = sn * 0.1f;
            Rgba body = StampedeGreen, deep = StampedeDeep, bone = StampedeBone;
            float hip = kind == 1 ? 12f : kind == 0 ? 16f : 19f, th = kind == 2 ? 1.9f : 3f, len = kind == 1 ? 11f : 13f;
            msGloss = 0.3f;
            for (int i = 0; i < 4; i++)
            {
                float s = i % 2 == 0 ? -1f : 1f, fore = i < 2 ? 1f : -1f, k = (fore > 0f ? sn : -sn) * 8f + s * 1.4f, lift = Mathf.Max(0f, fore * cs) * 4f;
                Vector3 h = V3(fore * len * 0.8f, s * (kind == 0 ? 6f : 4.4f), hip + b), f = V3(fore * len * 0.85f + k, s * 5f, 1f + lift), kn = Vector3.Lerp(h, f, 0.5f) + V3(fore * 1.6f, 0f, 0f);
                MsLimb(h, kn, th * 1.5f, th, deep, 7); MsLimb(kn, f, th, th * 0.7f, deep, 6); MsBlob(f.x + 0.6f, f.y, f.z, th, th * 0.9f, 1.3f, bone);
            }
            MsPart(V3(0f, 0f, hip + 4f + b), pitch);
            Vector3 head;
            if (kind == 0)
            {
                MsBlob(-8f, 0f, 0f, 14f, 9f, 9f, body); MsBlob(6f, 0f, 4f, 13f, 11f, 13f, deep); MsBlob(4f, 0f, 12f, 8f, 6.4f, 6f, body);
                head = V3(18f, 0f, 1f);
                MsBlob(head.x, 0f, head.z, 7.4f, 7f, 8f, deep); MsBlob(head.x + 5f, 0f, head.z - 3f, 5f, 4.6f, 4.4f, body);
                MsSpike(head + V3(0f, 0f, -6f), head + V3(1f, 0f, -14f), 3.6f, deep, 6);                       // its beard
            }
            else if (kind == 1)
            {
                MsBlob(-4f, 0f, 0f, 14f, 8.4f, 8.6f, body); MsBlob(6f, 0f, 1f, 9.4f, 8f, 9f, deep);
                for (int i = 0; i < 6; i++)
                    MsSpike(V3(-10f + i * 4f, 0f, 7f), V3(-13f + i * 4f, 0f, 13f), 1.9f, bone, 5);
                head = V3(15f, 0f, -1f);
                MsLimb(head - V3(2f, 0f, 0f), head + V3(8f, 0f, -2f), 6f, 3.4f, body, 9); MsBlob(head.x + 9.4f, 0f, head.z - 2.2f, 1.6f, 3f, 2.8f, deep);
            }
            else
            {
                MsBlob(-5f, 0f, 0f, 13f, 6.6f, 7f, body); MsBlob(7f, 0f, 1f, 8f, 6f, 7.4f, body.Mix(deep, 0.3f));
                head = V3(18f, 0f, 14f);
                MsLimb(V3(10f, 0f, 3f), head, 5f, 3.4f, body, 9); MsLimb(head, head + V3(8f, 0f, -3f), 3.8f, 2.2f, StampedeLight, 8);
            }
            m3Bias = 1f;
            for (int i = 0; i < 3; i++)                                                                       // runes along its back
                MsGlow(-12f + i * 6f, 0f, (kind == 2 ? 6.4f : 8.4f) + (kind == 0 ? i * 1.5f : 0f), 1.8f, 1f, 0.8f, StampedeLight);
            m3Bias = 0f;
            for (int s = -1; s <= 1; s += 2)
            {
                msGloss = 0.8f;
                if (kind == 0)
                {
                    Vector3 h1 = head + V3(1f, s * 11f, 5f);
                    MsLimb(head + V3(0f, s * 5f, 5f), h1, 2.4f, 1.9f, bone, 7); MsSpike(h1, h1 + V3(5f, s * 1f, 8f), 1.9f, bone, 6);
                }
                else if (kind == 1)
                {
                    Vector3 h1 = head + V3(9f, s * 5f, -2f);
                    MsLimb(head + V3(5f, s * 3f, -4f), h1, 1.3f, 1.1f, bone, 6); MsSpike(h1, h1 + V3(3f, s * 0.6f, 6f), 1.1f, bone, 5);
                    MsSpike(head + V3(-1f, s * 4f, 4f), head + V3(-4f, s * 6f, 9f), 1.8f, deep, 5);
                }
                else
                {
                    Vector3 h0 = head + V3(-1f, s * 1.8f, 3f), h1 = h0 + V3(-3f, s * 6f, 8f), h2 = h1 + V3(3f, s * 5f, 8f);
                    MsLimb(h0, h1, 1.2f, 1f, bone, 5); MsSpike(h1, h2, 1f, bone, 5); MsSpike(Vector3.Lerp(h0, h1, 0.5f), h0 + V3(6f, s * 4f, 7f), 0.9f, bone, 5); MsSpike(h1, h1 + V3(-5f, s * 2f, 7f), 0.9f, bone, 5);
                }
                msGloss = 0.3f;
                m3Bias = 3f; MsGlow(head.x + (kind == 0 ? 5.4f : 3f), s * (kind == 0 ? 4.6f : kind == 1 ? 4.4f : 3f), head.z + 1.6f, 1.1f, 1.1f, 1.1f, MWhite); m3Bias = 0f;
            }
            MsLimb(V3(kind == 1 ? -17f : -20f, 0f, 2f), V3(-25f, sn * 3f, kind == 0 ? -7f : 4f), 1.4f, 0.8f, deep, 5);
            MsThingEnd();
        }

        /// Honey Raid's giant bee, `up` off the floor, its honey pot slung under it while it's full.
        void MsGiantBee(Zone z, V2 at, float aim, float up, float alpha, bool full, float t)
        {
            if (!MsThingBegin(z.Id * 2, at, aim, 1f, HoneyLight, 130f, 0, alpha, 0f, up - 60f))
                return;
            if (BmAb("HoneyBee"))
            {
                AbHoneyBee(z.Id, full, t);
                MsThingEnd();
                return;
            }
            MsBeelet(HoneyAmber, new Rgba(0.17f, 0.1f, 0.05f), 5f, z.Id, t);
            if (full)
            {
                msGloss = 0.7f;
                MsO(-6f, -24f, 9f, 9f); MsO(-6f, -18f, 14f, 14f); MsO(-6f, -8f, 15f, 15f); MsO(-6f, -2f, 10f, 10f); MsO(-6f, 0f, 12f, 12f); MsLathe(HrDeep, 14);
                m3Bias = 1f; MsBlob(-6f, 0f, 0f, 10f, 10f, 3f, HoneyLight); MsBlob(5f, 4f, -8f, 4f, 3f, 7f, HoneyAmber);
                for (int s = -1; s <= 1; s += 2)
                    MsLimb(V3(-6f, s * 11f, -1f), V3(-2f, s * 10f, 12f), 1.4f, 1.4f, new Rgba(0.17f, 0.1f, 0.05f), 5);
            }
            MsThingEnd();
        }

        /// One of the Bone Phalanx: a skeleton behind a tall ribbed shield, its spear over it, thrust by `th`; hp cracks the shield.
        void MsPhalanxer(int id, V2 at, float ang, float hp, float walk, float th, float a, float s, float t)
        {
            if (!MsThingBegin(id, at, ang, s * 1.05f, BoneSoul, 44f, (hp < 0.34f ? 2 : hp < 0.67f ? 1 : 0) + (int)(th * 6f) * 4, a))
                return;
            if (BmAb("BoneSoldier"))
            {
                AbPhalanxer(hp, walk, th, t);
                MsThingEnd();
                return;
            }
            float st = Mathf.Sin(walk), b = Mathf.Abs(Mathf.Cos(walk)) * 1.2f, lean = 1.4f;
            msGloss = 0.25f;
            for (int q = -1; q <= 1; q += 2)
            {
                float k = st * q * 4.4f;
                Vector3 hip = V3(-8f, q * 2.6f, 11.6f + b), foot = V3(-8f + k, q * 3.4f, 0.9f), knee = Vector3.Lerp(hip, foot, 0.5f) + V3(1.8f, 0f, 0f);
                MsLimb(hip, knee, 1f, 0.8f, BoneMid, 6); MsLimb(knee, foot, 0.85f, 0.7f, BoneDark, 6); MsBlob(foot.x + 1.3f, foot.y, 0.9f, 2.4f, 1.2f, 0.9f, BoneMid);
            }
            MsBlob(-8f, 0f, 12.2f + b, 2.2f, 3.8f, 1.8f, BoneMid);
            for (int k = 0; k < 4; k++)
                MsBlob(-8f + k * lean * 0.25f, 0f, 14f + k * 2.2f + b, 1.1f, 1.1f, 1f, BoneDark);
            MsGlow(-6.4f, 0f, 19f + b, 1.6f, 1.6f, 1.6f, BoneSoul);
            for (int k = 0; k < 3; k++)
                for (int q = -1; q <= 1; q += 2)
                {
                    float z = 22f - k * 2.2f + b, o = 5f - k * 0.5f;
                    MsLimb(V3(-7.6f, 0f, z), V3(-6.6f, q * o, z - 0.4f), 0.65f, 0.65f, BoneWhite, 5); MsLimb(V3(-6.6f, q * o, z - 0.4f), V3(-3.4f, q * o * 0.45f, z - 1f), 0.65f, 0.5f, BoneWhite, 5);
                }
            MsLimb(V3(-7f, -6.4f, 24f + b), V3(-7f, 6.4f, 24f + b), 1f, 1f, BoneWhite, 6);
            MsArm(V3(-7f, -6.4f, 24f + b), V3(0.6f, -3f, 17f + b), V3(-0.3f, -0.8f, -0.5f), 12f, 0.9f, 0.8f, 0.9f, BoneWhite, BoneMid);
            float reach = th * 11f;
            Vector3 grip = V3(-1f + reach * 0.8f, 8f, 25.4f + b);                                             // the spear, over the shield's shoulder
            MsArm(V3(-7f, 6.4f, 24f + b), grip, V3(-0.6f, 0.7f, -0.3f), 12.6f, 0.9f, 0.8f, 0.9f, BoneWhite, BoneMid);
            Vector3 d = V3(1f, -0.04f, -0.12f).normalized;
            MsLimb(grip - d * 17f, grip + d * 17f, 0.95f, 0.85f, BoneShaft, 6);
            msGloss = 0.9f;
            MsLimb(grip + d * 16f, grip + d * 18f, 1.4f, 1.6f, BoneRim, 6); MsSpike(grip + d * 18f, grip + d * 27f, 2f, BoneWhite, 4);
            msGloss = 0.25f;
            MsPart(V3(-6f, 0f, 30f + b), 0.06f); MsSkullOf(1.12f, true, t); MsWhole();
            for (int i = 0; i < 5; i++)                                                                       // the shield: five long bones side by side, bowed
            {
                float u = (i - 2f) / 2f, y = u * 9.4f, x = 5.4f - u * u * 2.6f, top = 25f - u * u * 3f - (hp < 0.34f && i == 3 ? 7f : 0f);
                MsLimb(V3(x, y, 3.6f + u * u * 1.6f), V3(x, y, top), 2.7f, 2.7f, i % 2 == 0 ? BoneShield : BoneShield2, 8);
            }
            m3Bias = 2f;
            for (int k = 0; k < 2; k++)                                                                       // its iron straps and boss
            {
                float z = 8.6f + k * 11.4f;
                MsLimb(V3(5.6f, -9.8f, z), V3(8f, -3.4f, z), 1f, 1f, BoneRim, 5); MsLimb(V3(8f, -3.4f, z), V3(8f, 3.4f, z), 1f, 1f, BoneRim, 5); MsLimb(V3(8f, 3.4f, z), V3(5.6f, 9.8f, z), 1f, 1f, BoneRim, 5);
            }
            MsPart(V3(7.8f, 0f, 14.6f), 0.1f); MsSkullOf(0.82f, false, t); MsWhole();
            m3Bias = 4f;
            if (hp < 0.67f)
            {
                MsVein(V3(8f, -7f, 22f), V3(8.6f, -4f, 17f), 0.6f, BoneCrack); MsVein(V3(8.6f, -4f, 17f), V3(8f, -7.4f, 11f), 0.6f, BoneCrack);
            }
            if (hp < 0.34f)
            {
                MsVein(V3(7.4f, 7f, 18f), V3(8.6f, 4.4f, 12f), 0.6f, BoneCrack); MsVein(V3(8.6f, 4.4f, 12f), V3(8f, 6f, 5f), 0.6f, BoneCrack);
            }
            MsThingEnd();
        }
    }
}
