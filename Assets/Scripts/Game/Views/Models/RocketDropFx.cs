using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Rocket Drop's fire, smoke and broken floor in the 3D view (RocketDropLook.cs has the pod, the rings and the flat look):
    ///   RdFallFire   the pod burning as it comes in, its fire lighting the floor under it
    ///   RdLanded     the slam: fire and dust rolling out, the floor thrown up in pieces, a crater round the pod until it folds
    ///   RdLaunch     a shot leaving the tube: flame out of both ends, the back blast rolling away behind you
    ///   RdRocket3D   the rocket (Blender, `RocketPod` "rocket"), spinning on a long flame, its smoke hanging where it went
    ///   RdBlast3D    the blast: a flash, a shock wave out to its reach, rolling fire climbing into a cap of smoke, burning rubble
    ///   RdFire3D     the burning ground: tongues of flame on glowing, scorched floor, low ones along its edge
    /// The fire is EffectFlames.cs's, the landing and the rubble the Meteor's (MeteorLook.cs).
    public partial class ArenaApp
    {
        const int RdShellThings = EngineThings + 300000;  // (the rockets' kept models: + the bullet's id)
        const float RdPuffGap = 13f, RdPuffLife = 0.75f;   // px between a rocket's puffs of smoke; how long each hangs
        const float RdLaunchTime = 0.6f;
        static readonly Rgba RdDust = new Rgba(0.42f, 0.38f, 0.33f), RdFloorGlow = new Rgba(1f, 0.36f, 0.06f);

        readonly Dictionary<int, float> rdShotAt = new Dictionary<int, float>();  // when each player's newest rocket left (juiceClock)

        void RocketPodLight(Zone z, float t)
        {
            float age = Game.RocketAge(z), since = age - Game.RocketCallIn;
            if (since < 0f)  // its fire coming down
            {
                float q = Mathf.Clamp01((age - 0.3f) / (Game.RocketCallIn - 0.3f));
                AddLight(z.Pos, 90f + 200f * q, FireLightA * q * q * (0.85f + 0.15f * Mathf.Sin(t * 41f)), FireLight);
            }
            else if (since < 0.7f)
                AddLight(z.Pos, 320f, BoomLightA * (1f - since / 0.7f) * (1f - since / 0.7f), FragOrange);
        }

        // --- The pod ----------------------------------------------------------------------------------------------------------

        /// The pod `up` off the floor over `at`, `q` of its fall gone: a plume of fire thinning to smoke behind it.
        void RdFallFire(Zone z, V2 at, float up, float q, float t)
        {
            V2 c = z.Pos;
            EfBegin(c);
            EfDown();
            FanGradient(c, 60f + 50f * q, RdFloorGlow.WithAlpha(0.5f * q * q), RdFloorGlow.WithAlpha(0f), 36);
            EfUp();
            EfEnd();
            Vector3 way = new Vector3(RdFall.X, 0f, -RdFall.Y).normalized, p = EfV(at, up + 24f);
            int n = FxCalm ? 5 : 11;
            for (int i = n; i >= 1; i--)
            {
                float u = (float)i / n;
                Vector3 o = p + way * (18f + 190f * u) + new Vector3(EfNoise(i * 3 + z.Id), EfNoise(i * 5 + z.Id), 0f) * (9f * u);
                EfBillow(o, 21f - 5f * u + 3f * Mathf.Sin(t * 23f + i), Mathf.Clamp01(1.08f - 1.05f * u), 0.9f * (1f - 0.75f * u), t * 2f + i, i + z.Id);
            }
            for (int i = 0; i < (FxCalm ? 0 : 12); i++)  // sparks torn off it
            {
                float u = Mathf.Repeat(t * 2.2f + MtRnd(i), 1f);
                Vector3 o = p + way * (210f * u) + new Vector3(EfNoise(i * 7), EfNoise(i * 11), EfNoise(i * 13)) * (8f + 34f * u);
                MtSpark(o, -way * 14f, 2.4f, 1f - u);
            }
        }

        /// Landed `since` s ago; `alpha` its fade as it folds.
        void RdLanded(Zone z, float since, float alpha, float t)
        {
            V2 c = z.Pos;
            int seed = 31 + z.Id % 9;
            MtCrater(c, 112f, since, 1f - alpha, seed);
            MtHit(c, 104f, since, seed, 0.9f);
            float k = since / 0.8f;
            if (k < 1f)
                for (int i = 0, n = FxCalm ? 8 : 18; i < n; i++)  // dust driven out along the floor
                {
                    V2 d = V2.FromAngle((i + 0.6f * EfNoise(seed + i)) * MathX.Tau / n);
                    float o = MtOut(k, 0f, 1f);
                    EfPuff(c + d * (34f + (84f + 20f * EfNoise(seed + i * 3)) * o), 7f + 12f * k, 11f + 17f * o, RdDust.WithAlpha(0.42f * (1f - k)));
                }
            if (since > 0.3f && since < 3.2f && !FxCalm)  // it stands there smoking
                for (int i = 0; i < 5; i++)
                {
                    float u = Mathf.Repeat(t * 0.55f + i * 0.2f, 1f);
                    V2 at = c + V2.FromAngle(i * 2.4f + 0.7f) * 25f;
                    EfPuff(at + new V2(7f * u, 0f), 10f + 62f * u, 6f + 12f * u, RdSmoke.WithAlpha(0.3f * Mathf.Min(1f, u * 6f) * (1f - u) * Mathf.Clamp01((3.2f - since) / 0.8f)));
                }
        }

        // --- The launcher -----------------------------------------------------------------------------------------------------

        /// After the tube is drawn at `at`: what its last shot blew out of it.
        void RdLaunch(Player p, V2 at, float unit)
        {
            float since = RocketSince(p), last;
            if (since < 90f)
            {
                float when = juiceClock - since;
                if (!rdShotAt.TryGetValue(p.Id, out last) || when > last + 0.1f || last > juiceClock)
                    rdShotAt[p.Id] = when;
            }
            if (!fxOn || !Ef3D || !rdShotAt.TryGetValue(p.Id, out last))
                return;
            float v = juiceClock - last;
            if (v < 0f || v > RdLaunchTime)
                return;
            V2 f = V2.FromAngle(p.Aim), side = new V2(-f.Y, f.X), tube = at + side * (9.5f * unit);
            float z = 36f * unit, u = v / RdLaunchTime;
            V2 front = tube + f * (40f * unit), back = tube - f * (34f * unit);
            if (v < 0.12f)
            {
                float q = 1f - v / 0.12f;
                EfTrail(s => EfV(back - f * (s * (38f + 46f * q)), z - 9f * s), 8, 26f * (0.5f + 0.5f * q), 1f, q, juiceClock);
                EfTrail(s => EfV(front + f * (s * (22f + 24f * q)), z), 7, 22f * (0.5f + 0.5f * q), 1f, q, juiceClock);
                EfPuff(front, z, 20f, RdHot.WithAlpha(0.7f * q));
                EfPuff(back, z, 17f, RdOrange.WithAlpha(0.6f * q));
            }
            int n = FxCalm ? 4 : 9;
            for (int i = 0; i < n; i++)  // the back blast, spreading and sinking to the floor
            {
                float far = (i + 1f) / n, o = MtOut(u, 0f, 1f), wide = EfNoise(p.Id + i * 7) * 22f * far;
                V2 q = back - f * (12f + 92f * far * o) + side * (wide * o);
                EfPuff(q, Mathf.Lerp(z, 12f, far * o) + 10f * u, 6f + (7f + 10f * far) * o, RdSmoke.Mix(RdOrange, 0.5f * Mathf.Clamp01(1f - v / 0.16f)).WithAlpha(0.5f * (1f - u)));
            }
            for (int i = 0; i < (FxCalm ? 1 : 3); i++)  // a curl of it off the muzzle
                EfPuff(front + side * (EfNoise(i + 3) * 5f) + f * (8f * u), z + 4f + 24f * u * (0.5f + 0.3f * i), 4f + 8f * u, RdSmoke.WithAlpha(0.42f * (1f - u)));
        }

        // --- The rocket -------------------------------------------------------------------------------------------------------

        /// How high a rocket flies with `left` s of its flight to go: level from the shoulder, nosing down onto its mark.
        static float RdHigh(float left) => 12f + 24f * Mathf.Clamp01(left / 0.3f);

        /// False outside the 3D view (the flat rocket is drawn then).
        bool RdRocket3D(Bullet b, V2 dir, float t)
        {
            if (!Ef3D || !AbThing("RocketPod"))
                return false;
            float z = RdHigh(b.Life), age = Mathf.Max(0f, b.Life0 - b.Life);
            if (MsThingBegin(RdShellThings + (b.Id & 0xffff), b.Pos, dir.Angle, 1f, RdOrange, 26f, FormPose(t), 1f, 0f, z))
            {
                if (BmAb("RocketPod"))
                    BmHang("rocket", BmBone.Root.Turn(Vector3.zero, b.Life < 0.3f ? 0.1f : 0f, 0f, age * 11f), 0f, 1.1f);
                MsThingEnd();
            }
            if (!fxOn)
                return true;
            float speed = Mathf.Max(1f, b.Vel.Length), flown = age * speed, flame = Mathf.Min(flown, 62f + 8f * Mathf.Sin(t * 61f + b.Id));
            RdTrail(b.Pos, dir, speed, flown, 0f);
            EfTrail(s => EfV(b.Pos - dir * (19f + s * flame), z), 9, 15f, 1f, 1f, t);
            EfPuff(b.Pos - dir * 22f, z, 15f, RdOrange.WithAlpha(0.4f));
            return true;
        }

        /// The smoke a rocket left from where it flew to `end`, `flown` px long, `past` s after it got there.
        void RdTrail(V2 end, V2 dir, float speed, float flown, float past)
        {
            float gap = FxCalm ? RdPuffGap * 2.5f : RdPuffGap;
            for (int i = Mathf.FloorToInt(flown / gap); i >= 0; i--)  // (from the tube: a puff stays where it was let go)
            {
                float back = flown - i * gap, u = (back / speed + past) / RdPuffLife;
                if (u >= 1f || back < 26f && past <= 0f)
                    continue;
                V2 at = end - dir * back + dir.Orthogonal() * (EfNoise(i * 5 + 1) * 7f * u);
                EfPuff(at, 35f + 12f * u + 3f * EfNoise(i * 9), (6f + 11f * MtOut(u, 0f, 1f)) * (1f + 0.25f * EfNoise(i * 3)), RdSmoke.Mix(RdOrange, 0.55f * Mathf.Clamp01(1f - u * 6f)).WithAlpha(0.3f * (1f - u)));
            }
        }

        // --- The blast --------------------------------------------------------------------------------------------------------

        /// FxKind.RocketBlast (Pos, Radius; Pos2 where the rocket left the tube): most of it gone by 0.5 s, so what it hit shows.
        void RdBlast3D(Effect fx)
        {
            float v = fx.T, R = fx.Radius, u = Mathf.Clamp01(v / Mathf.Max(0.1f, fx.Dur));
            V2 c = fx.Pos;
            int seed = (int)(Mathf.Abs(c.X * 3.1f + c.Y * 1.7f) % 997f), part = FxCalm ? 2 : 1;
            V2 path = c - fx.Pos2;
            if (path.LengthSq > 400f)
                RdTrail(c, path.Normalized(), Game.RocketSpeed, path.Length, v);

            float k = Mathf.Clamp01(v / 0.34f), shock = 1f - (1f - k) * (1f - k);
            GrRing(c, R * 0.58f, v, 0.55f);  // (it runs 1.7 times as far: out to the blast's reach)
            if (k < 1f)  // the floor lit, the shock wave running out to its reach
            {
                EfBegin(c);
                EfDown();
                FanGradient(c, R * 1.05f, RdHot.WithAlpha(0.75f * (1f - k)), RdOrange.WithAlpha(0f), 44);
                Arc(c, R * shock, 2f + 6f * (1f - k), new Rgba(1f, 0.93f, 0.8f, 0.9f * (1f - k)), 60);
                EfUp();
                EfWave(c, R * shock, 8f + 34f * (1f - k), RdHot.WithAlpha(0.75f * (1f - k)), 52);
                EfWave(c, R * 0.72f * shock, 14f + 62f * (1f - k), RdOrange.WithAlpha(0.75f * (1f - k)), 44);
                EfEnd();
            }
            if (v < 0.1f && !FxCalm)
            {
                float q = v / 0.1f;
                EfPuff(c, 26f, R * (0.3f + 0.3f * q), RdHot.Mix(Rgba.White, 0.5f).WithAlpha(0.95f * (1f - q)));
                EfDome(c, R * (0.3f + 0.4f * q), R * (0.25f + 0.3f * q), RdHot.WithAlpha(0.6f * (1f - q)));
            }
            for (int i = 0; i < 16; i += part)  // dust driven along behind the wave
            {
                float o = MtOut(v, 0f, 0.5f), a = Mathf.Clamp01(1f - v / 0.6f);
                if (a > 0f)
                    EfPuff(c + V2.FromAngle((i + 0.6f * EfNoise(seed + i)) * MathX.Tau / 16f) * (R * (0.25f + 0.62f * o)), 8f + 16f * u, R * (0.06f + 0.07f * o), RdDust.WithAlpha(0.34f * a));
            }
            for (int i = 0; i < 13; i += part)  // the fire rolling out, low
            {
                float life = 0.46f + 0.16f * MtRnd(i + seed), q = v / life;
                if (q >= 1f)
                    continue;
                float o = MtOut(q, 0f, 1f), far = i < 5 ? 0.24f : 0.52f;
                V2 at = c + V2.FromAngle(i * 2.4f + 0.5f * EfNoise(seed + i)) * (R * far * (0.25f + 0.75f * o) * (0.85f + 0.25f * MtRnd(i + seed + 4)));
                EfBillow(EfV(at, 12f + 40f * o * (0.5f + 0.7f * MtRnd(i + seed + 8))), R * (0.09f + 0.11f * o), Mathf.Clamp01(1.12f - 1.05f * q), 0.95f * (1f - q * q), v * 2f + i, seed + i);
            }
            for (int i = 0; i < 9; i += part)  // ... and up: a stem and a cap, white hot to black
            {
                bool cap = i >= 4;
                float o = MtOut(u, 0f, 1f), g = i * 1.257f + seed;
                float high = 16f + (cap ? 118f : 24f + 24f * i) * o, off = cap ? 0.15f * o : 0.03f;
                V2 at = c + V2.FromAngle(g) * (R * off);
                EfBillow(EfV(at, high + (cap ? 7f * EfNoise(seed + i) : 0f)), R * (cap ? 0.1f + 0.08f * o : 0.11f - 0.01f * i), Mathf.Clamp01(1.1f - 1.5f * u - (cap ? 0f : 0.15f)), (cap ? 0.85f : 0.7f) * (1f - u * u), v * 2f + i, seed + i * 3);
            }
            for (int i = 0; i < 12; i += part)  // the floor in burning pieces
            {
                float way = MtRnd(i + seed + 50) * MathX.Tau, vz = 150f + 190f * MtRnd(i + seed + 60), air = vz / 310f;
                float speed = R * (0.5f + 0.5f * MtRnd(i + seed + 70)) / air, q = Mathf.Min(v, air), s = 2.6f + 3.4f * MtRnd(i + seed + 80);
                float hot = Mathf.Clamp01(1f - v * 1.3f), z = Mathf.Max(0f, vz * q - 310f * q * q) + s * 0.5f;
                V2 d = V2.FromAngle(way), at = c + d * (R * 0.1f + speed * q);
                EfBegin(at, z);
                EfRock(at, s, i + seed + 0.37f * (v < air ? (int)(v * 24f) : 0), MtDark, MtCrust.Mix(MtFire, 0.55f * hot), MtLite, MtGold.WithAlpha(hot), 1f - MtRise(u, 0.8f, 1f));
                EfEnd();
                if (v < air)
                    MtSpark(EfV(at, z), new Vector3(d.X * speed, d.Y * speed, vz - 620f * q) * 0.07f, s * 1.1f, 0.9f * hot);
            }
            for (int i = 0; i < 26; i += part)
            {
                float life = 0.25f + 0.4f * MtRnd(i + seed + 95), vz = 60f + 260f * MtRnd(i + seed + 99), speed = R * (1.1f + 1.3f * MtRnd(i + seed + 12)), z = 14f + vz * v - 260f * v * v;
                if (v > life || z <= 0f)
                    continue;
                V2 d = V2.FromAngle(MtRnd(i + seed + 90) * MathX.Tau);
                MtSpark(EfV(c + d * (speed * v), z), new Vector3(d.X * speed, d.Y * speed, vz - 520f * v) * 0.05f, 2.8f, 1f - v / life);
            }
        }

        // --- The burning ground -----------------------------------------------------------------------------------------------

        /// How much of an older pool's fire at `at` still shows: where a newer one burns, that one's flames stand alone.
        float RdUncovered(Zone z, V2 at)
        {
            float show = 1f;
            foreach (var o in game.Zones.Values)
                if (o.Kind == ZoneKind.RocketFire && o.Id > z.Id && at.CloserThan(o.Pos, o.Radius * 0.9f))
                    show = Mathf.Min(show, Mathf.Clamp01(1f - (o.Duration - o.T) / 0.35f));
            return show;
        }

        /// A flame of two tongues: EfFire's for many at once.
        void RdFlame(V2 at, float w, float h, float a, float t, float seed)
        {
            EfSolidAt(at);
            Vector3 lo = EfCam(EfV(at, 0f)), up = EfCam(EfV(at, h * (0.88f + 0.12f * Mathf.Sin(t * 12f + seed * 2.3f)))) - lo;
            EfTongue(lo, up, w, 0.08f, 0.64f, a * 0.9f, t, seed, 6, true);
            EfTongue(lo, up * 0.6f, w * 0.55f, 0.08f, 0.98f, a, t, seed + 0.4f, 5, true);
            EfSolidDone();
        }

        void RdFire3D(Zone z, float t)
        {
            V2 c = z.Pos;
            float R = z.Radius, age = z.Duration - z.T, fade = Mathf.Clamp01(z.T / 0.7f), on = Mathf.Clamp01(age / 0.25f) * fade, heat = Mathf.Exp(-age * 0.9f);
            float whole = RdUncovered(z, c), beat = 0.92f + 0.08f * Mathf.Sin(t * 13f + z.Id);
            int seed = z.Id * 7 % 991;
            EfBegin(c);
            EfDown();
            FanGradient(c, R * 1.08f, MtSoot.WithAlpha(0.95f * fade), MtSoot.WithAlpha(0f), 40);
            for (int i = 0; i < 8; i++)  // burnt in blotches
                FanGradient(c + V2.FromAngle(i * MathX.Tau / 8f + seed) * (R * (0.42f + 0.16f * MtRnd(seed + i))), R * (0.34f + 0.16f * MtRnd(seed + i + 9)), MtSoot.WithAlpha(0.6f * fade), MtSoot.WithAlpha(0f), 20);
            FanGradient(c, R, RdFloorGlow.WithAlpha((0.14f + 0.42f * heat) * on * beat * (0.4f + 0.6f * whole)), RdFloorGlow.WithAlpha(0.05f * on), 40);
            for (int i = 0; i < 8; i++)  // cracks, still glowing
            {
                float g = (i + 0.35f * EfNoise(seed + i)) * MathX.Tau / 8f, far = R * (0.6f + 0.3f * MtRnd(seed + i));
                V2 a = c + V2.FromAngle(g) * (R * 0.08f);
                for (int j = 1; j <= 5; j++)
                {
                    float q = j / 5f;
                    V2 b = c + V2.FromAngle(g + 0.2f * EfNoise(seed + i * 11 + j)) * (far * q);
                    float ink = (0.3f + 0.6f * heat) * fade * beat * (1f - 0.6f * q);
                    Line(a, b, 5.5f * (1.1f - q), MtFire.WithAlpha(0.45f * ink));
                    Line(a, b, 2.2f * (1.1f - q), MtGold.WithAlpha(ink));
                    a = b;
                }
            }
            EfUp();
            EfEnd();
            if (on <= 0.02f)
                return;
            bool newest = true;
            foreach (var o in game.Zones.Values)
                newest &= o.Kind != ZoneKind.RocketFire || o.Id <= z.Id;
            int n = FxCalm ? 7 : 13, rim = FxCalm ? 10 : 18;
            for (int i = 0; i < n; i++)
            {
                float far = Mathf.Sqrt((i + 0.4f) / n), size = 0.7f + 0.6f * MtRnd(seed + i * 3);
                V2 at = c + V2.FromAngle(i * 2.4f + seed) * (R * 0.82f * far);
                float a = on * RdUncovered(z, at), w = 27f * size, h = (104f - 42f * far) * size * (0.3f + 0.7f * a);
                if (a <= 0.03f)
                    continue;
                if (newest)
                    EfFire(at, 0f, w, h, 0.78f * a, t, seed + i, 0.08f);
                else
                    RdFlame(at, w, h, 0.78f * a, t, seed + i);
            }
            for (int i = 0; i < rim; i++)  // its edge: low flames, so how far it burns is plain
            {
                V2 at = c + V2.FromAngle((i + 0.25f * EfNoise(seed + i)) * MathX.Tau / rim) * R;
                float a = on * RdUncovered(z, at);
                if (a > 0.03f)
                    RdFlame(at, 17f, (21f + 13f * MtRnd(seed + i)) * (0.4f + 0.6f * a), 0.8f * a, t, seed + i * 1.3f);
            }
            if (FxCalm)
                return;
            for (int i = 0; i < 9; i++)  // embers going up, and a little smoke
            {
                float u = Mathf.Repeat(t * (0.7f + 0.4f * MtRnd(seed + i)) + MtRnd(seed + i + 9), 1f);
                V2 at = c + V2.FromAngle(i * 2.1f + seed) * (R * 0.75f * MtRnd(seed + i + 20)) + new V2(9f * Mathf.Sin(t * 2.3f + i) * u, 0f);
                MtSpark(EfV(at, 14f + 74f * u), new Vector3(3f * Mathf.Cos(t * 2.3f + i), 0f, 6f), 2f, whole * on * (1f - u));
                if (i % 3 == 0)
                    EfPuff(at, 34f + 60f * u, 9f + 13f * u, FlSoot.Mix(RdSmoke, 0.25f).WithAlpha(0.2f * whole * on * Mathf.Min(1f, 5f * u) * (1f - u)));
            }
        }
    }
}
