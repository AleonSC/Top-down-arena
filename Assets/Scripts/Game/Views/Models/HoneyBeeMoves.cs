using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Honeybee Staff in the 3D view (Core/HoneybeeStaff.cs; "Dipped in Gold" from Docs/HoneybeeRework.md): its bees, what their honey does, its spray.
    ///   - A bee (DrawHoneyBees, from HyTick's eyes on it): a wax cell opens in the air where you clicked (HyHatch), it leaves with a streak of light, and off
    ///     your honey it goes down, touches (FxKind.BeeBounce: HyTouch) and comes up golden and bigger, dripping.
    ///   - A sting (FxKind.BeeSting: HySting), a golden one's burst (HyBlast: a crown of honey, a spout, comb of light over the floor), a harvest the same.
    ///   - The spray's globs (HyGlob).
    /// The puddles, the meter and the callouts are HoneybeeLook.cs's.
    public partial class ArenaApp
    {
        static readonly Rgba HyHoney = new Rgba(1f, 0.62f, 0.07f), HyDeep = new Rgba(0.56f, 0.25f, 0.015f), HyLight = new Rgba(1f, 0.93f, 0.62f), HyGold = new Rgba(1f, 0.78f, 0.24f),
            HyAmber = new Rgba(0.86f, 0.46f, 0.04f), HyRim = new Rgba(1f, 0.84f, 0.4f, 0.8f), HyWax = new Rgba(1f, 0.86f, 0.5f);
        const int HyIds = 960000, HyBeeIds = 965000, HyCellIds = 970000, HyEach = 4096;  // kept triangles: the spouts', the bees', their cells'
        const float HyCruise = 24f, HyRise = 44f, HyHatchTime = 0.36f;
        const int HyTrail = 9;
        const float HyTrailGap = 0.011f;  // (s between its places)

        /// What the screen remembers of a bee.
        sealed class HyBee
        {
            public float Born, Dip = -9f, Seen, Lean, Size;  // when it was first seen; when it last turned down at honey
            public bool Cell, Gold, Staff;
            public V2 At0;
            public Vector3 At, Way = Vector3.right;
            public readonly Vector3[] Trail = new Vector3[40];
            public readonly float[] TrailT = new float[40];
            public int Trails;
        }
        readonly Dictionary<int, HyBee> hyBees = new Dictionary<int, HyBee>();
        readonly List<int> hyGone = new List<int>();
        readonly List<Vector4> hyStains = new List<Vector4>();

        static Vector3 HyV(V2 d, float z) => new Vector3(d.X, d.Y, z);

        /// Once a frame (Juice.cs): where each bee is, how high, which way it leans.
        void HyTick()
        {
            float now = KtClock;
            foreach (var m in game.Minions.Values)
            {
                if (m.Kind != MinionKind.Bee)
                    continue;
                if (!hyBees.TryGetValue(m.Id, out var b))
                {
                    hyBees[m.Id] = b = new HyBee { Born = now, Cell = m.Wind < 1f, At0 = m.Disp, At = Orb3(m.Disp, 32f) };
                    b.Staff = !game.Players.TryGetValue(m.Owner, out var p) || p.Weapon.Id == WeaponId.HoneybeeStaff;  // (the Bumble Remote's are small)
                }
                float dt = now - b.Seen;
                if (b.Seen > 0f && dt <= 0f)
                    continue;
                b.Seen = now;
                if (m.Wind > 1f && now - b.Dip > Game.BeeBounce)
                    b.Dip = now - (m.Wind - 1f) * Game.BeeBounce;
                float dip = (now - b.Dip) / Game.BeeBounce, touch = Game.BeeTouch - 1f, age = now - b.Born, z;
                if (dip < touch)
                    z = Mathf.Lerp(b.Cell && age < 0.5f ? HyRise : HyCruise + 8f, 4f, OrbLin(dip, 0f, touch) * OrbLin(dip, 0f, touch));
                else if (b.Dip > 0f && dip < 2.6f)
                    z = HyCruise + (4f - HyCruise) * (1f - OrbLin(dip, touch, 1f)) + 16f * Mathf.Sin(MathX.Pi * OrbLin(dip, touch, 2.6f));
                else
                    z = HyCruise + (b.Cell ? (HyRise - HyCruise) * (1f - OrbSoft(age, 0.12f, 0.4f)) : 6f * Mathf.Sin(MathX.Pi * OrbLin(age, 0f, 0.3f)));
                z += 2f * Mathf.Sin(now * 9f + m.Id);
                Vector3 at = Orb3(m.Disp, z), v = dt > 0.0001f ? (at - b.At) / dt : Vector3.zero;
                if (b.Trails == 0 || v.sqrMagnitude > 1e7f)
                    v = Vector3.zero;  // (new, or moved by the host: not flown)
                if (v.magnitude > 30f)
                {
                    Vector3 way = v.normalized;
                    b.Lean = Mathf.Lerp(b.Lean, Mathf.Clamp((b.Way.x * way.y - b.Way.y * way.x) / Mathf.Max(0.004f, dt) * 0.08f, -1.2f, 1.2f), Mathf.Min(1f, dt * 20f));
                    b.Way = Vector3.Lerp(b.Way, way, Mathf.Min(1f, dt * 30f)).normalized;
                }
                else
                    b.Lean *= Mathf.Exp(-dt * 8f);
                b.At = at;
                b.Gold = m.Stacks > 0;
                b.Size = (b.Staff ? 1.15f : 0.75f) + (b.Staff ? 0.35f : 0.2f) * (b.Gold ? OrbSoft(dip, touch - 0.1f, touch + 0.2f) : 0f);
                b.Trail[b.Trails % 40] = at;
                b.TrailT[b.Trails++ % 40] = now;
            }
            if (hyBees.Count == 0)
                return;
            hyGone.Clear();
            foreach (var kv in hyBees)
                if (now - kv.Value.Seen > HyHatchTime || now < kv.Value.Seen)
                    hyGone.Add(kv.Key);  // (its cell may still be falling apart)
            foreach (int id in hyGone)
                hyBees.Remove(id);
        }

        /// A new effect, for your own ears and hands (Juice.cs): a tick for a sting, a beat for a golden one.
        void HyFeel(Effect fx, Player me)
        {
            if (fx.Kind != FxKind.BeeSting || me == null || (int)fx.Pos2.Y != me.Id)
                return;
            OrbBlow(0.03f, 5f);  // ClipFeel.cs
        }

        /// Over the arena (WorldRenderer.cs): everything the Honeybee Staffs (and the Bumble Remote's bees) have out.
        void DrawHoneyBees()
        {
            if (!Ef3D)
                return;
            float now = KtClock;
            foreach (var b in game.Bullets.Values)
                if (b.Kind == Defs.HoneyGlob)
                    HyGlob(b);
            foreach (var kv in hyBees)
            {
                var b = kv.Value;
                if (b.Cell)
                    HyHatch(kv.Key, b.At0, 30f, now - b.Born);
                if (game.Minions.TryGetValue(kv.Key, out var m))
                    HyFlies(m, b, now);
            }
            foreach (var fx in FxOf(FxKind.BeeBounce))
                if (fx.T < fx.Dur)
                {
                    HyTouch(fx);
                    HyFloor(fx.Pos);
                }
            foreach (var fx in FxOf(FxKind.BeeSting))
                if (fx.T < fx.Dur)
                {
                    bool gold = fx.Pos2.Y > 0f;
                    int seed = HySeed(fx);
                    HySting(Orb3(fx.Pos, 22f), HyV(V2.FromAngle(fx.Radius), -0.25f), fx.T, seed, gold ? 1.5f : 1f);
                    if (gold && !HyTwin(fx))
                        HyBlast(seed, fx.Pos, 54f, fx.T, 1.1f, 60f);
                    HyFloor(fx.Pos);
                }
            foreach (var fx in FxOf(FxKind.HoneyHarvest))
                if (fx.T < fx.Dur)
                {
                    HyBlast(HySeed(fx), fx.Pos, 50f + Mathf.Max(8f, fx.Radius), fx.T, 1.4f, 92f);
                    HyFloor(fx.Pos);
                }
        }

        /// A golden sting right after another on the same enemy (the click's second bee): one burst is enough for both.
        bool HyTwin(Effect fx)
        {
            foreach (var o in FxOf(FxKind.BeeSting))
                if (o != fx && o.Pos2.Y == fx.Pos2.Y && o.Pos2.X == fx.Pos2.X && o.T - fx.T < 0.15f && (o.T > fx.T || o.T == fx.T && o.Pos.X < fx.Pos.X))
                    return true;
            return false;
        }

        static int HySeed(Effect fx) => Math.Abs(Mathf.RoundToInt(fx.Pos.X * 7f) * 31 + Mathf.RoundToInt(fx.Pos.Y * 5f)) % 997;

        // --- Bees --------------------------------------------------------------------------------------------------------------------

        void HyFlies(Minion m, HyBee b, float now)
        {
            float age = now - b.Born, up = b.Cell ? OrbEase(age, 0.03f, 0.12f) : 1f, fade = m.T < 0.6f ? Mathf.Clamp01(m.T / 0.6f) : 1f, k = b.Size * (0.3f + 0.7f * up), gild = b.Gold ? 1f : 0f;
            if (up <= 0f)
                return;
            int last = b.Trails - 1, kept = Mathf.Min(b.Trails, 40);
            float gone = 0f;
            Vector3 q = b.At;
            if (kept > 1)  // the light behind it, and where it's wet, its drips
            {
                float sp = (b.At - HyWas(b, now - 0.03f, last, kept)).magnitude / 0.03f, fast = Mathf.Clamp01((sp - 60f) / 260f) * fade;
                Rgba hot = b.Gold ? HyHoney : HyGold;
                for (int i = 1; fast > 0.02f && i <= HyTrail; i++)
                {
                    gone = HyTrailGap * i;
                    if (now - gone < b.Born)
                        break;
                    Vector3 n = HyWas(b, now - gone, last, kept);
                    float f = 1f - i / (HyTrail + 0.5f);
                    EfStick(q, n, 6.5f * k * f, 6.5f * k * (f - 0.1f), hot.WithAlpha(0.62f * f * fast), hot.WithAlpha(0.55f * (f - 0.1f) * fast));
                    EfStick(q, n, 2.4f * k * f, 2.2f * k * f, HyLight.WithAlpha(0.9f * f * fast), HyLight.WithAlpha(0.8f * f * fast));
                    q = n;
                }
                for (int i = 0; b.Gold && i < 5; i++)
                {
                    float old = MathX.Fmod(now * 3.3f + OrbRnd(m.Id + i * 3), 1f) * 0.3f;
                    if (now - old < b.Dip + 0.1f)
                        continue;
                    Vector3 d = HyWas(b, now - old, last, kept);
                    d.z = Mathf.Max(1f, d.z - 230f * old * old);
                    EfStick(d, d + new Vector3(0f, 0f, 4f + 12f * old), 3.6f * (1f - old * 2f), 0.8f, HyHoney, HyDeep);
                }
            }
            if (b.Gold)
                EfPuff(OrbXY(b.At), b.At.z, 15f, HyGold.WithAlpha(0.5f * fade));
            V2 g = OrbXY(b.At);
            float hi = Mathf.Clamp01(b.At.z / 130f), r = 5f * k;
            EfBegin(g);
            EfDown();
            Ellipse(g, r * (1.3f - 0.4f * hi), r * (0.9f - 0.3f * hi), 0f, new Rgba(0f, 0f, 0f, (0.4f - 0.28f * hi) * fade), 12);
            EfUp();
            EfEnd();
            HyModel(m.Id, b.At, b.Way, k, b.Lean, gild, fade, now);
        }

        /// Where it was at `t`.
        static Vector3 HyWas(HyBee b, float t, int last, int kept)
        {
            for (int i = 0; i < kept - 1; i++)
            {
                int a = (last - i) % 40, c = (last - i - 1) % 40;
                if (b.TrailT[c] <= t)
                    return Vector3.Lerp(b.Trail[c], b.Trail[a], OrbLin(t, b.TrailT[c], b.TrailT[a] + 1e-5f));
            }
            return b.Trail[(last - kept + 1) % 40];
        }

        /// One bee at `at`, flying `way`, rolled over by `roll`; gild 0-1: wet with honey.
        void HyModel(int id, Vector3 at, Vector3 way, float k, float roll, float gild, float alpha, float t)
        {
            V2 o = OrbXY(at);
            if (k < 0.05f || alpha < 0.02f || !PvModelBegin(o))
                return;
            MsBegin(o, 0f, 1f, BeeGold, 18f);
            m3Rise = at.z;
            mAlpha = alpha;
            if (BmAb("Bee"))
            {
                float beat = Mathf.Sin(t * 190f + id * 1.7f);
                var flat = BmBone.Along(Vector3.zero, way, Vector3.forward);
                var body = BmBone.Along(Vector3.zero, way, flat.Z * Mathf.Cos(roll) + flat.Y * Mathf.Sin(roll));
                bmTint = Rgba.White.Mix(new Rgba(1.7f, 1.25f, 0.5f), gild);
                bmHot = gild > 0f ? HyGold.WithAlpha(0.35f * gild) : default(Rgba);
                AbPut("body", body.O, body.X * k, body.Y * k, body.Z * k);
                bmTint = Rgba.White;
                bmHot = default(Rgba);
                for (int s = -1; s <= 1; s += 2)
                {
                    AbVane("wingF", body, V3(2.4f, 1.4f, 3.6f), s, 0.52f + beat * 0.5f, 0.34f, k);
                    AbVane("wingH", body, V3(0.4f, 1.4f, 3.4f), s, 0.34f + beat * 0.44f, 0.66f, k);
                }
            }
            else
                MsBeelet(BeeGold, BeeStripe, k, id, t);  // (built in code: SculptedMinions.cs)
            MsEnd(HyBeeIds + id % HyEach, 0f, 0);
            m3Bias = 0f;
            m3Rise = 0f;
            mAlpha = 1f;
            PvModelEnd();
            PvFloor();
        }

        /// The wax cell that opens in the air where you clicked, a flash, and its walls thrown off as the bee leaves it.
        void HyHatch(int id, V2 c, float z, float age)
        {
            if (age < 0f || age > HyHatchTime)
                return;
            const float R = 11f;
            float up = OrbEase(age, 0f, 0.07f), gone = OrbLin(age, 0.1f, 0.32f);
            Vector3 at = Orb3(c, z);
            if (gone <= 0f)
                HyCell(HyCellIds + id % HyEach, Orb3(c, z - 4f), R * (1.25f * up - 0.25f * OrbLin(age, 0.06f, 0.1f)), 8f * up, 1f - OrbLin(age, 0.04f, 0.1f), 1f - OrbLin(age, 0f, 0.1f), age * 3f);
            else
                for (int i = 0; i < 6; i++)
                {
                    float a = i * MathX.Tau / 6f + id, r = R * (0.9f + 1.9f * OrbEase(gone, 0f, 1f));
                    Vector3 p = at + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 12f * gone - 30f * gone * gone), d = new Vector3(-Mathf.Sin(a + gone * 5f), Mathf.Cos(a + gone * 5f), 0.5f * Mathf.Sin(gone * 9f + i)).normalized * (5f * (1f - gone));
                    p.z = Mathf.Max(1f, p.z);
                    EfStick(p - d, p + d, 4.6f * (1f - gone), 4.6f * (1f - gone), HyWax, HyGold);
                }
            if (fxOn && age < 0.16f)
                EfPuff(c, at.z, 20f * (1f - age / 0.16f), HyLight.WithAlpha(0.8f * (1f - age / 0.16f)));
            if (age < 0.24f)  // the click itself, on the floor
            {
                float k = age / 0.24f;
                EfBegin(c);
                EfDown();
                HexOutline(c, 9f + 24f * OrbEase(k, 0f, 1f), 3.2f * (1f - k) + 0.3f, HyLight.WithAlpha(0.8f * (1f - k)));
                EfUp();
                EfEnd();
            }
        }

        /// A wax cell in the air with its mouth up: six walls round honey (`fill` 0-1 of its depth), `h` high, glowing by `lit`.
        void HyCell(int id, Vector3 at, float R, float h, float fill, float lit, float turn)
        {
            if (h < 0.4f || R < 1f)
                return;
            HySolid(id, at, Mathf.Max(20f, R), () =>
            {
                Vector3 u = new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0f), v = new Vector3(-Mathf.Sin(turn), Mathf.Cos(turn), 0f), n = Vector3.forward;
                msGloss = 0.35f;
                Rgba wax = HyWax.Mix(HyAmber, 0.3f).Mix(HyLight, lit * 0.7f);
                for (int i = 0; i < 6; i++)
                {
                    float m = (i + 0.5f) * MathX.Tau / 6f;
                    Vector3 w = u * Mathf.Cos(m) + v * Mathf.Sin(m);
                    MsBox(w * (R * 0.8f) + n * (h * 0.5f), Vector3.Cross(n, w), w, n, new Vector3(R * 0.5f, R * 0.075f, h * 0.5f), R * 0.03f, wax);
                }
                if (fill <= 0.02f)
                    return;
                msGloss = 1f;
                int k = 0;
                Vector3 top = n * (h * (0.1f + 0.78f * fill));
                MsRing(ref k, 6, top - n * 0.6f, u, v, R * 0.84f, n, 0.5f);
                MsRing(ref k, 6, top, u, v, R * 0.78f, n, 1f);
                MsRing(ref k, 6, top + n * (1.6f * fill), u, v, 0.01f, n, 1f);
                m3Bias = 1f;
                MsSkin(k, 6, HyAmber.Mix(HyHoney, 0.4f + 0.5f * lit).Mix(HyLight, lit * 0.55f), Vector3.zero);
                m3Bias = 0f;
            });
        }

        /// A bee touching honey: it splashes up round it and along its way.
        void HyTouch(Effect fx)
        {
            int seed = HySeed(fx);
            V2 way = V2.FromAngle(fx.Radius);
            HyCrown(fx.Pos, 24f, fx.T, seed, 1.2f);
            HySpray(Orb3(fx.Pos, 2f), 40f, 130f, fx.T, 9, seed + 400, way * 90f, 0.85f);
            if (fx.T < 0.14f)
                EfPuff(fx.Pos, 8f, 26f * (1f - fx.T / 0.14f), HyLight.WithAlpha(0.8f * (1f - fx.T / 0.14f)));
        }

        /// A sting going in: a white star, a wax hexagon flung open round it, honey out of the far side.
        void HySting(Vector3 at, Vector3 way, float age, int seed, float size)
        {
            if (!fxOn || age > 0.9f)
                return;
            way = way.normalized;
            float k = OrbLin(age, 0f, 0.26f), f = 1f - k;
            if (k < 1f)
            {
                EfPuff(OrbXY(at), at.z, 15f * size * f, HyLight.WithAlpha(0.9f * f));
                Vector3 s = Vector3.Cross(way, Vector3.forward).normalized, u = Vector3.Cross(s, way);
                float r = (7f + 21f * OrbEase(k, 0f, 1f)) * size;
                var ink = HyLight.Mix(HyGold, k).WithAlpha(f);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * MathX.Tau / 6f, b = (i + 1) * MathX.Tau / 6f;
                    Vector3 p = at + (s * Mathf.Cos(a) + u * Mathf.Sin(a)) * r, q = at + (s * Mathf.Cos(b) + u * Mathf.Sin(b)) * r;
                    p.z = Mathf.Max(0.6f, p.z);
                    q.z = Mathf.Max(0.6f, q.z);
                    EfStick(p, q, 4f * size * f, 4f * size * f, ink, ink);
                }
                for (int i = 0; i < 7; i++)
                {
                    float a = i * 2.4f + seed, l = (12f + 30f * OrbRnd(i + seed + 4)) * size * OrbEase(k, 0f, 1f);
                    Vector3 d = (way * 0.9f + (s * Mathf.Cos(a) + u * Mathf.Sin(a)) * (0.3f + 0.6f * OrbRnd(i + seed))).normalized;
                    EfStick(at + d * (l * 0.45f), at + d * l, 1f, 4.6f * size * f, HyHoney, HyLight);
                }
            }
            HySpray(at, 60f * size, 90f, age, (int)(6f * size), 900 + seed * 11, new V2(way.x, way.y) * 70f, 0.62f * size);
        }

        /// A blast of honey: the flash, a crown, a spout, hexagons of light run out over the floor.
        void HyBlast(int id, V2 c, float R, float age, float high, float spout)
        {
            HyCrown(c, R, age, id * 7, high);
            HyComb(c, R * 0.85f, age);
            float up = age < 0.08f ? OrbEase(age, 0f, 0.08f) : 1f - OrbSoft(age, 0.16f, 0.44f);
            HySpout(HyIds + id, c, R * 0.3f, spout * up, id, age);
            float k = OrbLin(age, 0f, 0.42f);
            if (k >= 1f)
                return;
            EfWave(c, R * 1.1f * OrbEase(k, 0f, 1f) + 12f, 46f * (1f - k), HyHoney.Mix(HyLight, 0.5f).WithAlpha(0.75f * (1f - k)), 54);
            if (fxOn && age < 0.07f)
                EfPuff(c, 22f, R * 0.5f * (1f - age / 0.07f), HyLight.WithAlpha(0.95f));
            EfBegin(c);
            EfDown();
            for (int i = 0; i < 3; i++)
            {
                float q = OrbLin(age, 0.05f * i, 0.34f + 0.05f * i);
                if (q > 0f && q < 1f)
                    HexOutline(c, R * (0.3f + 1.15f * OrbEase(q, 0f, 1f)), 6f * (1f - q) + 0.4f, HyLight.WithAlpha(0.85f * (1f - q)));
            }
            EfUp();
            EfEnd();
        }

        // --- The spray -------------------------------------------------------------------------------------------------------------

        /// A glob on its way: a fat drop on a strand, over in an arc from the hive to the floor.
        void HyGlob(Bullet b)
        {
            float whole = Mathf.Max(0.05f, b.Life0), u = Mathf.Clamp01(1f - b.Life / whole), fat = 4.6f + 3.6f * OrbRnd(b.Id);
            Func<float, Vector3> way = w => Orb3(b.Pos + b.Vel * ((w - u) * whole), Mathf.Lerp(28f, 1f, w) + (18f + 14f * OrbRnd(b.Id + 5)) * 4f * w * (1f - w));
            Vector3 p = way(u), q = way(Mathf.Max(0f, u - 0.16f)), up = new Vector3(0f, 0f, fat * 0.2f);
            EfStick(p, q, fat, 1.4f, HyHoney, HyAmber);
            EfBall(OrbXY(p), p.z, fat * 0.55f, HyHoney, 9);
            EfStick(p + up, Vector3.Lerp(p, q, 0.5f) + up, fat * 0.25f, 0.4f, HyLight, HyLight);
        }

        // --- Honey ------------------------------------------------------------------------------------------------------------------

        /// A solid thing at `at`, built round its own place (x ahead, y toward the camera, z up); below the floor is cut off.
        void HySolid(int id, Vector3 at, float tall, Action build)
        {
            V2 o = OrbXY(at);
            if (!PvModelBegin(o))
                return;
            MsBegin(o, 0f, 1f, HyRim, tall);
            m3Rise = at.z;
            msGloss = 0.75f;
            build();
            MsWhole();
            MsEnd(id, 0f, 0);
            m3Bias = 0f;
            m3Rise = 0f;
            PvModelEnd();
            PvFloor();
        }

        /// A jet of honey, `h` high: thick strands twisting up out of the floor, drops off their ends.
        void HySpout(int id, V2 c, float R, float h, int seed, float t)
        {
            if (h < 3f)
                return;
            const int n = 13;
            Func<int, float, Vector3> way = (j, u) =>
            {
                float a = j * 2.39996f + seed, far = R * (0.16f + 0.34f * OrbRnd(j + seed)), hi = h * (0.5f + 0.55f * OrbRnd(j + seed + 7)) * (j < 4 ? 1.12f : 0.84f);
                float fling = R * (j < 4 ? 0.5f : 1.15f) * (0.6f + 0.7f * OrbRnd(j + seed + 3)), tw = a + 0.9f * u + 0.16f * Mathf.Sin(u * 7f - t * 21f + j), r = far * (1f - 0.4f * u) + fling * u * u;
                return new Vector3(Mathf.Cos(tw) * r, Mathf.Sin(tw) * r, hi * (1.5f * u - 0.5f * u * u * u) - 4f);
            };
            HySolid(id, Orb3(c, 0.5f), Mathf.Max(40f, h), () =>
            {
                for (int j = 0; j < n; j++)
                {
                    int q = j;
                    float w = R * (j < 4 ? 0.25f : 0.17f);
                    GkTube(u => way(q, u), u => w * Mathf.Pow(1f - u, 0.75f) * (1f + 0.22f * Mathf.Sin(u * 17f - t * 30f + q)), j % 3 == 0 ? HyHoney : j % 3 == 1 ? HyDeep.Mix(HyHoney, 0.55f) : HyGold, 11);
                }
            });
            for (int j = 0; fxOn && j < n; j++)
            {
                Vector3 v = way(j, 1f), o = (v - way(j, 0.9f)).normalized;
                for (int i = 0; i < 2; i++)
                {
                    float ph = MathX.Fmod(t * 5f + OrbRnd(j + i * 9), 1f);
                    Vector3 p = HyV(c, 0f) + v + o * (4f + 26f * (ph + i) / 2f) - new Vector3(0f, 0f, 9f * ph * ph);
                    EfBall(OrbXY(p), Mathf.Max(1f, p.z), (2.7f - 0.6f * i) * (1f - 0.4f * ph), HyHoney, 8);
                }
            }
        }

        /// Honey struck: spokes of it over the floor, and a torn sheet of it thrown up in a ring, its tips pulled out into strands that let their drops go.
        void HyCrown(V2 c, float R, float age, int seed, float high)
        {
            if (age < 0f || age > 2.2f)
                return;
            float k = OrbLin(age, 0f, 0.46f), e = OrbEase(age, 0f, 0.3f), f = 1f - OrbLin(age, 0.45f, 1.4f);
            EfBegin(c);
            EfDown();
            var wet = HyDeep.Mix(HyHoney, 0.5f).WithAlpha(0.9f * f);
            for (int i = 0; i < 26 && f > 0f; i++)
            {
                V2 d = V2.FromAngle((i + 0.7f * OrbRnd(i + seed)) * MathX.Tau / 26f), w = d.Orthogonal();
                float r0 = R * 0.3f, r1 = R * (0.62f + 0.62f * OrbRnd(i + seed + 9)) * e, wide = R * (0.035f + 0.05f * OrbRnd(i + seed + 19));
                if (r1 <= r0)
                    continue;
                Quad(c + d * r0 + w * wide, c + d * r1 + w * (wide * 0.5f), c + d * r1 - w * (wide * 0.5f), c + d * r0 - w * wide, wet);
                Circle(c + d * r1, wide * 1.3f, wet, 8);
            }
            if (k < 1f)
            {
                FanGradient(c, R * (0.5f + 0.6f * e), HyLight.WithAlpha(0.6f * (1f - k)), HyHoney.WithAlpha(0f), 40);
                Arc(c, R * 1.15f * e, 4f * (1f - k) + 0.5f, HyLight.WithAlpha(0.6f * (1f - k)), 56);
            }
            EfUp();
            if (k < 1f)
                HySheet(c, R, k, e, seed, high);
            EfEnd();
            if (!fxOn)
                return;
            if (age < 0.7f && R > 30f)
            {
                float u = age / 0.7f;
                for (int i = 0; i < 10; i++)
                    EfPuff(c + V2.FromAngle(OrbRnd(i + seed + 300) * MathX.Tau) * (R * (0.3f + 0.75f * OrbRnd(i + seed + 320)) * OrbEase(u, 0f, 1f)), 8f + 30f * OrbRnd(i + seed + 340) * u, R * (0.2f + 0.26f * u), new Rgba(1f, 0.78f, 0.3f, 0.3f * (1f - u)));
            }
            HySpray(Orb3(c, 6f), R * 2.1f, 250f * Mathf.Sqrt(high), age, R > 30f ? 30 : 14, seed + 100, V2.Zero, Mathf.Clamp(R / 80f, 0.6f, 1.25f));
        }

        void HySheet(V2 c, float R, float k, float e, int seed, float high)
        {
            int n = R > 30f ? 54 : 30;
            float rise = Mathf.Sin(MathX.Pi * Mathf.Pow(k, 0.55f)), r = R * (0.3f + 0.4f * e), thin = 1f - OrbLin(k, 0.6f, 1f), al = 0.97f * (1f - OrbLin(k, 0.8f, 1f)), l0 = 0.25f + 0.5f * k;
            Func<int, float> tall = j =>
            {
                float a = j * MathX.Tau / n, tear = 0.5f + 0.5f * Mathf.Cos(a * 11f + seed + 1.3f * Mathf.Sin(a * 2f + seed));
                return R * 0.5f * high * rise * (0.26f + 0.92f * tear * tear * tear * (0.65f + 0.5f * OrbRnd(j / 6 + seed))) * (0.8f - 0.3f * Mathf.Sin(a));
            };
            Func<int, float, Color> ink = (q, up) =>
            {
                float fold = 0.5f + 0.5f * Mathf.Sin(q * MathX.Tau * 15f / n + seed);
                return EfInk(HyDeep.Mix(HyHoney, Mathf.Clamp01(0.12f + 0.55f * up + 0.35f * fold)).Mix(HyLight, up > 0.9f ? 0.25f * fold : 0f).WithAlpha(al));
            };
            var wet = HyHoney.WithAlpha(al);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n, w = (i + n - 1) % n;
                V2 d0 = V2.FromAngle(i * MathX.Tau / n), d1 = V2.FromAngle(j * MathX.Tau / n);
                float h0 = tall(i), h1 = tall(j);
                Vector3 f0 = Orb3(c + d0 * r, 0.5f), f1 = Orb3(c + d1 * r, 0.5f), m0 = Orb3(c + d0 * (r + h0 * l0 * 0.35f), h0 * 0.55f), m1 = Orb3(c + d1 * (r + h1 * l0 * 0.35f), h1 * 0.55f),
                    t0 = Orb3(c + d0 * (r + h0 * l0 * 1.1f), h0), t1 = Orb3(c + d1 * (r + h1 * l0 * 1.1f), h1);
                EfSliceAt(OrbXY((f0 + f1) * 0.5f));
                EfQuadCam(EfCam(f0), EfCam(f1), EfCam(m1), EfCam(m0), ink(i, 0f), ink(j, 0f), ink(j, 0.5f), ink(i, 0.5f));
                EfQuadCam(EfCam(m0), EfCam(m1), EfCam(t1), EfCam(t0), ink(i, 0.5f), ink(j, 0.5f), ink(j, 1f), ink(i, 1f));
                if (h0 < tall(w) || h0 <= h1 || h0 <= R * 0.12f)
                    continue;
                Vector3 o = new Vector3(d0.X, d0.Y, 1.5f - 1.6f * k).normalized, tip = t0 + o * (h0 * (0.25f + 0.5f * k));
                EfStick(t0 - o * (h0 * 0.28f), t0 + o * (h0 * 0.1f), R * 0.1f * thin, R * 0.05f * thin, wet, wet);
                EfStick(t0, tip, R * 0.075f * thin, R * 0.036f, wet, wet);
                tip += o * (h0 * 0.35f * k);
                EfBall(OrbXY(tip), tip.z, R * 0.05f, HyHoney, 10);
                EfBall(OrbXY(tip) - new V2(R * 0.012f, 0f), tip.z + R * 0.018f, R * 0.018f, HyLight, 7);
            }
        }

        /// Drops thrown out of `at`, `age` s ago: up and out, falling, each leaving a stain where it lands.
        void HySpray(Vector3 at, float wide, float up, float age, int n, int seed, V2 way, float size)
        {
            const float g = 520f;
            if (!fxOn || age < 0f || age > 2f)
                return;
            for (int i = 0; i < n; i++)
            {
                float vz = up * (0.35f + 0.75f * OrbRnd(i + seed + 57)), s = size * (1.6f + 3f * OrbRnd(i + seed + 83));
                V2 d = V2.FromAngle(OrbRnd(i + seed) * MathX.Tau) * (wide * (0.25f + 0.85f * OrbRnd(i + seed + 31))) + way * (0.5f + 0.7f * OrbRnd(i + seed + 11));
                float land = (vz + Mathf.Sqrt(vz * vz + 2f * g * Mathf.Max(0f, at.z))) / g;
                if (age < land)
                {
                    Vector3 p = at + HyV(d, vz - 0.5f * g * age) * age, tail = HyV(d, vz - g * age) * 0.034f, hi = new Vector3(-0.3f * s, 0f, 0.5f * s);
                    if (tail.magnitude > s * 4f)
                        tail = tail.normalized * (s * 4f);
                    EfStick(p, p - tail, s * 1.7f, s * 0.4f, HyHoney, HyDeep);
                    if (s > 1.9f)
                        EfBall(OrbXY(p), p.z, s * 0.95f, HyHoney, 7);
                    EfStick(p + hi, p + hi - tail * 0.3f, s * 0.55f, 0.3f, HyLight, HyLight);
                    continue;
                }
                float k = age - land;
                V2 f = OrbXY(at) + d * land;
                if (k < 0.14f)
                {
                    float u = k / 0.14f;
                    for (int j = -1; j <= 1; j += 2)
                        EfStick(Orb3(f, 1f), Orb3(f + new V2(j * 2.5f * s * u, 0f), 4f * s * u * (1.6f - u)), s * 0.8f * (1f - u), 0.3f, HyHoney, HyHoney);
                }
                float left = Mathf.Clamp01(1.3f - k * 1.1f);
                if (left > 0.02f)
                    hyStains.Add(new Vector4(f.X, f.Y, s * 1.5f, left));
            }
        }

        /// What this effect's drops have left, all at once, on the floor.
        void HyFloor(V2 c)
        {
            if (hyStains.Count == 0)
                return;
            EfBegin(c);
            EfDown();
            foreach (var q in hyStains)
            {
                var at = new V2(q.x, q.y);
                Ellipse(at, q.z * 1.25f, q.z * 0.95f, q.x, HyDeep.Mix(HyHoney, 0.35f * q.w).WithAlpha(0.85f * q.w), 10);
                Circle(at + new V2(q.z * 1.6f * Mathf.Cos(q.x * 3f), q.z * 1.3f * Mathf.Sin(q.x * 3f)), q.z * 0.35f, HyDeep.Mix(HyHoney, 0.35f).WithAlpha(0.8f * q.w), 6);
            }
            EfUp();
            EfEnd();
            hyStains.Clear();
        }

        /// Comb pressed into the floor by a blow: cells of light running out from its middle, honey left in some.
        void HyComb(V2 c, float R, float age)
        {
            float f = 1f - OrbLin(age, 0.35f, 0.85f);
            if (f <= 0f)
                return;
            const float cell = 15f;
            EfBegin(c);
            EfDown();
            for (int q = -5; q <= 5; q++)
                for (int r = -5; r <= 5; r++)
                {
                    V2 o = new V2(cell * 1.5f * q, cell * 1.732f * (r + q * 0.5f));
                    float d = o.Length;
                    if (d > R)
                        continue;
                    float from = 0.16f * d / R, on = OrbLin(age, from, from + 0.07f), hot = Mathf.Exp(-Mathf.Max(0f, age - from) * 6f);
                    if (on <= 0f)
                        continue;
                    if (OrbRnd(q * 13 + r * 7 + 90) > 0.45f)
                        Polygon(c + o, cell * 0.86f * on, 6, 0f, HyDeep.Mix(HyHoney, 0.45f + 0.5f * hot).WithAlpha(0.6f * f));
                    HexOutline(c + o, cell * 0.94f * on, 1.6f + 1.8f * hot, HyHoney.Mix(HyLight, 0.35f + 0.6f * hot).WithAlpha((0.5f + 0.5f * hot) * f * (1f - 0.5f * d / R)));
                }
            EfUp();
            EfEnd();
        }
    }
}
