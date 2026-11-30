using UnityEngine;

namespace Arena
{
    /// First person's awareness (FirstPerson.cs): you can't see behind you, so what's there is marked round the crosshair.
    ///   threats  a red chevron on a ring round the middle of the screen for each enemy within FpvThreatRange you can't see
    ///            (behind you, or off a side), pointing its way, brighter and bigger the nearer it is (gold for an elite or a
    ///            boss, seen further off); a small orange one for an enemy shot coming at you from out of view
    ///   hits     when you're hurt, a red arc on the same ring toward where it came from (the enemy shot that just ended on
    ///            you, else the nearest enemy), fading over FpvHitLife
    ///   Drawn in screen pixels after the weapon (FpvEndWorld); purely local.
    public partial class ArenaApp
    {
        const float FpvThreatRange = 320f, FpvBossRange = 700f, FpvShotRange = 220f, FpvHitLife = 1.1f;

        struct FpvHit { public float Angle, Age; }
        readonly FpvHit[] fpvHits = new FpvHit[6];
        int fpvHitN;
        V2 fpvFoeShotFrom;
        float fpvFoeShotAt = -1f;

        /// ShotsGone (Juice.cs): an enemy shot ended; on you, it remembers the way it came from for FpvHurt.
        void FpvFoeShotGone(V2 pos, V2 vel, float radius, byte kind)
        {
            var me = game.Me;
            if (!fpvOn || me == null || !Defs.IsEnemyShot(kind) || (pos - me.Disp).Length > radius + me.Def.BodyR + 24f)
                return;
            fpvFoeShotFrom = vel.Length > 1f ? me.Disp - vel.Normalized() * 100f : pos;
            fpvFoeShotAt = Time.time;
        }

        /// JuiceMe (Juice.cs): you were hurt; mark the way it came from.
        void FpvHurt(Player me)
        {
            if (!fpvOn)
                return;
            V2 from;
            if (Time.time - fpvFoeShotAt < 0.15f)
                from = fpvFoeShotFrom;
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
            if (fpvHitN == fpvHits.Length)
            {
                for (int i = 1; i < fpvHitN; i++)
                    fpvHits[i - 1] = fpvHits[i];
                fpvHitN--;
            }
            fpvHits[fpvHitN++] = new FpvHit { Angle = (from - me.Disp).Angle, Age = 0f };
        }

        /// FpvEndWorld: the chevrons and the hit arcs, in screen pixels (y up).
        void FpvDrawThreats()
        {
            var me = game.Me;
            if (me == null)
                return;
            float u = UnityEngine.Screen.height / 720f, ring = 230f * u;
            float dt = Mathf.Min(0.1f, Time.deltaTime);
            // Where hits came from.
            int keep = 0;
            for (int i = 0; i < fpvHitN; i++)
            {
                var h = fpvHits[i];
                h.Age += dt;
                if (h.Age >= FpvHitLife)
                    continue;
                fpvHits[keep++] = h;
                float a = 1f - h.Age / FpvHitLife;
                float w = 16f * u * (0.7f + 0.3f * a);
                FpvRingArc(h.Angle - fpvYaw, ring, 0.38f, w + 6f * u, new Color(0f, 0f, 0f, 0.45f * a));
                FpvRingArc(h.Angle - fpvYaw, ring, 0.34f, w, new Color(1f, 0.15f, 0.12f, 0.9f * a));
                FpvRingArc(h.Angle - fpvYaw, ring + w * 0.2f, 0.2f, w * 0.3f, new Color(1f, 0.7f, 0.6f, 0.8f * a * a));
            }
            fpvHitN = keep;
            // Enemies you can't see.
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 9f);
            foreach (var e in game.Enemies.Values)
            {
                bool big = e.Def.IsBoss || e.Def.Mini || e.Elite;
                float d = (e.Disp - me.Disp).Length, range = big ? FpvBossRange : FpvThreatRange;
                if (d > range || game.IsSpawning(e) || e.Hp <= 0f || FpvOnScreen(e.Disp, e.Radius))
                    continue;
                float near = 1f - d / range;
                var col = big ? new Color(1f, 0.78f, 0.3f, 1f) : new Color(1f, 0.25f, 0.22f, 1f);
                col.a = (0.25f + 0.75f * near) * (d < 110f ? pulse : 1f);
                FpvChevron((e.Disp - me.Disp).Angle - fpvYaw, ring + 16f * u, (8f + 9f * near) * u * (big ? 1.3f : 1f), col);
            }
            // Teammates you can't see: a bigger chevron further out in their role's colour (red and pulsing when downed); their
            // names on the HUD (FpvDrawMateNames).
            float downPulse = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 8f);
            foreach (var p in game.Players.Values)
            {
                if (p.Id == game.MyId || FpvOnScreen(p.Disp, p.Def.BodyR))
                    continue;
                var col = p.Downed ? new Color(1f, 0.3f, 0.3f, downPulse) : p.Def.Color.ToColor();
                FpvChevron((p.Disp - me.Disp).Angle - fpvYaw, ring + FpvMateRing * u, 13f * u, col);
            }
            // Enemy shots coming at you from out of view.
            foreach (var b in game.Bullets.Values)
            {
                if (!Defs.IsEnemyShot(b.Kind))
                    continue;
                V2 to = me.Disp - b.Pos;
                float d = to.Length;
                if (d > FpvShotRange || (b.Vel.X * to.X + b.Vel.Y * to.Y) <= 0f || FpvOnScreen(b.Pos, b.Radius))
                    continue;
                float near = 1f - d / FpvShotRange;
                FpvChevron((b.Pos - me.Disp).Angle - fpvYaw, ring - 14f * u, (5f + 4f * near) * u, new Color(1f, 0.6f, 0.2f, 0.3f + 0.6f * near));
            }
        }

        const float FpvMateRing = 44f;  // (screen pixels at 720 high) the teammates' chevrons, past the enemies'

        /// DrawHud (ViewHud): each out-of-view teammate's name (and DOWNED) just past their chevron on the ring.
        void FpvDrawMateNames()
        {
            var me = game.Me;
            if (!fpvOn || !pvCamReady || me == null)
                return;
            float u = UnityEngine.Screen.height / 720f, ring = 230f * u;
            foreach (var p in game.Players.Values)
            {
                if (p.Id == game.MyId || FpvOnScreen(p.Disp, p.Def.BodyR))
                    continue;
                float rel = (p.Disp - me.Disp).Angle - fpvYaw;
                V2 g = FpvRingAt(rel, ring + (FpvMateRing + 30f) * u);
                float x = (g.X - offX) / scale, y = (UnityEngine.Screen.height - g.Y - offY) / scale;
                string name = p.Downed ? p.Name + " · DOWNED" : p.Name;
                var col = p.Downed ? new Color(1f, 0.55f, 0.55f, 1f) : p.Def.Color.ToColor();
                Ui.Label(new Rect(x - 90f, y - 9f, 180f, 18f), name, 11, col, TextAnchor.MiddleCenter, true);
            }
        }

        /// Is this arena point (a body of radius r, at about chest height) on the screen in front of you?
        bool FpvOnScreen(V2 p, float r)
        {
            var c = PvToCam(p.X, p.Y, 14f);
            if (c.z < PvNear + r)
                return false;
            float m = 0.92f;
            return Mathf.Abs(c.x / c.z * pvFocal) < pvCx * m && Mathf.Abs(c.y / c.z * pvFocal) < pvCy * m;
        }

        /// A point on the screen ring `rel` radians round from straight ahead (positive: to your right).
        V2 FpvRingAt(float rel, float radius) => new V2(pvCx + Mathf.Sin(rel) * radius, pvCy + Mathf.Cos(rel) * radius);

        /// A chevron on the ring pointing outward toward `rel`, a soft glow under it.
        void FpvChevron(float rel, float radius, float size, Color col)
        {
            V2 at = FpvRingAt(rel, radius), o = new V2(Mathf.Sin(rel), Mathf.Cos(rel)), s = new V2(o.Y, -o.X);
            V2 tip = at + o * size, back = at - o * size * 0.25f;
            V2 l = at - o * size * 0.6f + s * size, rr = at - o * size * 0.6f - s * size;
            var ink = new Color(0f, 0f, 0f, col.a * 0.55f);  // a dark edge, so it reads over a bright floor
            float e = 2.5f * UnityEngine.Screen.height / 720f;
            FpvScreenTri(tip + o * e, l + (s - o) * e, back - o * e, ink);
            FpvScreenTri(tip + o * e, back - o * e, rr - (s + o) * e, ink);
            FpvScreenTri(tip, l, back, col);
            FpvScreenTri(tip, back, rr, col);
        }

        /// An arc of the ring `half` radians each side of `rel`, `w` thick, fading at its ends.
        void FpvRingArc(float rel, float radius, float half, float w, Color col)
        {
            const int n = 12;
            for (int i = 0; i < n; i++)
            {
                float a0 = rel - half + 2f * half * i / n, a1 = rel - half + 2f * half * (i + 1) / n;
                float f0 = Mathf.Sin(Mathf.PI * i / n), f1 = Mathf.Sin(Mathf.PI * (i + 1) / n);
                Color c0 = new Color(col.r, col.g, col.b, col.a * f0), c1 = new Color(col.r, col.g, col.b, col.a * f1);
                V2 i0 = FpvRingAt(a0, radius - w * 0.5f), o0 = FpvRingAt(a0, radius + w * 0.5f);
                V2 i1 = FpvRingAt(a1, radius - w * 0.5f), o1 = FpvRingAt(a1, radius + w * 0.5f);
                GL.Color(c0); GL.Vertex(new Vector3(i0.X, i0.Y, 0f)); GL.Color(c0); GL.Vertex(new Vector3(o0.X, o0.Y, 0f)); GL.Color(c1); GL.Vertex(new Vector3(o1.X, o1.Y, 0f));
                GL.Color(c0); GL.Vertex(new Vector3(i0.X, i0.Y, 0f)); GL.Color(c1); GL.Vertex(new Vector3(o1.X, o1.Y, 0f)); GL.Color(c1); GL.Vertex(new Vector3(i1.X, i1.Y, 0f));
            }
        }

        static void FpvScreenTri(V2 a, V2 b, V2 c, Color col)
        {
            GL.Color(col); GL.Vertex(new Vector3(a.X, a.Y, 0f));
            GL.Color(col); GL.Vertex(new Vector3(b.X, b.Y, 0f));
            GL.Color(col); GL.Vertex(new Vector3(c.X, c.Y, 0f));
        }
    }
}
