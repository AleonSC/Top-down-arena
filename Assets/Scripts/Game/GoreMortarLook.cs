using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Gore Mortar's blood on the floor (WeaponId.GoreMortar; its shells, its moves and the Red Leap are Views/Models/GoreMoves.cs): drops fall from the hand
    /// as you walk and stain the floor or ripple a wet pool, and the pool its first shell leaves (DrawBloodZone) wobbles while it's wet (healing motes rise
    /// off it), with a rim that closes over the first second, then congeals: a brown crust creeps in from the edge and cracks.
    /// The pool is replicated (its zone's age); the drops and stains are this screen's own.
    public partial class ArenaApp
    {
        struct ClotDrop { public V2 Pos, Vel; public float Z, Vz, R; }
        struct ClotStain { public V2 Pos, S1, S2; public float Born, R, Sx, Rot, S1r, S2r; }
        struct ClotRipple { public V2 Pos; public float Born, R; }

        readonly List<ClotDrop> clotDrops = new List<ClotDrop>();
        readonly List<ClotStain> clotStains = new List<ClotStain>();
        readonly List<ClotRipple> clotRipples = new List<ClotRipple>();
        readonly Dictionary<int, V2> clotHandAt = new Dictionary<int, V2>();
        readonly Dictionary<int, float> clotWalked = new Dictionary<int, float>();
        float clotAt = -1f;
        int clotSeed;
        const float ClotHandZ = 14f, ClotGravity = 1150f, ClotStainLife = 8f;
        const int ClotDropMax = 800, ClotStainMax = 600;

        static readonly Rgba ClotDrip = new Rgba(0.77f, 0.07f, 0.18f), ClotStainFresh = new Rgba(0.63f, 0.06f, 0.16f), ClotStainDry = new Rgba(0.35f, 0.05f, 0.07f);
        static readonly Rgba PoolHi = new Rgba(0.63f, 0.07f, 0.16f), PoolBody = new Rgba(0.42f, 0.03f, 0.09f), PoolRim = new Rgba(0.23f, 0.01f, 0.05f);
        static readonly Rgba CrustHi = new Rgba(0.35f, 0.13f, 0.09f), CrustBody = new Rgba(0.29f, 0.1f, 0.06f), CrustDark = new Rgba(0.15f, 0.05f, 0.03f);

        float ClotRoll() => SprayHash(++clotSeed * 0.613f + 0.29f);  // the look's own dice (deterministic, so previews repeat)
        static float ClotEase(float x) => 1f - (1f - x) * (1f - x) * (1f - x);
        static float ClotBack(float x) { x -= 1f; return 1f + 2.9f * x * x * x + 1.9f * x * x; }

        static V2 ClotHand(Player p)
        {
            V2 a = V2.FromAngle(p.Aim);
            return p.Disp + a * (p.Def.BodyR + 8f) + a.Orthogonal() * 6f;
        }

        void AddClotDrop(V2 at, float z, V2 vel, float vz, float r)
        {
            clotDrops.Add(new ClotDrop { Pos = at, Z = z, Vel = vel, Vz = vz, R = r });
            if (clotDrops.Count > ClotDropMax)
                clotDrops.RemoveAt(0);
        }

        /// Is this spot in a Gore Mortar pool that's still wet?
        bool InWetClotPool(V2 at)
        {
            foreach (var z in game.Zones.Values)
                if (z.Kind == ZoneKind.BloodPool && z.Duration - z.T < Game.PoolCongeal && at.DistanceTo(z.Pos) < z.Radius * 0.9f)
                    return true;
            return false;
        }

        /// Once a frame (from the floor pass): drips from every Gore Mortar's hand, then the drops falling and staining.
        void StepClots(float t)
        {
            if (game == null)
                return;
            float dt = clotAt < 0f || t < clotAt ? 0f : Mathf.Min(0.05f, t - clotAt);
            clotAt = t;
            foreach (var p in game.Players.Values)
            {
                if (p.Weapon.Id != WeaponId.GoreMortar || p.Downed)
                {
                    clotHandAt.Remove(p.Id);
                    continue;
                }
                V2 hand = ClotHand(p), was;
                float moved = clotHandAt.TryGetValue(p.Id, out was) ? Mathf.Min(40f, hand.DistanceTo(was)) : 0f;
                clotHandAt[p.Id] = hand;
                if (dt <= 0f)
                    continue;
                float walked;
                clotWalked.TryGetValue(p.Id, out walked);
                walked += moved;
                const float every = 70f;  // a drop every so far you walk
                V2 drift = moved > 0f ? (hand - was) / dt * 0.5f : V2.Zero;
                while (walked > every)
                {
                    walked -= every;
                    AddClotDrop(hand + new V2(ClotRoll() * 6f - 3f, ClotRoll() * 6f - 3f), ClotHandZ, drift + new V2(ClotRoll() * 28f - 14f, ClotRoll() * 28f - 14f), ClotRoll() * 50f - 20f, 1.6f + ClotRoll() * 0.9f);
                }
                clotWalked[p.Id] = walked;
            }
            if (dt <= 0f)
                return;
            // The drops fall; where they land they stain, or ripple a wet pool.
            float drag = Mathf.Exp(-1.2f * dt);
            for (int i = clotDrops.Count - 1; i >= 0; i--)
            {
                var d = clotDrops[i];
                d.Vz -= ClotGravity * dt;
                d.Z += d.Vz * dt;
                d.Pos = d.Pos + d.Vel * dt;
                d.Vel = d.Vel * drag;
                if (d.Z > 0f)
                {
                    clotDrops[i] = d;
                    continue;
                }
                clotDrops.RemoveAt(i);
                if (InWetClotPool(d.Pos))
                {
                    clotRipples.Add(new ClotRipple { Pos = d.Pos, Born = t, R = d.R });
                    continue;
                }
                float rot = d.Vel.IsZero ? ClotRoll() * MathX.Tau : d.Vel.Angle;
                V2 a1 = V2.FromAngle(rot + ClotRoll() * 1.2f - 0.6f), a2 = V2.FromAngle(rot + ClotRoll() * 1.2f - 0.6f);
                clotStains.Add(new ClotStain
                {
                    Pos = d.Pos, Born = t, R = d.R * (1.1f + ClotRoll() * 0.5f), Rot = rot, Sx = 1f + Mathf.Min(1f, d.Vel.Length / 300f),
                    S1 = a1 * d.R * (1.6f + ClotRoll() * 1.2f), S1r = d.R * (0.25f + ClotRoll() * 0.2f),
                    S2 = d.R > 3f ? a2 * d.R * (1.6f + ClotRoll() * 1.2f) : V2.Zero, S2r = d.R > 3f ? d.R * (0.25f + ClotRoll() * 0.2f) : 0f,
                });
                if (d.R > 3.2f)
                    clotRipples.Add(new ClotRipple { Pos = d.Pos, Born = t, R = -d.R });  // a splat on dry floor
            }
            if (clotStains.Count > ClotStainMax)
                clotStains.RemoveRange(0, clotStains.Count - ClotStainMax);
        }

        /// World, on the floor under the zones (WorldRenderer.cs): steps the drops, then the stains and ripples they left.
        void DrawClotStains(float t)
        {
            StepClots(t);
            for (int i = clotStains.Count - 1; i >= 0; i--)
            {
                var s = clotStains[i];
                float age = t - s.Born;
                if (age > ClotStainLife || age < -1f)
                {
                    clotStains.RemoveAt(i);
                    continue;
                }
                float fresh = MathX.Clamp01(1f - age / 2.2f), fade = MathX.Clamp01(1f - age / ClotStainLife);
                var col = ClotStainDry.Mix(ClotStainFresh, fresh).WithAlpha(0.85f * fade);
                Ellipse(s.Pos, s.R * s.Sx, s.R, s.Rot, col, 10);
                Circle(s.Pos + s.S1, s.S1r, col, 6);
                if (s.S2r > 0f)
                    Circle(s.Pos + s.S2, s.S2r, col, 6);
            }
            for (int i = clotRipples.Count - 1; i >= 0; i--)
            {
                var r = clotRipples[i];
                float f = (t - r.Born) / 0.45f;
                if (f > 1f || f < 0f)
                {
                    clotRipples.RemoveAt(i);
                    continue;
                }
                bool dry = r.R < 0f;
                float rr = Mathf.Abs(r.R);
                Arc(r.Pos, rr * (1f + 3f * f), 1.3f, (dry ? ClotDrip : new Rgba(1f, 0.59f, 0.65f)).WithAlpha((dry ? 0.5f : 0.55f) * (1f - f)), 14);
            }
        }

        /// World, over the enemies (WorldRenderer.cs): every drop still in the air, over its shadow.
        void DrawClotAir(float t)
        {
            if (clotDrops.Count == 0)
                return;
            foreach (var d in clotDrops)
                Circle(d.Pos, d.R * 0.8f, new Rgba(0f, 0f, 0f, Mathf.Clamp(0.35f - d.Z / 400f, 0.05f, 0.35f)), 6);
            foreach (var d in clotDrops)
            {
                float len = Mathf.Clamp(-d.Vz / 160f, 0f, 3f) * d.R;  // stretched by its fall
                V2 at = d.Pos + new V2(0f, -d.Z - len * 0.5f);
                Ellipse(at, d.R, d.R + len * 0.5f, 0f, ClotDrip, 8);
                Circle(at + new V2(-d.R * 0.3f, -d.R * 0.3f), d.R * 0.3f, new Rgba(1f, 0.78f, 0.82f, 0.6f), 5);
            }
        }

        // --- The pool (ZoneKind.BloodPool) ------------------------------------------------------------------------

        static float PoolHash(int id, int i) => SprayHash(id * 13.17f + i * 1.731f + 0.5f);

        /// The pool's ragged edge at angle `a` (1 = its radius).
        static float PoolEdge(int id, float a, bool wet, float t)
        {
            float s = PoolHash(id, 0) * 90f;
            float r = 1f + 0.06f * Mathf.Sin(3f * a + s) + 0.045f * Mathf.Sin(5f * a + s * 1.7f) + 0.03f * Mathf.Sin(8f * a + s * 2.3f) + 0.018f * Mathf.Sin(13f * a + s * 3.1f);
            if (wet)
                r += 0.012f * Mathf.Sin(a * 6f + t * 3f + s);
            return r;
        }

        void PoolFan(V2 c, float r, int id, bool wet, float t, Rgba col)
        {
            SetColor(col);
            const int n = 48;
            V2 prev = V2.Zero;
            for (int i = 0; i <= n; i++)
            {
                float a = MathX.Tau * i / n;
                V2 next = c + V2.FromAngle(a) * (r * PoolEdge(id, a, wet, t));
                if (i > 0)
                    Tri(c, prev, next);
                prev = next;
            }
        }

        void PoolOutline(V2 c, float r, int id, bool wet, float t, float width, Rgba col)
        {
            const int n = 48;
            V2 prev = V2.Zero;
            for (int i = 0; i <= n; i++)
            {
                float a = MathX.Tau * i / n;
                V2 next = c + V2.FromAngle(a) * (r * PoolEdge(id, a, wet, t));
                if (i > 0)
                    Line(prev, next, width, col);
                prev = next;
            }
        }

        /// The Gore Mortar's pool: it splashes out past its size and settles, wobbling while wet, with a rim arc that
        /// closes over the first second; then it congeals with a thump: a brown crust creeps in from the edge and cracks.
        void DrawBloodZone(Zone z, Rgba c, float t)
        {
            float age = z.Duration - z.T;
            bool wet = age < Game.PoolCongeal;
            float spread = ClotBack(MathX.Clamp01(age / 0.42f)), end = MathX.Clamp01(z.T / 0.7f);
            float thump = age > Game.PoolCongeal && age < Game.PoolCongeal + 0.22f ? 1f - 0.05f * Mathf.Sin(MathX.Pi * (age - Game.PoolCongeal) / 0.22f) : 1f;
            float R = z.Radius * spread * (0.86f + 0.14f * end) * thump;
            float ck = MathX.Clamp01((age - Game.PoolCongeal) / 0.38f), crust = ClotEase(ck);
            V2 p = z.Pos, lit = new V2(-0.25f, -0.3f);
            // The crust first, under the wet middle that shrinks as it sets.
            if (ck > 0f)
            {
                PoolFan(p, R, z.Id, false, t, CrustDark.WithAlpha(0.55f * end));
                PoolFan(p + lit * (R * 0.2f), R * 0.86f, z.Id, false, t, CrustBody.WithAlpha(0.35f * end));
                PoolFan(p + lit * (R * 0.4f), R * 0.45f, z.Id, false, t, CrustHi.WithAlpha(0.25f * end));
            }
            float w = 1f - 0.97f * crust;
            if (w > 0.03f)
            {
                PoolFan(p, R * w, z.Id, wet, t, PoolRim.WithAlpha(0.42f * end));
                PoolFan(p + lit * (R * w * 0.15f), R * w * 0.9f, z.Id, wet, t, PoolBody.WithAlpha(0.25f * end));
                PoolFan(p + lit * (R * w * 0.35f), R * w * 0.55f, z.Id, wet, t, PoolHi.WithAlpha(0.14f * end));
                PoolFan(p + lit * (R * w * 0.5f), R * w * 0.28f, z.Id, wet, t, PoolHi.Mix(new Rgba(0.85f, 0.25f, 0.33f), 0.5f).WithAlpha(0.12f * end));
            }
            if (ck > 0f)  // the cracks, running out from the middle as it sets
            {
                var dark = new Rgba(0.06f, 0.01f, 0.01f, 0.45f * end);
                var edge = new Rgba(0.75f, 0.43f, 0.31f, 0.28f * end);
                for (int i = 0; i < 8; i++)
                {
                    float a = i / 8f * MathX.Tau + PoolHash(z.Id, 10 + i) * 0.6f - 0.3f, r = 0.12f + PoolHash(z.Id, 20 + i) * 0.18f;
                    int segsN = 4 + (int)(PoolHash(z.Id, 30 + i) * 3f);
                    float upto = ck * segsN;
                    V2 prev = p + V2.FromAngle(a) * (r * R);
                    for (int k = 0; k < segsN && k < upto; k++)
                    {
                        float a2 = a + PoolHash(z.Id, 40 + i * 8 + k) * 0.7f - 0.35f, r2 = Mathf.Min(0.97f, r + 0.1f + PoolHash(z.Id, 100 + i * 8 + k) * 0.08f);
                        V2 next = p + V2.FromAngle(a2) * (r2 * R);
                        float f = Mathf.Min(1f, upto - k);
                        V2 tip = V2.Lerp(prev, next, f);
                        Line(prev, tip, 2.6f, dark);
                        Line(prev + new V2(0.8f, 0.8f), tip + new V2(0.8f, 0.8f), 1f, edge);
                        prev = next;
                        a = a2;
                        r = r2;
                    }
                }
            }
            if (ck < 1f)  // still wet: a shine that drifts, and the splash's ripples
            {
                float wetA = (1f - ck) * end;
                V2 glint = p + new V2(-R * (0.32f + 0.04f * Mathf.Sin(t * 0.9f + z.Id)), -R * (0.36f + 0.03f * Mathf.Cos(t * 0.7f)));
                Ellipse(glint, R * 0.3f, R * 0.12f, -0.6f, new Rgba(1f, 0.75f, 0.78f, 0.16f * wetA), 14);
                Ellipse(glint + new V2(6f, 3f), 5f, 2.2f, -0.6f, new Rgba(1f, 0.9f, 0.92f, 0.5f * wetA), 8);
                for (int k = 0; k < 2; k++)
                {
                    float f = MathX.Clamp01((age - k * 0.16f) / 0.7f);
                    if (f > 0f && f < 1f)
                        Arc(p, f * R * 0.9f, 3f * (1f - f) + 1f, new Rgba(1f, 0.47f, 0.55f, 0.4f * (1f - f) * wetA), 40);
                }
            }
            for (int k = 0; k < 7; k++)  // it heals whoever stands in it: pale motes rising off it
            {
                float ph = (t * 0.55f + k / 7f + PoolHash(z.Id, 200 + k)) % 1f;
                V2 at = p + V2.FromAngle(PoolHash(z.Id, 210 + k) * MathX.Tau) * (R * (0.15f + 0.6f * PoolHash(z.Id, 220 + k))) + new V2(0f, -26f * ph);
                Circle(at, 1.6f + 1.2f * (1f - ph), new Rgba(1f, 0.72f, 0.76f, 0.55f * Mathf.Sin(ph * MathX.Pi) * end), 6);
            }
            PoolOutline(p, R, z.Id, wet, t, 4f, (ck > 0f ? new Rgba(0.42f, 0.13f, 0.09f) : new Rgba(0.62f, 0.05f, 0.14f)).WithAlpha(0.95f * end));
            if (wet && age > 0.15f)  // the rim arc: when it closes, the pool sets
            {
                float f = MathX.Clamp01((age - 0.15f) / (Game.PoolCongeal - 0.15f));
                IndClock(p, R * 1.07f, 2f, new Rgba(1f, 0.59f, 0.63f, 0.25f + 0.35f * f), f, 48);
            }
        }
    }
}
