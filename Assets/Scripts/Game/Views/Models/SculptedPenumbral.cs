using UnityEngine;

namespace Arena
{
    /// The Eclipse's faction, the Penumbral Court, as sculpted figures in the 3D view (Docs/Models3D.md; the kit: Sculpt.cs): sun cultists in
    /// gold-trimmed robes, a moon knight, a walking sundial, stars. Lines and shadows on the floor stay PenumbralLook.cs's.
    ///   Ember  a living flame          Corona Priest  a sun crown behind its head   Heliograph  a sun mirror held out
    ///   Moonward  a pale knight and its moon   Gnomon  a stone dial and its lantern  Dusk Lobber  a ball of night
    ///   Sickle  a crescent blade       Nova  a spiked star that swells and reddens
    /// Drawn when F1, World: Blender Penumbral Court is off; the ones made in Blender (PenumbralBlender.cs) stand in for them otherwise.
    public partial class ArenaApp
    {
        void MsEmber(Enemy e, Rgba col, float t)
        {
            if (BmEmber(e, t))  // (made in Blender: PenumbralBlender.cs)
                return;
            float z = 24f + Mathf.Sin(t * 5f + e.Id) * 1.6f;
            MsFlame(V3(0f, 0f, z), 16f, 42f, PenOrange, PenSun, t, e.Id);
        }

        /// A Penumbral robe: dark cloth trimmed in gold, a sun on its breast; how far it bobs.
        float MsSunRobe(Enemy e, Rgba robe, Rgba trim, float t)
        {
            float b = MsRobe(e, robe, robe.Mix(MsBoot, 0.45f), trim, t, false);
            msGloss = 0.9f;
            m3Bias = 2f;
            MsBlob(8.6f, 0f, 26f + b, 1.6f, 3.4f, 3.4f, trim.Mix(Rgba.White, 0.2f));
            for (int k = 0; k < 8; k++)
            {
                float a = k * MathX.Tau / 8f;
                Vector3 d = V3(0f, Mathf.Cos(a), Mathf.Sin(a));
                MsSpike(V3(9f, 0f, 26f + b) + d * 3f, V3(9f, 0f, 26f + b) + d * 6.4f, 0.9f, trim, 5);
            }
            m3Bias = 0f;
            return b;
        }

        static readonly Rgba MsSunCloth = new Rgba(0.33f, 0.22f, 0.13f), MsPale = new Rgba(0.8f, 0.68f, 0.55f);

        /// The Corona Priest: a crown of rays standing behind its head that lengthens and blazes as it winds up.
        void MsCoronaPriest(Enemy e, Rgba col, float t)
        {
            if (BmCoronaPriest(e, t))  // (made in Blender: PenumbralBlender.cs)
                return;
            float wind = e.Winding ? 0.5f + 0.5f * Mathf.Sin(t * 16f) : 0f, spin = t * 0.8f + e.Id;
            Rgba gold = PenGold.Mix(Rgba.White, 0.5f * wind);
            float b = MsSunRobe(e, MsSunCloth, PenGold, t);
            Vector3 c = V3(-6f, 0f, 43f + b);
            msGloss = 1f;
            for (int k = 0; k < 12; k++)
            {
                float a = spin + k * MathX.Tau / 12f, len = 6f + (k % 2) * 4f + 9f * wind;
                Vector3 d = V3(0f, Mathf.Cos(a), Mathf.Sin(a));
                MsSpike(c + d * 11.4f, c + d * (13f + len), 1.9f, gold, 5);
            }
            MsBand(c, V3(0f, 1f, 0f), V3(0f, 0f, 1f), 10.4f, 13f, gold, 0f, MathX.Tau, true);
            Vector3 r = e.Winding ? V3(12f, 15f, 38f + b) : V3(13f, 5f, 25f + b);
            MsSleeves(r, V3(r.x, -r.y, r.z), MsSunCloth, MsPale, b);
            MsGlow(r.x + 2f, r.y, r.z + 4f, 2f + 2.4f * wind, 2f + 2.4f * wind, 2f + 2.4f * wind, PenSun);
            MsGlow(r.x + 2f, -r.y, r.z + 4f, 2f + 2.4f * wind, 2f + 2.4f * wind, 2f + 2.4f * wind, PenSun);
            MsHood(MsSunCloth, PenGold, PenSun, b);
        }

        /// The Heliograph: a great gold mirror held out in both hands; it whitens as it aims.
        void MsHeliograph(Enemy e, Rgba col, float t)
        {
            if (BmHeliograph(e, t))  // (made in Blender: PenumbralBlender.cs)
                return;
            bool aiming = e.Phase == 1, burn = e.Phase == 2;
            float heat = aiming ? Mathf.Clamp01(e.SeenT / Game.HelioWarn) : burn ? 1f : 0f;
            float b = MsSunRobe(e, MsSunCloth, PenGold.Mix(col, 0.3f), t);
            Vector3 c = V3(25f, 0f, 27f + b), y = V3(0f, 1f, 0f), z = V3(0f, 0f, 1f);
            MsSleeves(c + V3(-4f, 11f, -5f), c + V3(-4f, -11f, -5f), MsSunCloth, MsPale, b);
            MsHood(MsSunCloth, PenGold, PenSun, b);
            msGloss = 1f;
            MsBlob(c, Vector3.right, y, z, 2.4f, 15.5f, 15.5f, PenGold);
            for (int k = 0; k < 12; k++)
            {
                float a = k * MathX.Tau / 12f;
                Vector3 d = y * Mathf.Cos(a) + z * Mathf.Sin(a);
                MsSpike(c + d * 14.6f, c + d * 19.6f, 1.8f, PenGold, 5);
            }
            m3Bias = 2.4f;
            MsBlob(c + V3(1.6f, 0f, 0f), Vector3.right, y, z, 1.8f, 12f, 12f, PenSun.Mix(Rgba.White, heat).Mix(PenOrange, 0.25f * (1f - heat)), heat < 0.3f);
            m3Bias = 4f;
            if (heat > 0f)
                MsGlow(c.x + 4f, 0f, c.z, 6f + 8f * heat, 14f + 6f * heat, 14f + 6f * heat, PenSun.WithAlpha(0.15f + 0.3f * heat));
            else
                MsVein(c + V3(3.4f, -5f, 7f), c + V3(3.4f, -8f, 0f), 1f, Rgba.White);
            m3Bias = 0f;
        }

        /// The Moonward: a knight in pale plate turned to the nearest player, its cratered moon going round it where it hits.
        void MsMoonward(Enemy e, Rgba col, float t)
        {
            if (BmMoonward(e, t))  // (made in Blender: PenumbralBlender.cs)
                return;
            V2 keepDir = mDir, keepSide = mSide, f = FacingNearest(e.Disp);
            mDir = f; mSide = f.Orthogonal();
            Rgba steel = PenMoon.Mix(new Rgba(0.45f, 0.48f, 0.6f), 0.45f), dark = new Rgba(0.2f, 0.21f, 0.3f), trim = PenDusk.Mix(Rgba.White, 0.25f);
            float b = MsLegs(e, 18f, 6f, 3.8f, dark, steel, steel.Mix(MsBoot, 0.4f));
            MsTorso(dark, steel, trim, b, 1.08f);
            msGloss = 1f;
            m3Bias = 2f;                                                          // a crescent on its breast
            for (int k = 0; k <= 8; k++)
            {
                float a = 0.9f + k * 4.5f / 8f, w = 1.5f * Mathf.Sin(Mathf.PI * k / 8f) + 0.05f;
                Vector3 d = V3(0f, Mathf.Cos(a), Mathf.Sin(a)), c = V3(10f, 0f, 27f + b);
                MsE(c + d * (3.6f + w * 0.3f), c + d * (3.6f - w));
            }
            MsSheet(Rgba.White, 0f, false);
            m3Bias = 0f;
            for (int s = -1; s <= 1; s += 2)                                      // the pauldrons, two plates each
            {
                MsBlob(-0.5f, s * 14f, 33f + b, 6.4f, 5.6f, 4.8f, steel);
                MsBlob(-0.5f, s * 16f, 29f + b, 5.2f, 4.2f, 3.6f, steel.Mix(MsBoot, 0.2f));
                MsE(V3(-6f, s * 2f, 34f + b), V3(-6f, s * 11f, 33f + b));         // the cape
                MsE(V3(-10f, s * 2f, 20f + b), V3(-9f, s * 13f, 19f + b));
                MsE(V3(-14f, s * 2f, 5f + b), V3(-12f, s * 14f, 5f + b));
                MsSheet(PenDusk.Mix(MsBoot, 0.45f));
            }
            MsHands(V3(11f, 13f, 20f + b), V3(11f, -13f, 20f + b), steel, steel, b, 1.08f);
            MsHelm(steel, Rgba.White, trim, b);
            for (int s = -1; s <= 1; s += 2)                                      // horns like a moon's
                MsArm(V3(0f, s * 5f, 45f + b), V3(0f, s * 6f, 59f + b), V3(0f, s, 0f), 18f, 1.8f, 1.5f, 0.3f, PenMoon, PenMoon);
            mDir = keepDir; mSide = keepSide;
            float R = Game.MoonwardMoonR / mU, at = Game.MoonwardOrbit / mU;
            msGloss = 0.15f;
            MsGlow(at, 0f, 24f, R * 1.7f, R * 1.7f, R * 1.7f, PenMoon.WithAlpha(0.16f));
            MsBlob(at, 0f, 24f, R, R, R, new Rgba(0.88f, 0.9f, 0.96f));
            m3Bias = 2f;
            for (int k = 0; k < 6; k++)                                           // its craters
            {
                float a = k * 2.4f, v = -0.6f + 1.4f * k / 6f, h = Mathf.Sqrt(1f - v * v), s = R * (0.24f - 0.02f * k);
                MsBlob(at + Mathf.Cos(a) * h * R * 0.88f, Mathf.Sin(a) * h * R * 0.88f, 24f + v * R * 0.88f, s, s, s, new Rgba(0.6f, 0.64f, 0.74f));
            }
            m3Bias = 0f;
        }

        /// The Gnomon: a slab of a sundial walking on stone feet, its hours lit, a sun lantern on a pole behind it that swells as it plants.
        void MsGnomon(Enemy e, Rgba col, float t)
        {
            if (BmGnomon(e, t))  // (made in Blender: PenumbralBlender.cs)
                return;
            bool planted = e.Phase == 1 || e.Phase == 2;
            float swell = e.Phase == 1 ? Mathf.Clamp01(e.SeenT / Game.GnomonSwell) : e.Phase == 2 ? 1f - Mathf.Clamp01(e.SeenT / Game.GnomonRecover) : 0f;
            MsWalk(e, out float swing, out float amt, out V2 mv);
            Rgba stone = new Rgba(0.44f, 0.38f, 0.34f), pale = new Rgba(0.56f, 0.5f, 0.43f), gold = PenGold.Mix(Rgba.White, 0.4f * swell);
            float b = Mathf.Abs(swing) * amt * 1.4f + (planted ? -2f : 0f);
            msGloss = 0.05f;
            msFlat = true;
            for (int s = -1; s <= 1; s += 2)
            {
                float k = swing * s * 6f * amt;
                MsRock(V3(3f + mv.X * k, s * 12f + mv.Y * k, 5f + Mathf.Max(0f, k) * 0.5f), 7.6f, 6.6f, 5.6f, s + 5, stone.Mix(MsBoot, 0.25f), 7);
            }
            msFlat = false;
            MsPart(V3(4f, 0f, 27f + b), -0.08f);                                  // the slab
            MsBox(0f, 0f, 0f, 6.4f, 21f, 18f, 3f, stone);
            MsBox(-1f, 0f, -16f, 8f, 22f, 3.6f, 1.6f, pale);
            bool front = MsFront();             // (from behind, the slab hides its dial)
            m3Bias = front ? 1.4f : 0f;
            MsBlob(V3(6f, 0f, 1f), Vector3.right, Vector3.up, Vector3.forward, 1.6f, 14f, 14f, pale);  // the dial
            m3Bias = 3f;
            for (int k = 0; k < 12 && front; k++)                                 // its hours
            {
                float a = k * MathX.Tau / 12f;
                Vector3 d = V3(0f, Mathf.Cos(a), Mathf.Sin(a));
                MsVein(V3(7.2f, 0f, 1f) + d * 9.6f, V3(7f, 0f, 1f) + d * 12.4f, 0.7f, gold);
            }
            msGloss = 0.9f;
            float hand = -t * 0.4f + e.Id;
            if (front)
            {
                MsSpike(V3(8f, 0f, 1f), V3(8f, Mathf.Cos(hand) * 9f, 1f + Mathf.Sin(hand) * 9f), 1.2f, PenGold, 5);
                MsSpike(V3(6f, 0f, 1f), V3(15f, 0f, 1f), 2.4f, PenGold, 6);         // the pin that casts the shadow
            }
            m3Bias = 0f;
            MsWhole();
            Vector3 lamp = V3(-23f, 0f, 48f + b);
            MsLimb(V3(-4f, 0f, 24f + b), V3(-20f, 0f, 30f + b), 2.2f, 1.9f, MsLeather, 7);
            MsLimb(V3(-20f, 0f, 30f + b), lamp - V3(0f, 0f, 7f), 1.9f, 1.6f, MsLeather, 7);
            float R = 7f + 4.4f * swell;
            MsGlow(lamp.x, lamp.y, lamp.z, R * (1.7f + swell), R * (1.7f + swell), R * (1.7f + swell), PenSun.WithAlpha(0.14f + 0.22f * swell));
            MsGlow(lamp.x, lamp.y, lamp.z, R, R, R, PenSun.Mix(Rgba.White, swell));
            for (int k = 0; k < 4; k++)
            {
                float a = 0.785f + k * 1.571f;
                Vector3 o = MsRound(a, 1f, 0f);
                MsArm(lamp + o * 3f - V3(0f, 0f, R + 1f), lamp + o * 3f + V3(0f, 0f, R + 1f), o, R * 3.1f, 1.1f, 1.1f, 1.1f, PenGold, PenGold);
            }
            MsSpike(lamp + V3(0f, 0f, R), lamp + V3(0f, 0f, R + 7f), 4f, PenGold, 6);
        }

        /// The Dusk Lobber: a violet robe, a ball of night in its right hand, lifted overhead as it throws.
        void MsDuskLobber(Enemy e, Rgba col, float t)
        {
            if (BmDuskLobber(e, t))  // (made in Blender: PenumbralBlender.cs)
                return;
            float back = 0f;
            bool hold = true;
            if (GasLobOf(e, out float age, out float throwAt, out float flight))
            {
                back = age < throwAt ? Mathf.Clamp01(age / Mathf.Max(0.01f, throwAt)) : 0f;
                hold = age < throwAt || (age - throwAt) / Mathf.Max(0.01f, flight) > 0.55f;
            }
            else if (e.Winding)
                back = 0.6f;
            Rgba robe = new Rgba(0.24f, 0.18f, 0.42f), trim = col.Mix(Rgba.White, 0.1f);
            float b = MsRobe(e, robe, robe.Mix(MsBoot, 0.5f), trim, t);
            Vector3 hand = hold ? Vector3.Lerp(V3(15f, 11f, 26f + b), V3(-2f, 14f, 45f + b), back) : V3(21f, 6f, 26f + b);
            MsSleeves(hand, V3(13f, -9f, 23f + b), robe, new Rgba(0.66f, 0.6f, 0.82f), b);
            if (hold)
            {
                Vector3 o = hand + V3(0f, 0f, 10f);
                MsGlow(o.x, o.y, o.z, 12f, 12f, 12f, PenDusk.WithAlpha(0.22f));
                MsBlob(o.x, o.y, o.z, 7f, 7f, 7f, new Rgba(0.06f, 0.04f, 0.13f));
                MsBand(o, V3(Mathf.Cos(t * 3f), Mathf.Sin(t * 3f), 0.3f), V3(-Mathf.Sin(t * 3f), Mathf.Cos(t * 3f), 0f), 8.4f, 10f, PenMoon, 0f, 4f);
            }
            MsHood(robe, trim, PenMoon.Mix(Rgba.White, 0.4f), b);
        }

        /// The Sickle: a grey robe, a great pale crescent in its right hand, drawn up and shining as it winds up.
        void MsSickle(Enemy e, Rgba col, float t)
        {
            if (BmSickle(e, t))  // (made in Blender: PenumbralBlender.cs)
                return;
            float wind = e.Winding ? 0.5f + 0.5f * Mathf.Sin(t * 18f) : 0f;
            Rgba robe = new Rgba(0.33f, 0.34f, 0.45f), trim = col;
            float b = MsRobe(e, robe, robe.Mix(MsBoot, 0.5f), trim, t);
            Vector3 hand = V3(14f + 4f * wind, 14f, 26f + b + (e.Winding ? 9f : 0f));
            MsSleeves(hand, V3(12f, -8f, 23f + b), robe, MsPale, b);
            MsLimb(hand - V3(0f, 0f, 6f), hand + V3(0f, 0f, 6f), 1.5f, 1.5f, MsLeather, 7);
            msGloss = 1f;
            const int n = 10;
            Vector3 c = hand + V3(-6.6f, -4.6f, 0f);
            for (int k = 0; k <= n; k++)                                          // the crescent, its horns above and below the grip
            {
                float a = Mathf.Lerp(-2.1f, 2.1f, k / (float)n), w = 6.4f * Mathf.Sin(Mathf.PI * k / n) + 0.1f;
                Vector3 d = V3(Mathf.Cos(a) * 0.82f, Mathf.Cos(a) * 0.57f, Mathf.Sin(a));  // (turned out, so it shows from the front)
                MsE(c + d * 17f, c + d * (17f - w));
            }
            MsSheet(PenMoon.Mix(Rgba.White, 0.35f + 0.65f * wind));
            if (wind > 0f)
                MsGlow(c.x + 14f, c.y, c.z, 8f, 4f, 15f, PenMoon.WithAlpha(0.2f * wind));
            MsHood(robe, trim, Rgba.White, b);
        }

        /// The Nova: a white-hot star with an angry face; lit, it swells and reddens, shaking.
        void MsNova(Enemy e, Rgba col, float t)
        {
            if (BmNova(e, t))  // (made in Blender: PenumbralBlender.cs)
                return;
            bool lit = e.Phase == 1;
            float hot = lit ? Mathf.Clamp01(e.SeenT / Game.NovaFuse) : 0f, R = 14.5f * (1f + 0.5f * hot) + (lit ? Mathf.Sin(t * 30f) * hot * 1.6f : 0f);
            float z = 25f + Mathf.Sin(t * 3f + e.Id) * 1.4f + 5f * hot;
            Rgba body = PenGold.Mix(PenRed, lit ? 0.25f + 0.75f * hot : 0f), ray = PenOrange.Mix(PenRed, hot);
            Vector3 c = V3(0f, 0f, z);
            MsGlow(0f, 0f, z, R * 1.5f, R * 1.5f, R * 1.5f, ray.WithAlpha(0.14f + 0.14f * hot));
            float spin = t * (lit ? 5f : 2f);
            for (int k = 0; k < 8; k++)
            {
                float a = spin + k * 0.785f, v = (k % 2 == 0 ? 0.35f : -0.35f);
                Vector3 d = V3(Mathf.Cos(a) * 0.94f, Mathf.Sin(a) * 0.94f, v);
                MsSpike(c + d * R * 0.8f, c + d * (R + 8f + 5f * hot), 3.6f, ray, 5);
            }
            MsSpike(c + V3(0f, 0f, R * 0.8f), c + V3(0f, 0f, R + 8f + 5f * hot), 3.6f, ray, 5);
            msGloss = 0.2f;
            MsBlob(0f, 0f, z, R, R, R, body.Mix(Rgba.White, 0.25f * (1f - hot)));
            m3Bias = 4f;
            for (int s = -1; s <= 1; s += 2)
            {
                MsPart(V3(R * 0.88f, s * R * 0.34f, z + R * 0.2f), 0f, 0f, s * 0.4f);
                MsGlow(0f, 0f, 0f, R * 0.12f, R * 0.24f, R * 0.13f, new Rgba(0.2f, 0.05f, 0.03f));
                MsWhole();
            }
            MsGlow(R * 0.92f, 0f, z - R * 0.25f, R * 0.1f, R * 0.2f, R * (0.08f + 0.12f * hot), new Rgba(0.2f, 0.05f, 0.03f));
            m3Bias = 0f;
        }

        /// On the floor: a Moonward's moon's circle; how far a lit Nova will reach, its fuse running down.
        void MsPenumbralTells(Enemy e, V2 pos, float r, float t)
        {
            if (e.Type == EnemyType.Moonward)
            {
                Circle(pos, Game.MoonwardOrbit, PenMoon.WithAlpha(0.05f), 24);
                Arc(pos, Game.MoonwardOrbit, 1f, PenMoon.WithAlpha(0.25f), 32);
                return;
            }
            if (e.Phase != 1)
                return;
            float hot = Mathf.Clamp01(e.SeenT / Game.NovaFuse);
            Arc(pos, Game.NovaBlastR, 1.5f, PenRed.WithAlpha(0.15f + 0.35f * hot), 48);
            Arc(pos, r * (1f + 0.5f * hot) + 7f, 2.5f, (hot > 0.7f ? PenRed : PenGold).WithAlpha(0.95f), 24, -MathX.Pi / 2f, MathX.Tau * (1f - hot));
        }
    }
}
