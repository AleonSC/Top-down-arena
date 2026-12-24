using UnityEngine;

namespace Arena
{
    /// Zombie Infection's horde (and the Lich's Grave Caller) as sculpted figures in the 3D view (Docs/Models3D.md; the kit: Sculpt.cs):
    ///   Shambler   stooped, arms out ahead      Runner    lean, flat out, its arms flung behind   Crawler   legless, dragging itself on roots
    ///   Bloater    a belly swelling to burst    Spitter   a glowing throat sac                    Shrieker  long hair, a mouth far too wide
    ///   Mender     a gown and a green cross     Grave Caller  a hooded robe, a cross on its back, soul light in its hands
    public partial class ArenaApp
    {
        static readonly Rgba MsBone = new Rgba(0.88f, 0.86f, 0.72f), MsDeadEye = new Rgba(0.92f, 1f, 0.5f), MsMaw = new Rgba(0.09f, 0.05f, 0.06f);

        static void MsDead(Rgba col, out Rgba flesh, out Rgba dark)
        {
            flesh = col.Mix(new Rgba(0.55f, 0.6f, 0.45f), 0.25f);
            dark = col.Mix(new Rgba(0.07f, 0.12f, 0.08f), 0.65f);
        }

        /// A dead arm: a torn sleeve, a clawed hand reaching the way the arm goes.
        void MsDeadArm(Vector3 sh, Vector3 hand, Vector3 bend, float len, Rgba sleeve, Rgba flesh, float thick = 1f)
        {
            Vector3 d = (hand - sh).normalized, side = Vector3.Cross(Vector3.forward, d);
            side = side.sqrMagnitude < 0.01f ? Vector3.up : side.normalized;
            MsLimb(sh, sh + (hand - sh) * 0.3f, 3.7f * thick, 3.3f * thick, sleeve);
            MsArm(sh, hand, bend, len, 2.7f * thick, 2.3f * thick, 1.9f * thick, flesh, flesh);
            MsBlob(hand + d * 1.4f, d, side, Vector3.Cross(d, side), 2.7f * thick, 2.3f * thick, 1.6f * thick, flesh);
            for (int q = -1; q <= 1; q++)
                MsSpike(hand + d * 2.6f + side * (q * 1.5f * thick), hand + d * (6.8f * thick) + side * (q * 2.6f * thick) - V3(0f, 0f, 2.2f), 0.95f * thick, flesh, 5);
        }

        /// A dead head round its part's middle: sunken lit eyes, the jaw hanging `gape` further than slack, matted hair (none: alpha 0).
        void MsDeadHead(Rgba flesh, Rgba dark, Rgba eye, float gape, Rgba hair)
        {
            MsBlob(0f, 0f, 0f, 6f, 5.6f, 6.2f, flesh);
            MsBlob(3f, 0f, -4.2f - gape * 0.8f, 4f, 4.2f, 2.6f, flesh.Mix(dark, 0.3f));      // the jaw
            m3Bias = 1.5f;
            MsBlob(4.4f, 0f, -2.6f - gape * 0.4f, 2.2f, 3.2f, 1.7f + gape * 0.5f, MsMaw);
            for (int s = -1; s <= 1; s += 2)
            {
                MsBlob(4.7f, s * 2.4f, 0.9f, 1.7f, 1.8f, 1.8f, dark);
                m3Bias = 2f; MsGlow(6f, s * 2.4f, 1f, 0.8f, 1.1f, 1.1f, eye); m3Bias = 1.5f;
            }
            if (hair.A > 0f)
                MsBlob(-2f, 0f, 2.4f, 5.2f, 5.4f, 4.6f, hair);
            m3Bias = 0f;
        }

        /// The Shambler: one of the infected, stooped, dragging a foot, its arms out ahead: green flesh through a torn shirt, bared
        /// ribs, a slack jaw, lit eyes and spore caps grown from its back.
        void MsShambler(Enemy e, Rgba col, float t)
        {
            if (BmZombie(e, t))
                return;
            float sway = Mathf.Sin(t * 1.7f + e.Id * 1.3f), k = 0.7f + 0.06f * ((e.Id * 7) % 5);
            bool soul = (e.Phase & Zombies.PhCalled) != 0;
            MsDead(col, out Rgba flesh, out Rgba dark);
            Rgba shirt = new Rgba(0.42f, 0.37f, 0.42f).Mix(col, 0.12f), jeans = new Rgba(0.22f, 0.26f, 0.36f), bone = MsBone,
                eye = soul ? SoulEye : MsDeadEye;
            float b = MsLegs(e, 17f, 5.4f, 3f, jeans, flesh, dark, 7f);
            msGloss = 0.15f;
            MsBlob(-1f, 0f, 17f, 6f, 7.6f, 4.6f, jeans);
            MsPart(V3(-1f, 0f, 18f + b), 0.42f, 0f, sway * 0.08f);
            MsO(0f, 0f, 5.4f, 7f); MsO(0f, 5f, 5.4f, 7f); MsO(0.6f, 12f, 7f, 10f); MsO(0f, 17f, 5f, 8f); MsO(0f, 19.5f, 2.6f, 3.4f);
            MsLathe(shirt, 14, 0, 0.05f);
            m3Bias = 1.2f;
            MsBlob(4.6f, 2.5f, 8.5f, 2.9f, 4f, 5f, dark);                    // the wound, and the ribs across it
            m3Bias = 2.4f;
            for (int q = 0; q < 3; q++)
                MsLimb(V3(7f, -0.8f, 6f + q * 2.7f), V3(6f, 5.6f, 6.6f + q * 2.7f), 0.75f, 0.55f, bone, 5);
            m3Bias = 0f;
            MsLimb(V3(-6f, 4f, 13f), V3(-9f, 5f, 17f), 1.4f, 1.1f, bone.Mix(col, 0.4f));   // the spore caps
            MsBlob(-9.6f, 5.2f, 18f, 4f, 4f, 2.6f, col.Mix(Rgba.White, 0.15f));
            MsLimb(V3(-6f, -2f, 14f), V3(-9f, -3f, 19f), 1.4f, 1.1f, bone.Mix(col, 0.4f));
            MsBlob(-9.6f, -3.2f, 20.4f, 5f, 5f, 3.2f, col.Mix(Rgba.White, 0.15f));
            m3Bias = 1.5f;
            MsGlow(-11f, -4.5f, 22.4f, 1.2f, 1.2f, 0.9f, eye); MsGlow(-8.6f, -1f, 23f, 0.9f, 0.9f, 0.7f, eye); MsGlow(-10.4f, 6.4f, 20f, 0.9f, 0.9f, 0.7f, eye);
            m3Bias = 0f;
            Vector3 shR = MsAt(V3(0f, 9.6f, 15f)), shL = MsAt(V3(0f, -9.6f, 15f)), neck = MsAt(V3(2f, 0f, 20f));
            MsWhole();
            for (int s = -1; s <= 1; s += 2)                                  // the reaching arms, one higher
            {
                Vector3 hand = V3(24f * k + (s > 0 ? 3f : -2f), s * 8.5f, 27f + b + sway * s * 2.5f + (s > 0 ? 3f : -3f));
                MsDeadArm(s > 0 ? shR : shL, hand, V3(0f, s * 0.6f, -1f), 22f, shirt, flesh);
            }
            MsPart(neck + V3(2f, 0f, 5f), 0.15f, 0f, 0.28f + sway * 0.1f);    // the head, lolling
            MsDeadHead(flesh, dark, eye, 0f, new Rgba(0.2f, 0.19f, 0.16f));
            MsWhole();
        }

        /// The Runner: starved and quick, bent into its sprint, its hands flung out behind it, a hood in rags.
        void MsRunner(Enemy e, Rgba col, float t)
        {
            if (BmZombie(e, t))
                return;
            MsWalk(e, out float swing, out float amt, out V2 mv);
            MsDead(col, out Rgba flesh, out Rgba dark);
            Rgba rag = new Rgba(0.3f, 0.32f, 0.3f).Mix(col, 0.15f), shorts = new Rgba(0.24f, 0.2f, 0.26f);
            float b = MsLegs(e, 18f, 4f, 2.4f, shorts, flesh, flesh, 15f), lean = 0.55f + 0.25f * amt, tw = Mathf.Sin(t * 16f + e.Id);
            msGloss = 0.15f;
            MsBlob(-1f, 0f, 18f + b, 5f, 5.8f, 4f, shorts);
            MsPart(V3(-1f, 0f, 19f + b), lean, 0.1f * swing * amt);
            MsO(0f, 0f, 4f, 5f); MsO(0f, 5f, 3.8f, 4.8f); MsO(0.6f, 12f, 5.4f, 7.4f); MsO(0f, 16.5f, 3.8f, 6f); MsO(0f, 18.5f, 2f, 2.6f);
            MsLathe(rag, 12, 0, 0.12f);
            m3Bias = 1.4f;
            for (int q = 0; q < 3; q++)                                       // its ribs
                MsLimb(V3(5f, -3.4f, 5.5f + q * 2.5f), V3(5f, 3.4f, 5.5f + q * 2.5f), 0.7f, 0.7f, MsBone, 5);
            for (int q = 0; q < 4; q++)                                       // the backbone standing out
                MsSpike(V3(-4.4f, 0f, 4f + q * 3.6f), V3(-7.6f, 0f, 5f + q * 3.8f), 1.2f, MsBone, 5);
            m3Bias = 0f;
            Vector3 shR = MsAt(V3(0f, 7f, 14.5f)), shL = MsAt(V3(0f, -7f, 14.5f)), neck = MsAt(V3(1f, 0f, 19f));
            MsWhole();
            for (int s = -1; s <= 1; s += 2)
                MsDeadArm(s > 0 ? shR : shL, V3(Mathf.Lerp(10f, -10f, amt) - swing * s * 4f, s * (10f + tw * 0.8f), 25f + b + 4f * amt), V3(-0.2f, s * 1f, 0.6f), 21f, rag, flesh, 0.8f);
            MsPart(neck + V3(4f, 0f, 2f), 0.2f, 0f, tw * 0.08f);
            MsDeadHead(flesh, dark, MsDeadEye, 1.5f, Rgba.White.WithAlpha(0f));
            m3Bias = 1f;
            MsBlob(-1.8f, 0f, 1.6f, 6f, 6.3f, 6f, rag);                       // the hood, its tail behind
            MsSpike(V3(-5f, 0f, 2f), V3(-14f - 3f * amt, tw, 1f), 3.6f, rag, 7);
            m3Bias = 0f;
            MsWhole();
        }

        /// The Crawler: half a body, hauling itself along on its hands, roots trailing where its legs were; it rears up to hold you.
        void MsCrawler(Enemy e, Rgba col, float t)
        {
            if (BmZombie(e, t))
                return;
            MsWalk(e, out float swing, out float amt, out V2 mv);
            bool grab = (e.Phase & Zombies.PhGrab) != 0;
            MsDead(col, out Rgba flesh, out Rgba dark);
            Rgba rag = new Rgba(0.36f, 0.3f, 0.28f).Mix(col, 0.15f), root = new Rgba(0.2f, 0.42f, 0.24f);
            float rear = grab ? 0.6f : 0.95f + 0.05f * Mathf.Sin(t * 3f + e.Id);
            msGloss = 0.15f;
            for (int k = -2; k <= 2; k++)                                     // the roots
            {
                Vector3 a = V3(-9f, k * 2.6f, 5f), m = V3(-19f, k * 6f + 2f * Mathf.Sin(t * 5f + k), 3f), z = V3(-31f + Mathf.Abs(k) * 3f, k * 7f + 4f * Mathf.Sin(t * 5f + k + 1f), 1.6f);
                MsLimb(a, m, 2.4f, 1.7f, root, 7);
                MsLimb(m, z, 1.7f, 0.5f, root, 7);
            }
            MsPart(V3(-10f, 0f, 6f), rear);
            MsO(0f, 0f, 5f, 7f); MsO(0f, 6f, 5.4f, 7.6f); MsO(0.4f, 14f, 6.6f, 10.4f); MsO(0f, 19f, 4.6f, 8f); MsO(0f, 21.5f, 2.4f, 3f);
            MsLathe(rag, 14, 0, 0.12f);
            for (int q = 0; q < 4; q++)
                MsSpike(V3(-4.6f, 0f, 4f + q * 4.4f), V3(-8.6f, 0f, 5f + q * 4.4f), 1.6f, MsBone, 5);
            Vector3 shR = MsAt(V3(0f, 9.6f, 16f)), shL = MsAt(V3(0f, -9.6f, 16f)), neck = MsAt(V3(1.5f, 0f, 22f));
            MsWhole();
            for (int s = -1; s <= 1; s += 2)
            {
                float k = swing * s * amt;
                Vector3 hand = grab ? V3(24f, s * 9f, 22f + 2f * Mathf.Sin(t * 9f + s)) : V3(20f + 7f * k, s * 15f, 2.6f + Mathf.Max(0f, k) * 5f);
                MsDeadArm(s > 0 ? shR : shL, hand, V3(-0.2f, s * 1f, 0.8f), 25f, rag, flesh, 1.15f);
            }
            MsPart(neck + V3(4f, 0f, 2.5f), 0f, 0f, 0.15f * Mathf.Sin(t * 3f + e.Id));
            MsDeadHead(flesh, dark, MsDeadEye, 2f, new Rgba(0.16f, 0.2f, 0.14f));
            MsWhole();
        }

        /// The Bloater: a belly blown up tight and pulsing, boils lit from inside, small limbs and a head sunk into it.
        void MsBloater(Enemy e, Rgba col, float t)
        {
            if (BmZombie(e, t))
                return;
            MsDead(col, out Rgba flesh, out Rgba dark);
            float b = MsLegs(e, 13f, 7f, 4f, dark, flesh, dark, 5f), k = 1f + 0.09f * Mathf.Sin(t * 2.6f + e.Id);
            Rgba boil = new Rgba(0.93f, 1f, 0.45f);
            msGloss = 0.45f;
            MsBlob(0f, 0f, 24f + b, 16.5f * k, 18f * k, 15.5f * k, flesh);
            msGloss = 0.15f;
            MsBlob(-3f, 0f, 33f + b, 12f, 14.5f, 8f, new Rgba(0.4f, 0.36f, 0.42f));   // what's left of its shirt, burst open
            m3Bias = 3f;
            MsVein(V3(16f * k, -5f, 28f + b), V3(16.6f * k, 1f, 19f + b), 0.8f, dark);
            MsVein(V3(16.6f * k, 1f, 19f + b), V3(14.4f * k, 6f, 14f + b), 0.8f, dark);
            for (int q = 0; q < 9; q++)                                       // the boils
            {
                float a = (OrbHash(q * 7 + 1) - 0.5f) * 5f, z = OrbHash(q * 5 + 3) * 1.5f - 0.6f, c = Mathf.Cos(z), sz = 1.6f + 1.8f * OrbHash(q * 3 + 2);
                Vector3 n = V3(Mathf.Cos(a) * c, Mathf.Sin(a) * c, Mathf.Sin(z)), at = V3(n.x * 16f * k, n.y * 17.4f * k, 24f + b + n.z * 15f * k);
                m3Bias = 1f; MsBlob(at.x, at.y, at.z, sz * 1.3f, sz * 1.3f, sz * 1.3f, col.Mix(Rgba.White, 0.15f));
                m3Bias = 1.6f; MsBlob(at + n * sz * 0.8f, Vector3.right, Vector3.up, Vector3.forward, sz * 0.8f, sz * 0.8f, sz * 0.8f, boil.Mix(Rgba.White, 0.3f + 0.3f * Mathf.Sin(t * 5f + q)), false);
            }
            m3Bias = 0f;
            for (int s = -1; s <= 1; s += 2)
                MsDeadArm(V3(1f, s * 14f, 33f + b), V3(15f, s * 21f, 25f + b + Mathf.Sin(t * 2.6f + s)), V3(0f, s * 1f, -0.4f), 21f, new Rgba(0.4f, 0.36f, 0.42f), flesh, 1.2f);
            MsPart(V3(7f, 0f, 41f + b), 0.2f, 0f, 0.1f * Mathf.Sin(t * 1.7f + e.Id));
            MsDeadHead(flesh, dark, MsDeadEye, 0f, Rgba.White.WithAlpha(0f));
            MsWhole();
        }

        /// The Spitter: hunched over a throat sac of lit acid that swells as it spits, its jaw split wide, acid dripping.
        void MsSpitter(Enemy e, Rgba col, float t)
        {
            if (BmZombie(e, t))
                return;
            bool spit = (e.Phase & Zombies.PhAct) != 0;
            MsDead(col, out Rgba flesh, out Rgba dark);
            Rgba acid = new Rgba(0.72f, 1f, 0.48f), rag = new Rgba(0.33f, 0.35f, 0.44f).Mix(col, 0.15f);
            float b = MsLegs(e, 16f, 6f, 3.2f, rag, flesh, dark, 7f), k = spit ? 1.35f : 1f + 0.08f * Mathf.Sin(t * 4f + e.Id);
            msGloss = 0.15f;
            MsPart(V3(-2f, 0f, 16f + b), 0.55f);
            MsO(0f, 0f, 5.6f, 7.4f); MsO(0f, 6f, 6f, 8f); MsO(0f, 14f, 7.8f, 11.4f); MsO(-0.6f, 19f, 5.6f, 8f); MsO(0f, 21.5f, 2.6f, 3f);
            MsLathe(rag, 14, 0, 0.06f);
            for (int q = 0; q < 4; q++)                                       // fins of bone down its back
                MsSpike(V3(-6.6f, 0f, 5f + q * 4.6f), V3(-13f, 0f, 8f + q * 5f), 2.2f, acid.Mix(flesh, 0.4f), 5);
            Vector3 shR = MsAt(V3(0f, 10.4f, 16f)), shL = MsAt(V3(0f, -10.4f, 16f)), neck = MsAt(V3(1f, 0f, 21f));
            MsWhole();
            for (int s = -1; s <= 1; s += 2)
                MsDeadArm(s > 0 ? shR : shL, V3(12f, s * 14f, 12f + b), V3(-0.4f, s * 1f, 0f), 23f, rag, flesh);
            MsPart(neck + V3(4f, 0f, 3f), spit ? -0.3f : 0.1f);
            msGloss = 0.8f;
            MsBlob(3.6f, 0f, -7f, 6.4f * k, 7f * k, 6f * k, acid.Mix(flesh, 0.25f));  // the sac, and the acid lit in it
            m3Bias = 1.5f;
            MsGlow(5.6f * k, 0f, -7f, 4.6f * k, 4.8f * k, 4f * k, acid.Mix(Rgba.White, spit ? 0.4f : 0.1f));
            m3Bias = 0f;
            msGloss = 0.15f;
            MsDeadHead(flesh, dark, MsDeadEye, spit ? 3f : 1f, Rgba.White.WithAlpha(0f));
            for (int s = -1; s <= 1; s += 2)                                  // the jaw's two halves, open to the sides
                MsSpike(V3(2f, s * 4f, -3f), V3(11f, s * (spit ? 8f : 4.6f), -4f), 1.8f, MsBone, 5);
            if (spit)
                MsGlow(12f, 0f, -2f, 4.4f, 4.4f, 4.4f, acid);                 // the glob leaving its mouth
            else
                MsGlow(8.4f, 1.4f, -9f - 6f * Mathf.Repeat(t * 0.9f + e.Id * 0.37f, 1f), 0.8f, 0.8f, 1.5f, acid);
            MsWhole();
        }

        /// The Shrieker: a wasted thing in a burial gown, hair to its waist, a mouth far too wide; it throws its arms out and its head back to scream.
        void MsShrieker(Enemy e, Rgba col, float t)
        {
            if (BmZombie(e, t))
                return;
            MsWalk(e, out float swing, out float amt, out V2 mv);
            bool cry = (e.Phase & Zombies.PhAct) != 0;
            MsDead(col, out Rgba flesh, out Rgba dark);
            Rgba gown = new Rgba(0.68f, 0.72f, 0.64f).Mix(col, 0.25f), hair = new Rgba(0.1f, 0.13f, 0.11f);
            float b = 2f + Mathf.Sin(t * 2.2f + e.Id) * 1.4f, sway = swing * amt * 2f, sh = cry ? Mathf.Sin(t * 60f) * 0.5f : 0f;
            msGloss = 0.08f;
            MsO(-2f - amt * 4f + sway, 2f, 9f, 9.6f); MsO(-1f - amt * 2f, 10f + b, 7f, 7.8f); MsO(0f, 20f + b, 4.4f, 5.2f); MsO(0.4f, 29f + b, 5f, 7f); MsO(0f, 33f + b, 3.4f, 5f); MsO(0f, 36f + b, 1.8f, 2.2f);
            MsLathe(gown, 20, 0, 0.2f, t * 0.6f);
            m3Bias = 1f;
            MsVein(V3(5.2f, -2f, 29f + b), V3(5f, 2.4f, 25f + b), 0.7f, dark);
            m3Bias = 0f;
            for (int s = -1; s <= 1; s += 2)
                MsDeadArm(V3(0f, s * 6.4f, 32f + b), cry ? V3(5f, s * 25f, 41f + b + sh) : V3(13f, s * 7f, 22f + b), V3(-0.3f, s * 1f, cry ? -0.4f : -0.2f), cry ? 28f : 24f, gown, flesh, 0.8f);
            MsPart(V3(1.5f, 0f, 42f + b), cry ? -0.35f : 0.18f, sh * 0.1f, cry ? 0f : 0.2f * Mathf.Sin(t * 1.3f + e.Id));
            MsDeadHead(flesh.Mix(Rgba.White, 0.25f), dark, MsDeadEye, cry ? 6f : 2.4f, hair);
            if (cry)
            {
                m3Bias = 2.6f;
                MsGlow(5.6f, 0f, -5f, 1.4f, 2.2f, 3f, new Rgba(0.75f, 1f, 0.4f));
                m3Bias = 0f;
            }
            for (int q = -2; q <= 2; q++)                                     // the hair, in locks
            {
                float y = q * 2.3f, w = Mathf.Sin(t * 3f + q) * 1.2f + amt * 4f + (cry ? 5f : 0f), len = 20f - Mathf.Abs(q) * 2f;
                MsE(V3(-4f + Mathf.Abs(q) * 0.7f, y - 1.6f, 5f), V3(-4f + Mathf.Abs(q) * 0.7f, y + 1.6f, 5f));
                MsE(V3(-6.6f - w * 0.3f, y * 1.2f - 1.8f, -3f), V3(-6.6f - w * 0.3f, y * 1.2f + 1.8f, -3f));
                MsE(V3(-7f - w, y * 1.5f - 1.4f, -3f - len * 0.5f), V3(-7f - w, y * 1.5f + 1.4f, -3f - len * 0.5f));
                MsE(V3(-6.4f - w * 1.8f, y * 1.7f - 0.3f, 3f - len + (cry ? 5f : 0f)), V3(-6.4f - w * 1.8f, y * 1.7f + 0.3f, 3f - len + (cry ? 5f : 0f)));
                MsSheet(hair);
            }
            MsWhole();
        }

        /// The Mender: a dead nurse in a gown with a lit cross on its chest and its cap; its hands glow as it heals the horde.
        void MsMender(Enemy e, Rgba col, float t)
        {
            if (BmZombie(e, t))
                return;
            bool heal = (e.Phase & Zombies.PhAct) != 0;
            MsDead(col, out Rgba flesh, out Rgba dark);
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 4f + e.Id);
            Rgba gown = new Rgba(0.82f, 0.9f, 0.84f), lit = new Rgba(0.4f, 1f, 0.6f).Mix(Rgba.White, heal ? 0.55f : 0.3f * pulse), bag = new Rgba(0.3f, 0.24f, 0.2f);
            float b = MsLegs(e, 16f, 5f, 2.7f, gown, flesh, dark, 7f);
            msGloss = 0.1f;
            MsO(0f, 9f + b, 8f, 9.6f); MsO(0f, 17f + b, 6.4f, 8f); MsO(0f, 21f + b, 5.8f, 7f); MsO(0.6f, 29f + b, 6.8f, 9.6f); MsO(0f, 33.5f + b, 4.8f, 7.6f); MsO(0f, 36f + b, 2.6f, 3.4f);
            MsLathe(gown, 16, 0, 0.09f);
            m3Bias = 2f;
            MsBox(7f, 0f, 28f + b, 0.8f, 1.5f, 5f, 0.4f, lit);
            MsBox(7.1f, 0f, 29f + b, 0.8f, 4.6f, 1.5f, 0.4f, lit);
            m3Bias = 1f;
            MsO(0f, 20.4f + b, 6.3f, 7.6f); MsO(0f, 22.4f + b, 6.3f, 7.6f); MsLathe(bag);
            m3Bias = 0f;
            MsLimb(V3(3f, 7f, 34f + b), V3(5.6f, -8f, 19f + b), 0.9f, 0.9f, bag, 6);
            MsBox(1f, -11.4f, 16f + b, 4.6f, 2.6f, 4f, 1f, bag);              // its satchel
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 hand = heal ? V3(13f, s * 12f, 36f + b + pulse) : V3(15f, s * 6f, 25f + b);
                MsDeadArm(V3(0f, s * 9f, 31f + b), hand, V3(-0.3f, s * 1f, -0.6f), 23f, gown, flesh, 0.9f);
                if (heal)
                    MsGlow(hand.x + 3f, hand.y, hand.z + 3.6f, 3.4f + pulse, 3.4f + pulse, 3.4f + pulse, lit);
            }
            MsPart(V3(2f, 0f, 41.5f + b), 0.08f, 0f, 0.12f * Mathf.Sin(t * 1.6f + e.Id));
            MsDeadHead(flesh, dark, MsDeadEye, 0f, new Rgba(0.32f, 0.2f, 0.13f));
            m3Bias = 1f;
            MsBox(-0.6f, 0f, 6.6f, 3.6f, 5f, 2.2f, 0.9f, gown);               // the cap and its cross
            m3Bias = 2f;
            MsBox(3f, 0f, 6.9f, 0.6f, 0.6f, 1.6f, 0.2f, lit); MsBox(3f, 0f, 6.9f, 0.6f, 1.6f, 0.6f, 0.2f, lit);
            m3Bias = 0f;
            MsWhole();
        }

        /// The Grave Caller: a hooded robe, a stone cross chained to its back, a soul lantern; it lifts both hands, soul light in them, to call.
        void MsGraveCaller(Enemy e, Rgba col, float t)
        {
            if (BmZombie(e, t))
                return;
            bool call = (e.Phase & Zombies.PhAct) != 0;
            Rgba soul = Game.CallerSoul, robe = col.Mix(MsBoot, 0.5f), deep = col.Mix(MsBoot, 0.75f), stone = new Rgba(0.56f, 0.58f, 0.6f);
            float b = MsRobe(e, robe, deep, soul.Mix(MsBoot, 0.35f), t), beat = Mathf.Sin(t * 14f);
            MsPart(V3(-13.5f, 0f, 36f + b), -0.12f);                          // the cross
            MsBox(0f, 0f, 0f, 2.2f, 3.4f, 19f, 1f, stone);
            MsBox(0f, 0f, 7f, 2.2f, 11f, 3.2f, 1f, stone);
            m3Bias = 1.5f;
            MsO(0f, 5.2f, 4f, 5f); MsO(0f, 8.8f, 4f, 5f); MsLathe(MsSteel.Mix(MsBoot, 0.3f), 10);
            m3Bias = 0f;
            MsWhole();
            for (int k = -2; k <= 2; k++)                                     // a collar of finger bones
                MsSpike(V3(6.6f - Mathf.Abs(k) * 1f, k * 3.4f, 33f + b), V3(9.4f - Mathf.Abs(k) * 1.4f, k * 4.4f, 27f + b), 1.1f, GraveBone, 5);
            Vector3 hr = call ? V3(7f, 18f, 45f + b + beat * 0.5f) : V3(15f, 9f, 26f + b), hl = call ? V3(7f, -18f, 45f + b - beat * 0.5f) : V3(11f, -8f, 23f + b);
            MsSleeves(hr, hl, robe, GraveBone, b);
            if (call)
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 h = s > 0 ? hr : hl;
                    MsGlow(h.x + 1f, h.y, h.z + 6f, 5f + beat, 5f + beat, 5.4f + beat, soul.WithAlpha(0.45f));
                    MsGlow(h.x + 1f, h.y, h.z + 6f, 2.8f, 2.8f, 3.2f, soul.Mix(Rgba.White, 0.5f));
                }
            else                                                              // the lantern on its chain
            {
                Vector3 l = hr + V3(1f + Mathf.Sin(t * 3f + e.Id), 0f, -10f);
                MsLimb(hr, l + V3(0f, 0f, 4f), 0.6f, 0.6f, MsSteel, 5);
                MsGlow(l.x, l.y, l.z, 2.6f, 2.6f, 3.6f, soul.Mix(Rgba.White, 0.35f));
                m3Bias = 1f;
                for (int q = -1; q <= 1; q += 2)
                {
                    MsO(l.x, l.z + q * 4f - 0.8f, 3.4f, 3.4f); MsO(l.x, l.z + q * 4f + 0.8f, 3f, 3f);
                    MsPart(V3(0f, l.y, 0f), 0f); MsLathe(MsGun, 8); MsWhole();
                }
                m3Bias = 0f;
            }
            MsHood(robe, soul.Mix(MsBoot, 0.35f), SoulEye, b);
        }
    }
}
