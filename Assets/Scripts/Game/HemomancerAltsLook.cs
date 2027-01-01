using UnityEngine;

namespace Arena
{
    /// The Hemomancer's late Alts (Core/HemomancerAlts.cs), drawn from FxKind.HemoAlt on every screen (DrawHemoAltFx, from WorldEffects.cs):
    ///   - Reel: a taut tendril from you to each held enemy, a speed streak where it was dragged, the tendril snapping home;
    ///     a heavy one strains it until it tears.
    ///   - Blood Bond: a braided vein from you to the ally, drops flowing down it into them, a ring on each of you with the time left.
    ///   - Snap: the beam tears in two and whips back, the target bursts, and the stolen blood flies home; the beam stays off
    ///     meanwhile (VeinSnapped, read by DrawVeinBeams).
    public partial class ArenaApp
    {
        static float HaSmooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }
        static float HaHash(float n) { float s = Mathf.Sin(n * 12.9898f) * 43758.5453f; return s - Mathf.Floor(s); }

        void DrawHemoAltFx(Effect fx, float f, float t)
        {
            switch (Game.HaWhat(fx))
            {
                case Game.HaReel: DrawHaReel(fx, f, t); break;
                case Game.HaBond: DrawHaBond(fx, t); break;
                case Game.HaSnap: DrawHaSnap(fx, f, t); break;
            }
        }

        /// Is this player's Vein Tether beam broken by a Snap right now? (DrawVeinBeams leaves it out.)
        bool VeinSnapped(Player p)
        {
            foreach (var fx in FxOf(FxKind.HemoAlt))
                if (fx.Kind == FxKind.HemoAlt && Game.HaWhat(fx) == Game.HaSnap && Game.HaOwner(fx) == p.Id && fx.T < Game.SnapLock)
                    return true;
            return false;
        }

        // --- Reel -------------------------------------------------------------------------------------

        void DrawHaReel(Effect fx, float f, float t)
        {
            Player p;
            if (!game.Players.TryGetValue(Game.HaOwner(fx), out p))
                return;
            Enemy e;
            V2 at = game.Enemies.TryGetValue((int)fx.Pos2.Y, out e) ? e.Disp : fx.Pos;
            bool heavy = fx.Color.A > 0.9f;
            var col = fx.Color.WithAlpha(1f);
            V2 to = at - p.Disp;
            float len = to.Length;
            if (len < 1f)
                return;
            V2 dir = to / len, side = dir.Orthogonal(), root = p.Disp + dir * p.Def.BodyR;
            float fade = 1f - HaSmooth(0.7f, 1f, f);
            if (!heavy)
            {
                // The drag: a streak from where it stood to where it is.
                float streak = 1f - HaSmooth(0.15f, 0.7f, f);
                if (streak > 0f && fx.Pos.DistanceTo(at) > 6f)
                {
                    float r = fx.Radius;
                    V2 sd = (at - fx.Pos).Normalized().Orthogonal();
                    Quad(fx.Pos, fx.Pos, at + sd * (r * 0.8f), at - sd * (r * 0.8f), col.WithAlpha(0.22f * streak));  // a wedge, widening toward where it is now
                    Line(fx.Pos, at, 2f, new Rgba(1f, 0.7f, 0.72f, 0.5f * streak));
                    Circle(fx.Pos, r * 0.7f, BloodDark.WithAlpha(0.3f * streak), 14);
                }
                // The tendril, taut, then snapping back into you.
                float back = HaSmooth(0.35f, 0.8f, f);
                V2 tip = V2.Lerp(at - dir * (e != null ? e.Radius * 0.6f : 6f), root, back);
                if (back < 0.98f)
                {
                    V2 bend = V2.Lerp(root, tip, 0.5f) + side * (8f * Mathf.Sin(f * 30f) * back);
                    DrawTendril(root, bend, tip, 8f, 3.5f, t * 14f, fade);
                }
                if (f < 0.3f && e != null)  // the yank hits
                {
                    float g = f / 0.3f;
                    Arc(at, e.Radius + 6f + 16f * g, 4f * (1f - g) + 1f, BloodRed.WithAlpha(1f - g), 24);
                    for (int k = 0; k < 6; k++)
                    {
                        V2 d = V2.FromAngle(k * 1.047f + fx.Pos2.Y);
                        DrawDrop(at + d * (e.Radius + 4f + 18f * g), 3f, d, BloodRed.WithAlpha(1f - g));
                    }
                }
            }
            else
            {
                // Too heavy: the tendril strains, quivering, and tears in the middle.
                float tear = 0.4f;
                V2 end = at - dir * (e != null ? e.Radius * 0.6f : 6f);
                if (f < tear)
                {
                    float q = f / tear;
                    V2 bend = V2.Lerp(root, end, 0.5f) + side * (3f * Mathf.Sin(t * 70f) * q);
                    DrawTendril(root, bend, end, 8f - 2f * q, 3f, t * 20f, 1f);
                }
                else
                {
                    float g = HaSmooth(tear, 0.9f, f);
                    V2 mid = V2.Lerp(root, end, 0.5f);
                    V2 a1 = V2.Lerp(mid, root, g), a2 = V2.Lerp(mid, end, g);
                    if (g < 0.97f)
                    {
                        DrawTendril(root, V2.Lerp(root, a1, 0.5f) + side * (10f * (1f - g)), a1, 7f, 2f, t * 14f, fade);
                        DrawTendril(end, V2.Lerp(end, a2, 0.5f) - side * (10f * (1f - g)), a2, 7f, 2f, t * 14f + 2f, fade);
                    }
                    for (int k = 0; k < 6; k++)  // the tear spits blood
                    {
                        V2 d = V2.FromAngle(k * 1.047f + 0.4f);
                        DrawDrop(mid + d * (4f + 24f * g), 2.6f, d, BloodRed.WithAlpha(1f - g));
                    }
                }
            }
        }

        // --- Blood Bond --------------------------------------------------------------------------------

        void DrawHaBond(Effect fx, float t)
        {
            Player p, q;
            if (!game.Players.TryGetValue(Game.HaOwner(fx), out p) || !game.Players.TryGetValue((int)fx.Pos2.Y, out q) || p.Downed || q.Downed)
                return;
            var col = fx.Color;
            float age = fx.T, left = Mathf.Max(0f, fx.Dur - fx.T);
            float a = HaSmooth(0f, 0.15f, age) * HaSmooth(0f, 0.35f, left);
            V2 from = p.Disp, to = q.Disp, d = to - from;
            float len = d.Length;
            if (len < 1f || a <= 0f)
                return;
            V2 dir = d / len, side = dir.Orthogonal();
            V2 a0 = from + dir * p.Def.BodyR, a1 = to - dir * q.Def.BodyR;
            float reach = HaSmooth(0f, 0.25f, age), span = Mathf.Max(0f, a0.DistanceTo(a1)) * reach;
            V2 end = a0 + dir * span;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 7f);
            // A soft glow, then two veins braided round a bright core.
            Line(a0, end, 16f + 4f * pulse, col.WithAlpha(0.14f * a));
            Line(a0, end, 5f, BloodDark.WithAlpha(0.6f * a));
            Line(a0, end, 3f, col.WithAlpha(0.8f * a));
            for (int s = 0; s < 2; s++)
            {
                V2 prev = a0;
                for (float u = 8f; u <= span + 0.1f; u += 8f)
                {
                    float amp = 5f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u / Mathf.Max(1f, span)));
                    V2 pt = a0 + dir * u + side * (amp * Mathf.Sin(u * 0.07f - t * 6f + s * Mathf.PI));
                    Line(prev, pt, 4f, BloodDark.WithAlpha(0.9f * a));
                    Line(prev, pt, 2.2f, BloodRed.WithAlpha(a));
                    prev = pt;
                }
            }
            // Drops flowing down it into them.
            if (reach >= 1f)
                for (int k = 0; k < 5; k++)
                {
                    float u = Mathf.Repeat(t * 0.9f + k / 5f, 1f);
                    DrawDrop(V2.Lerp(a0, a1, u), 4.2f, dir, BloodDark.WithAlpha(0.9f * a * Mathf.Sin(u * Mathf.PI)));
                    DrawDrop(V2.Lerp(a0, a1, u), 3.2f, dir, new Rgba(1f, 0.55f, 0.6f, a * Mathf.Sin(u * Mathf.PI)));
                }
            // A ring on each of you, the bond's time left round the ally's.
            float frac = Mathf.Clamp01(left / Mathf.Max(0.01f, fx.Dur));
            Arc(from, p.Def.BodyR + 7f, 2f, col.WithAlpha(0.6f * a), 24);
            IndRing(to, q.Def.BodyR + 8f + 1.5f * pulse, 3f, BloodDark.WithAlpha(0.7f * a), 2f, col.WithAlpha(0.95f * a), frac, 28);
            for (int k = 0; k < 3; k++)
            {
                V2 o = V2.FromAngle(t * 2f + k * MathX.Tau / 3f);
                DrawDrop(to + o * (q.Def.BodyR + 13f), 2.4f, o.Orthogonal(), BloodRed.WithAlpha(0.9f * a));
            }
        }

        // --- Snap ------------------------------------------------------------------------------------

        void DrawHaSnap(Effect fx, float f, float t)
        {
            Player p;
            if (!game.Players.TryGetValue(Game.HaOwner(fx), out p))
                return;
            Enemy e;
            bool hit = fx.Pos2.Y > 0f;
            V2 at = hit && game.Enemies.TryGetValue((int)fx.Pos2.Y, out e) ? e.Disp : fx.Pos;
            var col = fx.Color;
            V2 d = at - p.Disp;
            float len = d.Length;
            if (len < 1f)
                return;
            V2 dir = d / len, side = dir.Orthogonal(), root = p.Disp + dir * p.Def.BodyR;
            // The beam tears in two at the middle; each half whips back, curling, to its end.
            float g = HaSmooth(0f, 0.45f, f);
            if (g < 0.98f)
            {
                V2 mid = V2.Lerp(root, at, 0.5f);
                for (int h = 0; h < 2; h++)
                {
                    V2 anchor = h == 0 ? root : at, loose = V2.Lerp(mid, anchor, g);
                    float span = anchor.DistanceTo(loose);
                    V2 prev = anchor, along = (loose - anchor) / Mathf.Max(1f, span);
                    V2 ss = along.Orthogonal();
                    for (int k = 1; k <= 12; k++)
                    {
                        float u = k / 12f;
                        V2 pt = anchor + along * (span * u) + ss * ((h == 0 ? 1f : -1f) * 26f * Mathf.Sqrt(g) * u * u * Mathf.Sin(u * 5f + f * 12f));
                        float wv = 7f * (1f - 0.45f * u);
                        Line(prev, pt, wv + 3f, BloodDark.WithAlpha(0.85f * (1f - g)));
                        Line(prev, pt, wv, col.WithAlpha(0.9f * (1f - g)));
                        Line(prev, pt, 1.8f, new Rgba(1f, 0.8f, 0.85f, 0.9f * (1f - g)));
                        prev = pt;
                    }
                }
                if (f < 0.18f)  // the crack where it parts
                {
                    float k = f / 0.18f;
                    Circle(mid, 8f + 16f * k, BloodRed.WithAlpha(0.55f * (1f - k)), 16);
                    Circle(mid, 4f + 6f * k, new Rgba(1f, 0.8f, 0.85f, 0.9f * (1f - k)), 12);
                    for (int j = 0; j < 6; j++)
                    {
                        V2 o = V2.FromAngle(j * 1.047f + 0.5f);
                        DrawDrop(mid + o * (6f + 26f * k), 2.6f, o, BloodRed.WithAlpha(1f - k));
                    }
                }
            }
            if (!hit)
                return;
            // The blow on the target: a dark flash, a ring and spray.
            float b = HaSmooth(0f, 0.35f, f);
            float big = Mathf.Clamp01(fx.Radius / 150f);  // (Radius: what landed)
            if (f < 0.12f)
                Circle(at, 26f + 20f * big, new Rgba(1f, 0.75f, 0.8f, 0.6f * (1f - f / 0.12f)), 22);
            Circle(at, 14f + 10f * b, BloodDark.WithAlpha(0.7f * (1f - b)), 18);
            Arc(at, 16f + (30f + 25f * big) * b, 8f * (1f - b) + 1f, col.WithAlpha(1f - b), 32);
            Arc(at, 10f + 22f * b, 2f, BloodRed.WithAlpha(1f - b), 24);
            for (int k = 0; k < 10; k++)
            {
                V2 o = V2.FromAngle(k * 0.628f + HaHash(k) * 0.5f);
                DrawDrop(at + o * (12f + (20f + 14f * HaHash(k + 3f)) * b), 3f, o, BloodRed.WithAlpha(1f - b));
            }
            // The stolen blood flying home to you along the old beam.
            for (int k = 0; k < 7; k++)
            {
                float u = Mathf.Clamp01((f - 0.15f - k * 0.04f) / 0.55f);
                if (u <= 0f || u >= 1f)
                    continue;
                V2 pos = V2.Lerp(at, root, u * u) + side * (10f * Mathf.Sin(u * Mathf.PI) * (k % 2 == 0 ? 1f : -1f) * (0.5f + HaHash(k)));
                DrawDrop(pos, 3.4f, -dir, new Rgba(1f, 0.45f, 0.5f, Mathf.Sin(u * Mathf.PI)));
            }
        }
    }
}
