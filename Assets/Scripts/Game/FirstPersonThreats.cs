using UnityEngine;

namespace Arena
{
    /// First person's awareness (FirstPerson.cs): you can't see behind you, so what's there is marked round the crosshair.
    ///   threats  a red chevron on a ring round the middle of the screen for each enemy within FpThreatRange you can't see
    ///            (behind you, or off a side), pointing its way, brighter and bigger the nearer it is (gold for an elite or a
    ///            boss, seen further off); a small orange one for an enemy shot coming at you from out of view
    ///   hits     when you're hurt, a red arc on the same ring toward where it came from (the enemy shot that just ended on
    ///            you, else the nearest enemy), fading over FpHitLife
    ///   Drawn in screen pixels after the weapon (FpEndWorld); purely local.
    public partial class ArenaApp
    {
        const float FpThreatRange = 320f, FpBossRange = 700f, FpShotRange = 220f, FpHitLife = 1.1f;

        struct FpHit { public float Angle, Age; }
        readonly FpHit[] fpHits = new FpHit[6];
        int fpHitN;
        V2 fpFoeShotFrom;
        float fpFoeShotAt = -1f;

        /// ShotsGone (Juice.cs): an enemy shot ended; on you, it remembers the way it came from for FpHurt.
        void FpFoeShotGone(V2 pos, V2 vel, float radius, byte kind)
        {
            var me = game.Me;
            if (!fpView || me == null || !Defs.IsEnemyShot(kind) || (pos - me.Disp).Length > radius + me.Def.BodyR + 24f)
                return;
            fpFoeShotFrom = vel.Length > 1f ? me.Disp - vel.Normalized() * 100f : pos;
            fpFoeShotAt = Time.time;
        }

        /// JuiceMe (Juice.cs): you were hurt; mark the way it came from.
        void FpHurt(Player me)
        {
            if (!fpView)
                return;
            V2 from;
            if (Time.time - fpFoeShotAt < 0.15f)
                from = fpFoeShotFrom;
            else
            {
                Enemy near = null;
                float best = 200f;
                foreach (var e in game.Enemies.Values)
                {
                    float d = (e.Disp - me.Disp).Length - e.Radius;
                    if (d < best)
                    {
                        best = d;
                        near = e;
                    }
                }
                if (near == null)
                    return;  // (no source nearby: a zone or a hazard; the red corners say enough)
                from = near.Disp;
            }
            if (fpHitN == fpHits.Length)
            {
                for (int i = 1; i < fpHitN; i++)
                    fpHits[i - 1] = fpHits[i];
                fpHitN--;
            }
            fpHits[fpHitN++] = new FpHit { Angle = (from - me.Disp).Angle, Age = 0f };
        }

        /// FpEndWorld: the chevrons and the hit arcs, in screen pixels (y up).
        void FpDrawThreats()
        {
            var me = game.Me;
            if (me == null)
                return;
            float u = UnityEngine.Screen.height / 720f, ring = 230f * u;
            float dt = Mathf.Min(0.1f, Time.deltaTime);
            // Where hits came from.
            int keep = 0;
            for (int i = 0; i < fpHitN; i++)
            {
                var h = fpHits[i];
                h.Age += dt;
                if (h.Age >= FpHitLife)
                    continue;
                fpHits[keep++] = h;
                float a = 1f - h.Age / FpHitLife;
                float w = 16f * u * (0.7f + 0.3f * a);
                FpRingArc(h.Angle - fpYaw, ring, 0.38f, w + 6f * u, new Color(0f, 0f, 0f, 0.45f * a));
                FpRingArc(h.Angle - fpYaw, ring, 0.34f, w, new Color(1f, 0.15f, 0.12f, 0.9f * a));
                FpRingArc(h.Angle - fpYaw, ring + w * 0.2f, 0.2f, w * 0.3f, new Color(1f, 0.7f, 0.6f, 0.8f * a * a));
            }
            fpHitN = keep;
            // Enemies you can't see.
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 9f);
            foreach (var e in game.Enemies.Values)
            {
                bool big = e.Def.IsBoss || e.Def.Mini || e.Elite;
                float d = (e.Disp - me.Disp).Length, range = big ? FpBossRange : FpThreatRange;
                if (d > range || game.IsSpawning(e) || e.Hp <= 0f || FpOnScreen(e.Disp, e.Radius))
                    continue;
                float near = 1f - d / range;
                var col = big ? new Color(1f, 0.78f, 0.3f, 1f) : new Color(1f, 0.25f, 0.22f, 1f);
                col.a = (0.25f + 0.75f * near) * (d < 110f ? pulse : 1f);
                FpChevron((e.Disp - me.Disp).Angle - fpYaw, ring + 16f * u, (8f + 9f * near) * u * (big ? 1.3f : 1f), col);
            }
            // Enemy shots coming at you from out of view.
            foreach (var b in game.Bullets.Values)
            {
                if (!Defs.IsEnemyShot(b.Kind))
                    continue;
                V2 to = me.Disp - b.Pos;
                float d = to.Length;
                if (d > FpShotRange || (b.Vel.X * to.X + b.Vel.Y * to.Y) <= 0f || FpOnScreen(b.Pos, b.Radius))
                    continue;
                float near = 1f - d / FpShotRange;
                FpChevron((b.Pos - me.Disp).Angle - fpYaw, ring - 14f * u, (5f + 4f * near) * u, new Color(1f, 0.6f, 0.2f, 0.3f + 0.6f * near));
            }
        }

        /// Is this arena point (a body of radius r, at about chest height) on the screen in front of you?
        bool FpOnScreen(V2 p, float r)
        {
            var c = FpToCam(p.X, p.Y, 14f);
            if (c.z < FpNear + r)
                return false;
            float m = 0.92f;
            return Mathf.Abs(c.x / c.z * fpFocal) < fpCx * m && Mathf.Abs(c.y / c.z * fpFocal) < fpCy * m;
        }

        /// A point on the screen ring `rel` radians round from straight ahead (positive: to your right).
        V2 FpRingAt(float rel, float radius) => new V2(fpCx + Mathf.Sin(rel) * radius, fpCy + Mathf.Cos(rel) * radius);

        /// A chevron on the ring pointing outward toward `rel`, a soft glow under it.
        void FpChevron(float rel, float radius, float size, Color col)
        {
            V2 at = FpRingAt(rel, radius), o = new V2(Mathf.Sin(rel), Mathf.Cos(rel)), s = new V2(o.Y, -o.X);
            V2 tip = at + o * size, back = at - o * size * 0.25f;
            V2 l = at - o * size * 0.6f + s * size, rr = at - o * size * 0.6f - s * size;
            var ink = new Color(0f, 0f, 0f, col.a * 0.55f);  // a dark edge, so it reads over a bright floor
            float e = 2.5f * UnityEngine.Screen.height / 720f;
            FpScreenTri(tip + o * e, l + (s - o) * e, back - o * e, ink);
            FpScreenTri(tip + o * e, back - o * e, rr - (s + o) * e, ink);
            FpScreenTri(tip, l, back, col);
            FpScreenTri(tip, back, rr, col);
        }

        /// An arc of the ring `half` radians each side of `rel`, `w` thick, fading at its ends.
        void FpRingArc(float rel, float radius, float half, float w, Color col)
        {
            const int n = 12;
            for (int i = 0; i < n; i++)
            {
                float a0 = rel - half + 2f * half * i / n, a1 = rel - half + 2f * half * (i + 1) / n;
                float f0 = Mathf.Sin(Mathf.PI * i / n), f1 = Mathf.Sin(Mathf.PI * (i + 1) / n);
                Color c0 = new Color(col.r, col.g, col.b, col.a * f0), c1 = new Color(col.r, col.g, col.b, col.a * f1);
                V2 i0 = FpRingAt(a0, radius - w * 0.5f), o0 = FpRingAt(a0, radius + w * 0.5f);
                V2 i1 = FpRingAt(a1, radius - w * 0.5f), o1 = FpRingAt(a1, radius + w * 0.5f);
                GL.Color(c0); GL.Vertex(new Vector3(i0.X, i0.Y, 0f)); GL.Color(c0); GL.Vertex(new Vector3(o0.X, o0.Y, 0f)); GL.Color(c1); GL.Vertex(new Vector3(o1.X, o1.Y, 0f));
                GL.Color(c0); GL.Vertex(new Vector3(i0.X, i0.Y, 0f)); GL.Color(c1); GL.Vertex(new Vector3(o1.X, o1.Y, 0f)); GL.Color(c1); GL.Vertex(new Vector3(i1.X, i1.Y, 0f));
            }
        }

        static void FpScreenTri(V2 a, V2 b, V2 c, Color col)
        {
            GL.Color(col); GL.Vertex(new Vector3(a.X, a.Y, 0f));
            GL.Color(col); GL.Vertex(new Vector3(b.X, b.Y, 0f));
            GL.Color(col); GL.Vertex(new Vector3(c.X, c.Y, 0f));
        }
    }
}
