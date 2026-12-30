using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Elementalist's Meteor, drawn (Core/Meteor.cs; Docs/MeteorRework.md, "Big One"; its mockup: Tools/Preview/ShotMeteorMock.cs).
    ///   Held     (DrawMeteor, from DrawZone) the rock hangs over the cursor and grows; its shadow, its reach and the floor cracking under it;
    ///            loose stones and embers go up to it, and it flares when it's full.
    ///   Let go   it drops: the same rock, faster and faster.
    ///   Lands    (FxKind.Meteor, DrawMeteorFx) flash, shock, the floor flung up in pieces, fire rolling off it, a column of smoke, and a crater
    ///            whose cracks cool from white to black. The bigger it had grown (Pos2.X, 0 to 1), the more of all of it.
    /// What a screen has of it comes in steps (the snapshot), so where it hangs and how big it is are smoothed here (MtVis).
    /// The body: SpellClips.cs (the raise, CmMove.MeteorDrop) and CmWatch. Top-down keeps a plain ring and rock (DrawMeteorFlat).
    public partial class ArenaApp
    {
        static readonly Rgba MtWhite = new Rgba(1f, 0.96f, 0.8f), MtGold = new Rgba(1f, 0.74f, 0.28f), MtFire = new Rgba(1f, 0.45f, 0.1f), MtEmber = new Rgba(0.85f, 0.2f, 0.04f);
        static readonly Rgba MtSoot = new Rgba(0.07f, 0.045f, 0.04f), MtDark = new Rgba(0.12f, 0.07f, 0.055f), MtCrust = new Rgba(0.33f, 0.2f, 0.15f), MtLite = new Rgba(0.6f, 0.4f, 0.28f);
        const float MtHang = 128f, MtIn = 0.32f, MtFlare = 0.12f;  // px over the floor; s it takes to come in; s of the flare when it's full

        sealed class MtVis { public V2 At; public float G, Age, Fall, Full = -1f, Clock; }
        readonly Dictionary<int, MtVis> mtVis = new Dictionary<int, MtVis>();

        static float MtRise(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static float MtOut(float t, float a, float b) { float u = 1f - MtRise(t, a, b); return 1f - u * u * u; }
        static float MtRnd(int i) => Hash01(i * 7 + 3);

        /// The Meteor as this screen shows it now (a second call at the same time changes nothing).
        MtVis MtOf(Zone z, float t)
        {
            if (!mtVis.TryGetValue(z.Id, out var v) || t < v.Clock || t - v.Clock > 0.5f)
            {
                if (mtVis.Count > 24)
                    mtVis.Clear();  // (long gone ones)
                mtVis[z.Id] = v = new MtVis { At = z.Pos, G = z.Marched, Clock = t };
            }
            float dt = Mathf.Min(t - v.Clock, 0.05f), ease = 1f - Mathf.Exp(-dt * 20f);
            v.Clock = t;
            v.Age += dt;
            v.At += (z.Pos - v.At) * ease;
            v.G += (z.Marched - v.G) * ease;
            if (z.Marched >= 1f)
                v.Full = v.Full < 0f ? 0f : v.Full + dt;
            if (!z.Held)
                v.Fall += dt;
            return v;
        }

        /// ZoneKind.Meteor: held, or on its way down.
        void DrawMeteor(Zone z, float t)
        {
            var v = MtOf(z, t);
            float wide = z.Radius / Game.MeteorReach(z.Marched), g = v.G, R = Game.MeteorReach(g) * wide;  // (wide: Cataclysm)
            float fall = Mathf.Clamp01(v.Fall / Mathf.Max(0.01f, z.Duration));
            if (!(Ef3D && AbMade("Meteor")))
            {
                DrawMeteorFlat(v.At, R, g, fall, t);
                return;
            }
            float r = Mathf.Lerp(12f, 47f, g * g * (3f - 2f * g)) * Mathf.Sqrt(wide), live = 1f - fall;
            V2 c = v.At;
            MtMark(c, R, g, t);
            if (!FxCalm)
            {
                EfBegin(c);
                EfDown();
                for (int i = 0; i < 4 && g > 0.05f; i++)  // rings closing in: the drag of it
                {
                    float u = MathX.Fmod(t * 1.3f + i * 0.25f, 1f);
                    Arc(c, R * (1f - u), 1.8f, MtGold.WithAlpha(2f * u * (1f - u) * live), 56);
                }
                EfUp();
                EfEnd();
            }
            float hang = MtHang + r * 0.35f + 90f * (1f - MtOut(v.Age, 0f, MtIn)), high = Mathf.Lerp(hang, r * 0.7f, fall * fall);
            int stones = FxCalm ? 8 : 26, embers = FxCalm ? 0 : 18;
            for (int i = 0; i < stones; i++)  // the floor's loose stones go up to it
            {
                float u = MathX.Fmod(MtRnd(i) + t * (0.75f + 0.4f * MtRnd(i + 9)), 1f), a = Mathf.Min(1f, g * 6f) * Mathf.Min(1f, 5f * (1f - u)) * live;
                if (a < 0.05f)
                    continue;
                float turn = MtRnd(i + 40) * MathX.Tau + 1.1f * u, d = R * (0.35f + 0.6f * MtRnd(i + 70)) * (1f - 0.75f * u * u), s = 1.8f + 3.2f * MtRnd(i + 25);
                V2 p = c + V2.FromAngle(turn) * d;
                EfBegin(p, high * u * u + s);
                EfRock(p, s, i + 3f, MtDark, MtCrust, MtLite, MtGold.WithAlpha(0.8f * u), a);
                EfEnd();
            }
            for (int i = 0; i < embers; i++)  // and embers are dragged in along it
            {
                float u = MathX.Fmod(MtRnd(i + 5) + t * 1.7f, 1f), d = R * (1f - u);
                V2 dir = V2.FromAngle(MtRnd(i + 15) * MathX.Tau);
                EfStick(EfV(c + dir * (d + 16f), 3f), EfV(c + dir * d, 3f + 10f * u), 0.4f, 2.8f * g, MtFire.WithAlpha(0f), MtGold.WithAlpha(3.2f * u * (1f - u) * Mathf.Min(1f, g * 4f) * live));
            }
            float shake = fall > 0f || FxCalm ? 0f : 1.4f * g;
            V2 at = c + new V2(Mathf.Sin(t * 57f), Mathf.Cos(t * 49f)) * shake;
            MtRock(z.Id, at, high, r, new Vector3(0.12f * live, -0.05f, 1f), t * (0.45f + 0.55f * fall));
            if (v.Full >= 0f && v.Full < MtFlare)  // full: a flare
                EfPuff(at, high, r * (1.4f + v.Full / MtFlare), MtWhite.WithAlpha(0.7f * (1f - v.Full / MtFlare)));
        }

        /// FxKind.Meteor: it lands (Radius: its blast; Pos2: how far it had grown, whose it was).
        void DrawMeteorFx(Effect fx)
        {
            float age = fx.T, R = fx.Radius, g = Mathf.Clamp01(fx.Pos2.X);
            if (!Ef3D)
            {
                DrawMeteorFxFlat(fx.Pos, R, age);
                return;
            }
            int seed = 21 + (int)(Mathf.Abs(fx.Pos.X) % 7f);
            MtCrater(fx.Pos, R * 0.92f, age, MtRise(age, Game.MeteorFxDur - 0.6f, Game.MeteorFxDur), seed);
            MtHit(fx.Pos, R, age, seed, 0.8f + 0.8f * g);
            if (age <= 0.25f || age >= 1.3f)
                return;
            float a = MtRise(age, 0.25f, 0.5f) * (1f - MtRise(age, 0.95f, 1.3f));
            for (int i = 0; i < 3 + (int)(4f * g); i++)  // little fires left in the bowl
            {
                V2 at = fx.Pos + V2.FromAngle(i * 2.4f) * (R * (0.1f + 0.055f * i));
                EfBegin(at);
                EfDown();
                FanGradient(at, 22f, MtFire.WithAlpha(0.4f * a), MtEmber.WithAlpha(0f), 22);
                EfUp();
                EfEnd();
                EfFire(at, 0f, 15f, 30f * (0.6f + 0.4f * a), a, age, i);
            }
        }

        /// It lands near you: the floor shakes, and a big one of your own holds the picture a moment (JuiceNewEffects).
        void MeteorFeel(Effect fx, Player me)
        {
            if (me == null)
                return;
            float g = Mathf.Clamp01(fx.Pos2.X);
            Shake((0.14f + 0.4f * g) * Mathf.Clamp01(1.4f - me.Pos.DistanceTo(fx.Pos) / 600f));
            if (Mathf.RoundToInt(fx.Pos2.Y) == me.Id)
                Hold(0.03f + 0.05f * g, 0.2f);
        }

        // --- Pieces -----------------------------------------------------------------------------------------------------------

        /// The rock in the air, its fire streaming off it along `wake`.
        void MtRock(int id, V2 at, float z, float r, Vector3 wake, float t)
        {
            Vector3 w = wake.normalized, p = EfV(at, z);
            for (int q = 7; q >= 1; q--)
            {
                Vector3 o = p + w * (r * (0.8f + q * 0.62f)) + new Vector3(MtRnd(q + id) - 0.5f, MtRnd(q + id + 9) - 0.5f, 0f) * (r * 0.5f);
                EfBillow(o, r * (1f - 0.07f * q), Mathf.Clamp01(0.95f - q * 0.15f), 0.9f - q * 0.1f, t * 2f + q, q * 1.7f + id);
            }
            EfPuff(at, z, r * 2.2f, MtFire.WithAlpha(0.35f));
            AbMeteor(id, at, z, new V2(w.x, w.y) / Mathf.Max(0.12f, w.z), r, t);
        }

        /// What's under it on the floor: its shadow, how far it reaches, the cracks that start to glow (`g`: how far it has grown).
        void MtMark(V2 c, float R, float g, float t)
        {
            EfBegin(c);
            EfDown();
            FanGradient(c, R * (0.45f + 0.5f * g), new Rgba(0f, 0f, 0f, 0.2f + 0.45f * g), new Rgba(0f, 0f, 0f, 0f), 40);
            FanGradient(c, R, MtFire.WithAlpha(0.1f), MtFire.WithAlpha(0.16f + 0.16f * g), 48);
            MtCracks(c, 4f, R * 0.7f, 0.35f + 0.5f * g, g * g, 0.8f, 5, 9);
            Arc(c, R, 6f, MtEmber.WithAlpha(0.35f), 64);
            Arc(c, R, 2.6f, MtGold.WithAlpha(0.95f), 64);
            for (int k = 0; k < 4; k++)
            {
                V2 d = V2.FromAngle(k * MathX.Tau / 4f + MathX.Pi / 4f);
                Line(c + d * (R - 9f), c + d * (R + 7f), 3.4f, MtGold);
            }
            EfUp();
            EfEnd();
        }

        /// Jagged cracks out from `c`: `heat` 1 white hot to 0 cold, `open` how far they have run.
        void MtCracks(V2 c, float r0, float R, float heat, float open, float a, int seed, int n = 11)
        {
            if (a <= 0.01f || open <= 0.01f)
                return;
            Rgba glow = MtEmber.Mix(MtFire, MtRise(heat, 0f, 0.4f)).Mix(MtGold, MtRise(heat, 0.35f, 0.75f)).Mix(MtWhite, MtRise(heat, 0.75f, 1f));
            float lit = a * Mathf.Min(1f, heat * 2f);
            const int Joints = 6;
            for (int i = 0; i < n; i++)
            {
                float way = (i + 0.7f * MtRnd(i + seed)) * MathX.Tau / n, len = R * (0.72f + 0.4f * MtRnd(i + seed + 20)) * open;
                V2 from = c + V2.FromAngle(way) * r0;
                for (int j = 1; j <= Joints; j++)
                {
                    float u = j / (float)Joints, d = r0 + (len - r0) * u;
                    if (d < r0)
                        break;
                    V2 to = c + V2.FromAngle(way + 0.26f * (MtRnd(i * 9 + j + seed) - 0.5f)) * d;
                    float w = (R * 0.055f + 1.5f) * (1.08f - u);
                    Line(from, to, w + 2.4f, MtSoot.WithAlpha(0.85f * a));
                    if (heat > 0.03f)
                    {
                        Line(from, to, w, glow.WithAlpha(lit * (1f - 0.35f * u)));
                        Line(from, to, w * 0.4f, glow.Mix(MtWhite, 0.5f).WithAlpha(a * Mathf.Min(1f, heat * 1.6f) * (1f - 0.5f * u)));
                    }
                    if (j == 3 && i % 2 == 0)  // a side crack
                    {
                        V2 end = to + V2.FromAngle(way + (MtRnd(i + seed + 3) > 0.5f ? 0.8f : -0.8f)) * (len * 0.24f);
                        Line(to, end, w * 0.7f + 1.6f, MtSoot.WithAlpha(0.8f * a));
                        if (heat > 0.03f)
                            Line(to, end, w * 0.6f, glow.WithAlpha(0.85f * lit));
                    }
                    from = to;
                }
            }
        }

        /// What's left: a burnt bowl, cracks cooling from white to black, broken floor pushed up round its lip (`gone`: 1 faded out).
        void MtCrater(V2 c, float R, float age, float gone, int seed)
        {
            float a = 1f - gone, heat = Mathf.Exp(-age * 1.15f);
            if (a <= 0.01f)
                return;
            EfBegin(c);
            EfDown();
            FanGradient(c, R * 0.95f, MtSoot.WithAlpha(0.88f * a), MtSoot.WithAlpha(0f), 44);
            FanGradient(c, R * 0.42f, MtFire.Mix(MtGold, heat).WithAlpha(0.9f * heat * a), MtEmber.WithAlpha(0f), 32);
            MtCracks(c, R * 0.12f, R * 0.98f, heat, MtOut(age, 0f, 0.12f), a, seed);
            EfUp();
            EfEnd();
            const int Lip = 19;
            float up = MtOut(age, 0f, 0.1f);
            for (int i = 0; i < Lip; i++)
            {
                float s = R * (0.028f + 0.055f * MtRnd(i + seed + 8) * MtRnd(i + seed + 15)) * up;
                V2 d = V2.FromAngle((i + 0.9f * MtRnd(i + seed + 4)) * MathX.Tau / Lip), at = c + d * (R * (0.4f + 0.14f * MtRnd(i + seed + 2)));
                EfCrystal(EfV(at - d * (s * 0.6f), 0f), EfV(at + d * (s * 1.5f), s * (1.1f + 1.2f * MtRnd(i + seed + 17))), s * 1.25f,
                    MtDark.Mix(MtFire, 0.7f * heat).WithAlpha(a), MtCrust.Mix(MtLite, MtRnd(i + seed) * 0.7f).WithAlpha(a), 0.45f, 0.9f, 0.1f, 5);
            }
        }

        /// The landing itself, over in 1.7 s: `power` how much of the floor comes up with it.
        void MtHit(V2 c, float R, float age, int seed, float power)
        {
            if (age > 1.7f)
                return;
            float shock = MtOut(age, 0f, 0.3f), k = MtRise(age, 0f, 0.4f);
            int part = FxCalm ? 2 : 1;  // (Reduced effects: half of the pieces)
            if (k < 1f)
            {
                EfBegin(c);
                EfDown();
                FanGradient(c, R * 1.25f, MtGold.WithAlpha(0.8f * (1f - k)), MtFire.WithAlpha(0f), 44);
                Arc(c, R * shock, 7f * (1f - k) + 1f, MtWhite.WithAlpha(1f - k), 60);
                EfUp();
                EfWave(c, R * shock, (20f + 0.34f * R) * (1f - k), MtGold.WithAlpha(0.85f * (1f - k)), 52);
                EfWave(c, R * 0.6f * shock, (30f + 0.5f * R) * (1f - k), MtFire.WithAlpha(0.8f * (1f - k)), 44);
                EfEnd();
            }
            for (int i = 0; i < 24; i += part)  // fire and dust rolling out over the floor
            {
                float life = 0.75f + 0.3f * MtRnd(i + seed + 6), u = age / life, go = MtOut(age, 0f, 0.75f);
                if (u > 1f)
                    continue;
                V2 at = c + V2.FromAngle((i + 1.4f * MtRnd(i + seed)) * MathX.Tau / 24f) * (R * (0.2f + (0.45f + 0.4f * MtRnd(i + seed + 3)) * go));
                EfBillow(EfV(at, 6f + 30f * u * (0.4f + 1.2f * MtRnd(i + seed + 1))), R * (0.07f + (0.05f + 0.1f * MtRnd(i + seed + 9)) * go), Mathf.Clamp01(1.05f - u * 2.1f), 0.85f * (1f - u * u), age + i, i + seed);
            }
            for (int i = 0; i < 8; i += part)  // the column of smoke
            {
                float q = age - 0.05f * i, u = q / (0.75f + 0.08f * i);
                if (q < 0f || u > 1f)
                    continue;
                float high = (24f + R * 0.9f * power * (0.35f + 0.09f * i)) * MtOut(u, 0f, 1f);
                V2 at = c + new V2(MtRnd(i + seed + 30) - 0.5f, MtRnd(i + seed + 40) - 0.5f) * (R * 0.2f);
                EfBillow(EfV(at, high), R * (0.17f + 0.12f * u), Mathf.Clamp01(1.1f - u * 1.9f - 0.05f * i), 0.9f * (1f - u * u), age + i, i * 2 + seed);
            }
            if (age < 0.16f && !FxCalm)  // the flash
            {
                float q = age / 0.16f;
                EfPuff(c, 16f, R * (0.55f + 0.4f * q), MtWhite.WithAlpha(1f - q));
                EfDome(c, R * (0.4f + 0.55f * q), R * (0.35f + 0.4f * q), MtGold.WithAlpha(0.7f * (1f - q)));
            }
            int pieces = (int)(15 * power);
            for (int i = 0; i < pieces; i += part)  // the floor, in pieces, left lying
            {
                float way = MtRnd(i + seed + 50) * MathX.Tau, vz = (110f + 210f * MtRnd(i + seed + 60)) * (0.6f + 0.4f * R / 110f), air = 2f * vz / 620f;
                float speed = R * (0.7f + 0.75f * MtRnd(i + seed + 70)) / air, q = Mathf.Min(age, air), s = 2.6f + 4.6f * MtRnd(i + seed + 80) * power;
                float a = 1f - MtRise(age, 1.25f, 1.65f), hot = Mathf.Clamp01(1f - age * 1.4f), z = Mathf.Max(0f, vz * q - 310f * q * q) + s * 0.5f;
                V2 at = c + V2.FromAngle(way) * (R * 0.12f + speed * q);
                EfBegin(at, z);
                EfRock(at, s, i + seed + 0.37f * (age < air ? (int)(age * 24f) : 0), MtDark, MtCrust.Mix(MtFire, 0.55f * hot), MtLite, MtGold.WithAlpha(hot), a);
                EfEnd();
                if (age < air && i % 2 == 0)
                    MtSpark(EfV(at, z), new Vector3(Mathf.Cos(way) * speed, Mathf.Sin(way) * speed, vz - 620f * q) * 0.05f, s * 1.1f, 0.8f * hot);
            }
            for (int i = 0; i < 30; i += part)
            {
                float life = 0.35f + 0.6f * MtRnd(i + seed + 95), vz = 90f + 230f * MtRnd(i + seed + 99), speed = R * (0.9f + 1.5f * MtRnd(i + seed + 12)), z = 8f + vz * age - 210f * age * age;
                if (age > life || z <= 0f)
                    continue;
                V2 d = V2.FromAngle(MtRnd(i + seed + 90) * MathX.Tau);
                MtSpark(EfV(c + d * (speed * age), z), new Vector3(d.X * speed, d.Y * speed, vz - 420f * age) * 0.045f, 2.6f, 1f - age / life);
            }
        }

        void MtSpark(Vector3 p, Vector3 tail, float w, float a)
        {
            if (a > 0.02f)
                EfStick(p - tail, p, 0.3f, w, MtFire.WithAlpha(0f), MtGold.Mix(MtWhite, 0.4f).WithAlpha(a));
        }

        // --- Top-down ---------------------------------------------------------------------------------------------------------

        void DrawMeteorFlat(V2 c, float R, float g, float fall, float t)
        {
            Circle(c, R * g, MtFire.WithAlpha(0.22f), 40);
            Arc(c, R, 3f, MtFire.WithAlpha(MathX.Fmod(t, 0.2f) < 0.1f ? 0.9f : 0.5f), 48);
            for (int k = 0; k < 8; k++)  // ticks turning round the rim
            {
                V2 d = V2.FromAngle(k * MathX.Tau / 8f + t * 1.5f);
                Line(c + d * (R - 8f), c + d * (R + 12f), 2.5f, MtFire.WithAlpha(0.8f));
            }
            float size = 11f + 25f * g;
            V2 head = c - new V2(0f, 110f * (1f - fall * fall));
            GlowDisc(head, size * 3f, MtFire, 0.8f);
            Circle(head, size, MtCrust, 14);
            Circle(head - new V2(size * 0.2f, size * 0.2f), size * 0.6f, MtFire.WithAlpha(0.95f), 12);
            Circle(head - new V2(size * 0.25f, size * 0.25f), size * 0.3f, Rgba.White.WithAlpha(0.95f), 8);
        }

        void DrawMeteorFxFlat(V2 c, float r, float age)
        {
            Circle(c, r * 0.8f, MtSoot.WithAlpha(0.55f * Mathf.Clamp01(1f - age / Game.MeteorFxDur)), 32);
            if (age < 0.35f)
                GlowDisc(c, r * 3f * (1f - age / 0.35f), MtGold, 0.95f);
            if (age < 0.5f)
                Arc(c, r * 1.25f * MtOut(age, 0f, 0.5f), 5f * (1f - age / 0.5f) + 0.5f, MtGold.WithAlpha(1f - age / 0.5f), 40);
            if (age < 0.9f)
                for (int k = 0; k < 20; k++)
                {
                    float a = Hash01(k) * MathX.Tau, v = 200f + Hash01(k + 5f) * 330f;
                    V2 at = c + new V2(Mathf.Cos(a) * v * age, Mathf.Sin(a) * v * age * 0.7f + 250f * age * age);
                    Circle(at, 3.5f * (1f - age / 0.9f), MtGold.WithAlpha(1f - age / 0.9f), 6);
                }
        }
    }
}
