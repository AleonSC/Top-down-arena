using UnityEngine;

namespace Arena
{
    /// Living Bolt's look (Core/LivingBolt.cs; from its mockup). Drawing only, from the replicated BoltT and BoltAge, the
    /// residue zones and FxKind.LivingBolt.
    ///   - the channel: a violet ring closing in and six arcs jumping inward onto the body;
    ///   - electrified: a cyan halo, small arcs on the body re-struck 20 times a second, the time left draining round you in
    ///     gold, flickering violet over the last 2 s;
    ///   - a dash (FxKind.LivingBolt), the "Comet": for its Game.BoltTravel s your body is hidden (BoltHides) and you are a
    ///     white-hot orb streaking along the path with three strands twisting behind it; the path lights up behind you (a
    ///     jagged white core, cyan and violet strands, branches) and you land in a starburst of arcs and two rings; each enemy
    ///     shocked as you pass gets a short arc (FxKind.RodArc);
    ///   - the residue (ZoneKind.StaticResidue): a faint lane with a thin bolt crackling along it, re-struck 14 times a
    ///     second, sparks hopping off, fading out over its last 0.6 s. Consecutive lanes (and lit dashes) are joined at the
    ///     turns, mitred inside and rounded outside (JoinedBand), with a glowing knot, so a change of direction is smooth.
    /// With Visual effects off: plain rings and straight lines.
    public partial class ArenaApp
    {
        const float BoltFlickerAt = 2f;   // the last seconds flicker
        const float BoltLit = 0.25f;      // a dash's lit path glows this long (from the cast); its landing burst outlasts it

        /// 0 to 1: how strong the charge looks once past the channel (fading over its last 0.3 s, flickering over its last 2 s).
        static float BoltStrength(Player p, float t)
        {
            if (p.BoltT <= 0f || p.Downed || p.BoltAge < Game.BoltChannel)
                return 0f;
            float k = Mathf.Clamp01(p.BoltT / 0.3f);
            if (p.BoltT < BoltFlickerAt && Mathf.Sin(t * 38f) > 0.2f)
                k *= 0.5f;
            return k;
        }

        /// The share of the electrified time left, 0..1 (for the gold ring).
        static float BoltLeft(Player p)
        {
            float total = p.BoltAge + p.BoltT - Game.BoltChannel;
            return total > 0.01f ? Mathf.Clamp01(p.BoltT / total) : 0f;
        }

        /// WorldRenderer.DrawPlayerAuras: the channel, and the halo and gold time ring.
        void DrawLivingBoltAura(Player p, float t)
        {
            if (p.BoltT <= 0f || p.Downed || BoltHides(p))
                return;
            float r = p.Def.BodyR;
            V2 c = p.Disp;
            if (p.BoltAge < Game.BoltChannel)
            {
                float k = Mathf.Clamp01(p.BoltAge / Game.BoltChannel), close = r + 6f + 50f * (1f - EaseOut3(k));
                Arc(c, close, 2f, Game.BoltViolet.WithAlpha(0.3f + 0.5f * k), 40);
                if (!fxOn)
                    return;
                int strike = Mathf.FloorToInt(t * 24f);
                for (int j = 0; j < 6; j++)
                {
                    V2 d = V2.FromAngle(j * MathX.Tau / 6f + t * 3f + RodHash(strike + j) * 0.5f);
                    int seed = strike * 11 + j + p.Id * 37;
                    Jag(c + d * close, c + d * (r + 1f), 3.5f, Game.BoltViolet.WithAlpha(0.3f * k), seed, 4, 7f, true);
                    Jag(c + d * close, c + d * (r + 1f), 1.3f, (j % 2 == 0 ? Game.BoltCyan : Game.BoltWhite).WithAlpha(0.5f + 0.5f * k), seed, 4, 7f, true);
                }
                return;
            }
            float s = BoltStrength(p, t);
            Rgba ring = p.BoltT < BoltFlickerAt && Mathf.Sin(t * 38f) > 0.2f ? Game.BoltViolet : Game.BoltCyan;
            float left = BoltLeft(p);
            if (!fxOn)
            {
                Arc(c, r + 8f, 2f, ring.WithAlpha(0.6f * s), 28);
                Arc(c, r + 13f, 2.5f, Game.BoltGold.WithAlpha(0.85f * s), 32, -MathX.Pi / 2f, MathX.Tau * left);
                return;
            }
            float breath = 0.5f + 0.5f * Mathf.Sin(t * 8f);
            Arc(c, r + 10f + 2f * breath, 6f, ring.WithAlpha(0.16f * s), 32);
            Arc(c, r + 7f, 1.5f, Game.BoltWhite.WithAlpha((0.4f + 0.3f * breath) * s), 32);
            Arc(c, r + 15f, 3f, Game.BoltGold.WithAlpha(0.18f * s), 40);
            Arc(c, r + 15f, 2.5f, Game.BoltGold.WithAlpha(0.9f * s), 40, -MathX.Pi / 2f, MathX.Tau * left);
            int st = Mathf.FloorToInt(t * 20f);
            for (int j = 0; j < 3; j++)  // sparks flying off
            {
                float ph = Mathf.Repeat(t * 2.6f + j * 0.33f + p.Id * 0.21f, 1f);
                V2 d = V2.FromAngle(RodHash(st / 4 + j * 17 + p.Id) * MathX.Tau);
                Circle(c + d * (r + 6f + ph * 22f), 1.7f * (1f - ph), Game.BoltWhite.WithAlpha(s * (1f - ph)), 6);
            }
        }

        /// WorldRenderer, after the player's body: arcs jumping on it while electrified.
        void DrawLivingBoltSparks(Player p, float t)
        {
            float s = BoltStrength(p, t);
            if (s <= 0f || !fxOn || LaunchHides(p))
                return;
            float r = p.Def.BodyR;
            V2 c = p.Disp;
            int strike = Mathf.FloorToInt(t * 20f);
            for (int j = 0; j < 3; j++)
            {
                V2 d = V2.FromAngle(t * 9f + j * 2.1f + RodHash(strike + j * 5) * 0.8f);
                int seed = strike * 7 + j + p.Id * 41;
                Jag(c + d * (r * 0.3f), c + d * (r + 12f), 3.5f, Game.BoltCyan.WithAlpha(0.3f * s), seed, 4, 6f, true);
                Jag(c + d * (r * 0.3f), c + d * (r + 12f), 1.4f, Game.BoltWhite.WithAlpha(0.9f * s), seed, 4, 6f, true);
            }
        }

        /// WorldEffects.cs: FxKind.LivingBolt, one dash (the "Comet"): you streak along it as a white-hot orb with three
        /// strands twisting behind, the path lights up behind you, and you land in a starburst of short arcs and two rings.
        void DrawLivingBoltFx(Effect fx)
        {
            V2 a = fx.Pos, b = fx.Pos2;
            if (!fxOn)
            {
                float pf = 1f - Mathf.Clamp01(fx.T / Mathf.Max(0.01f, fx.Dur));
                Line(a, V2.Lerp(a, b, Game.BoltHeadAt(fx.T)), 2.5f, Game.BoltCyan.WithAlpha(pf));
                Arc(b, 14f + 20f * (1f - pf), 2f, Game.BoltCyan.WithAlpha(pf), 20);
                return;
            }
            float age = fx.T;
            float h = Game.BoltHeadAt(age);
            bool moving = age < Game.BoltTravel;
            V2 head = V2.Lerp(a, b, h), dir = (b - a).Normalized();
            int seed = Mathf.RoundToInt(a.X * 7f + b.Y * 13f) + Mathf.FloorToInt(age * 40f);
            float len = a.DistanceTo(head);
            int n = Mathf.Max(4, Mathf.RoundToInt(len / 18f));
            float lit = moving ? 1f : Mathf.Clamp01(1f - (age - Game.BoltTravel) / 0.16f);
            // the lit path behind you
            if (lit > 0f)
            {
                V2? prevA = PrevBoltDash(fx);  // joined to the dash before it, so a turn has no notch
                JoinedBand(a, head, prevA, null, 9f, Game.BoltViolet.WithAlpha(0.10f * lit));
                JoinedBand(a, head, prevA, null, 4f, Game.BoltCyan.WithAlpha(0.22f * lit));
                Jag(a, head, 3.2f, Game.BoltWhite.WithAlpha(lit), seed, n, 12f, false);
                Jag(a, head, 1.4f, Game.BoltCyan.WithAlpha(0.9f * lit), seed + 5, n, 18f, false);
                Jag(a, head, 1.1f, Game.BoltViolet.WithAlpha(0.9f * lit), seed + 9, n, 22f, false);
                for (int j = 0; j < 3; j++)
                {
                    float u = 0.2f + 0.6f * RodHash(seed + j * 3);
                    V2 mid = V2.Lerp(a, head, u);
                    V2 end = mid + V2.FromAngle(dir.Angle + MathX.Pi + (RodHash(seed + j * 5) - 0.5f) * 2.4f) * (18f + 24f * RodHash(seed + j * 7));
                    Jag(mid, end, 1.3f, Game.BoltCyan.WithAlpha(0.8f * lit), seed + 21 + j, 3, 7f, true);
                }
            }
            // the comet tail: three strands twisting back from the head
            float tailLen = moving ? Mathf.Min(len, 120f) : Mathf.Min(len, 120f) * Mathf.Clamp01(1f - (age - Game.BoltTravel) / 0.08f);
            if (tailLen > 4f)
            {
                V2 tail = head - dir * tailLen;
                for (int j = 0; j < 3; j++)
                {
                    Rgba col = j == 0 ? Game.BoltWhite : j == 1 ? Game.BoltCyan : Game.BoltViolet;
                    Strand(tail, head, 2.6f, col.WithAlpha(0.95f), 9f, 1.5f, age * 70f + j * MathX.Tau / 3f, true);
                }
                for (int j = 0; j < 7; j++)  // sparks shed off the tail
                {
                    float u = RodHash(seed * 3 + j);
                    V2 at = V2.Lerp(tail, head, u) + V2.FromAngle(RodHash(seed + j * 11) * MathX.Tau) * (6f + 16f * (1f - u));
                    Circle(at, 1.2f + 1.3f * u, Game.BoltWhite.WithAlpha(0.9f), 6);
                }
            }
            // the orb (while travelling) / the start flash
            if (moving)
            {
                Circle(head, 20f, Game.BoltCyan.WithAlpha(0.22f), 20);
                Circle(head, 13f, Game.BoltCyan.WithAlpha(0.7f), 18);
                Circle(head, 9f, Game.BoltWhite, 16);
                for (int j = 0; j < 5; j++)
                {
                    V2 d = V2.FromAngle(RodHash(seed + j * 19) * MathX.Tau);
                    Jag(head + d * 8f, head + d * (22f + 10f * RodHash(seed + j)), 1.3f, Game.BoltWhite.WithAlpha(0.9f), seed + j * 7, 3, 5f, true);
                }
            }
            float sk = Mathf.Clamp01(1f - age / 0.14f);
            if (sk > 0f)
            {
                Arc(a, 10f + 22f * (1f - sk), 2.5f * sk + 0.5f, Game.BoltViolet.WithAlpha(0.8f * sk), 20);
                Circle(a, 5f * sk, Game.BoltWhite.WithAlpha(sk), 10);
            }
            // the landing: a starburst of arcs and two rings
            if (!moving)
            {
                float lk = Mathf.Clamp01((age - Game.BoltTravel) / (fx.Dur - Game.BoltTravel)), lf = 1f - lk;
                int ls = Mathf.FloorToInt(age * 30f);
                for (int j = 0; j < 8; j++)
                {
                    V2 d = V2.FromAngle(j * MathX.Tau / 8f + RodHash(j + 3) * 0.4f);
                    float r0 = 10f + 20f * EaseOut3(lk), r1 = r0 + 22f * lf + 6f;
                    Jag(b + d * r0, b + d * r1, 1.6f, (j % 2 == 0 ? Game.BoltWhite : Game.BoltCyan).WithAlpha(lf), ls * 9 + j, 3, 5f, true);
                }
                Arc(b, 14f + 44f * EaseOut3(lk), 3.5f * lf + 0.5f, Game.BoltCyan.WithAlpha(0.85f * lf), 32);
                Arc(b, 10f + 26f * EaseOut3(lk), 1.5f, Game.BoltGold.WithAlpha(0.7f * lf), 28);
            }
        }

        /// The start of the dash before this one by the same player, when it ended where this one starts and is still lit.
        V2? PrevBoltDash(Effect fx)
        {
            V2? best = null;
            foreach (var o in game.Effects)
                if (o != fx && o.Kind == FxKind.LivingBolt && (int)o.Radius == (int)fx.Radius && o.T > fx.T && o.T < Game.BoltTravel + BoltLit && o.Pos2.DistanceTo(fx.Pos) < 3f)
                    best = o.Pos;
            return best;
        }

        /// A wavy strand from a to b: amp at the middle, 0 at the ends, `waves` crests, phase-shifted.
        void Strand(V2 a, V2 b, float width, Rgba col, float amp, float waves, float phase, bool taperToA)
        {
            V2 d = b - a;
            float len = d.Length;
            if (len < 2f)
                return;
            V2 nrm = (d / len).Orthogonal();
            int n = Mathf.Max(6, Mathf.RoundToInt(len / 8f));
            V2 prev = a;
            for (int k = 1; k <= n; k++)
            {
                float u = k / (float)n;
                float env = Mathf.Sin(u * MathX.Pi) * (taperToA ? Mathf.Sqrt(u) : 1f);
                V2 pt = a + d * u + nrm * (Mathf.Sin(u * waves * MathX.Tau + phase) * amp * env);
                Line(prev, pt, taperToA ? width * (0.25f + 0.75f * u) : width, col);
                prev = pt;
            }
        }

        /// While a dash travels you are the bolt: the body is hidden.
        bool BoltHides(Player p)
        {
            if (p.BoltT <= 0f || !fxOn)
                return false;
            foreach (var fx in game.Effects)
                if (fx.Kind == FxKind.LivingBolt && (int)fx.Radius == p.Id && fx.T < Game.BoltTravel)
                    return true;
            return false;
        }

        /// WorldEnemies' zones: ZoneKind.StaticResidue, a dash's live trail: a faint lane joined smoothly to the lanes before and
        /// after it (JoinedBand), a thin bolt crackling along it, sparks hopping off and a glowing knot at each turn.
        void DrawStaticResidue(Zone z, float t)
        {
            V2 ex = V2.FromAngle(z.Aim);
            V2 a = z.Pos - ex * z.Radius, b = z.Pos + ex * z.Radius;
            float k = Mathf.Clamp01(z.T / 0.6f);
            if (k <= 0f)
                return;
            if (!fxOn)
            {
                Line(a, b, 2f, Game.BoltCyan.WithAlpha(0.5f * k));
                return;
            }
            ResidueNeighbours(z, a, b, out V2? prevA, out V2? nextB);
            foreach (var fx in game.Effects)  // the dash still travelling: the lane only reaches you
                if (fx.Kind == FxKind.LivingBolt && fx.T < Game.BoltTravel && fx.Pos2.DistanceTo(b) < 3f)
                {
                    b = V2.Lerp(fx.Pos, fx.Pos2, Game.BoltHeadAt(fx.T));
                    nextB = null;
                }
            JoinedBand(a, b, prevA, nextB, Game.ResidueWidth, Game.BoltCyan.WithAlpha(0.09f * k));
            JoinedBand(a, b, prevA, nextB, Game.ResidueWidth * 0.4f, Game.BoltCyan.WithAlpha(0.08f * k));
            float len = a.DistanceTo(b);
            int n = Mathf.Max(3, Mathf.RoundToInt(len / 18f));
            int strike = Mathf.FloorToInt(t * 14f), seed = z.Id * 31 + strike;
            float lit = 0.55f + 0.45f * RodHash(seed);
            Jag(a, b, 1.6f, Game.BoltCyan.WithAlpha(lit * k), seed, n, 7f, false);
            if (RodHash(seed + 3) > 0.5f)
                Jag(a, b, 0.9f, Game.BoltViolet.WithAlpha(0.8f * k), seed + 7, n, 11f, false);
            if (prevA.HasValue)  // the knot at the turn
            {
                float pulse = 0.6f + 0.4f * Mathf.Sin(t * 11f + z.Id);
                Circle(a, 4.5f, Game.BoltCyan.WithAlpha(0.35f * k), 12);
                Circle(a, 2.2f + 0.6f * pulse, Game.BoltWhite.WithAlpha(0.9f * k * pulse), 10);
            }
            for (int j = 0; j < 2; j++)
            {
                float u = RodHash(seed * 3 + j), ph = Mathf.Repeat(t * 7f + j * 0.5f, 1f);
                V2 at = V2.Lerp(a, b, u) + V2.FromAngle(RodHash(seed + j * 11) * MathX.Tau) * (4f + 10f * ph);
                Circle(at, 1.6f * (1f - ph), Game.BoltWhite.WithAlpha(k * (1f - ph)), 6);
            }
        }

        /// The lane before (ends where z starts) and after (starts where z ends), by the same player.
        void ResidueNeighbours(Zone z, V2 a, V2 b, out V2? prevA, out V2? nextB)
        {
            prevA = null; nextB = null;
            foreach (var o in game.Zones.Values)
            {
                if (o == z || o.Kind != ZoneKind.StaticResidue || o.Owner != z.Owner || o.T <= 0f)
                    continue;
                V2 ox = V2.FromAngle(o.Aim), oa = o.Pos - ox * o.Radius, ob = o.Pos + ox * o.Radius;
                if (ob.DistanceTo(a) < 3f && o.Id < z.Id) prevA = oa;
                if (oa.DistanceTo(b) < 3f && o.Id > z.Id) nextB = ob;
            }
        }

        /// One lane of a joined band, half-width w: mitred on the inside of each turn, rounded on the outside (the fan
        /// at a turn is drawn by the lane after it), round caps at the free ends. Lanes never overlap, so no bright notch.
        void JoinedBand(V2 a, V2 b, V2? prevA, V2? nextB, float w, Rgba col)
        {
            V2 d = b - a;
            float len = d.Length;
            if (len < 1f)
                return;
            d /= len;
            V2 n = d.Orthogonal();
            V2 aL = a + n * w, aR = a - n * w, bL = b + n * w, bR = b - n * w;
            if (prevA.HasValue && prevA.Value.DistanceTo(a) > 1f)
            {
                V2 d1 = (a - prevA.Value).Normalized(), n1 = d1.Orthogonal();
                float side = d.Dot(n1) >= 0f ? 1f : -1f;  // +1: turning toward +n (the inside is +n)
                V2 inner = MiterPt(a, n1, n, w, side, len, prevA.Value.DistanceTo(a));
                if (side > 0f) aL = inner; else aR = inner;
                V2 o1 = a - n1 * (w * side), o2 = a - n * (w * side);
                SetColor(col);
                Tri(inner, o1, a);
                Tri(inner, a, o2);
                FanBetween(a, o1 - a, o2 - a, w, col);
            }
            else
                FanBetween(a, n * w, -n * w, w, col, -d);  // round cap
            if (nextB.HasValue && nextB.Value.DistanceTo(b) > 1f)
            {
                V2 d2 = (nextB.Value - b).Normalized(), n2 = d2.Orthogonal();
                float side = d2.Dot(n) >= 0f ? 1f : -1f;
                V2 inner = MiterPt(b, n, n2, w, side, len, nextB.Value.DistanceTo(b));
                if (side > 0f) bL = inner; else bR = inner;
            }
            else
                FanBetween(b, -n * w, n * w, w, col, d);
            SetColor(col);
            Quad(aL, bL, bR, aR);
        }

        static float WrapPi(float x) { x = Mathf.Repeat(x + MathX.Pi, MathX.Tau); return x - MathX.Pi; }

        static V2 MiterPt(V2 p, V2 n1, V2 n2, float w, float side, float len1, float len2)
        {
            V2 m = n1 + n2;
            if (m.Length < 0.05f)
                return p + n2 * (w * side);
            m = m.Normalized();
            float ml = Mathf.Min(w / Mathf.Max(0.2f, m.Dot(n1)), Mathf.Min(len1, len2));
            return p + m * (ml * side);
        }

        /// Fills round p from offset u to offset v (radius r) the short way, or through `via` when given (a cap).
        void FanBetween(V2 p, V2 u, V2 v, float r, Rgba col, V2? via = null)
        {
            float a0 = u.Angle, a1 = v.Angle, sweep = WrapPi(a1 - a0);
            if (via.HasValue)
            {
                float mid = WrapPi(via.Value.Angle - a0);
                sweep = mid >= 0f ? MathX.Pi : -MathX.Pi;
            }
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(sweep) / 0.35f));
            SetColor(col);
            V2 prev = p + u.Normalized() * r;
            for (int i = 1; i <= steps; i++)
            {
                V2 nx = p + V2.FromAngle(a0 + sweep * i / steps) * r;
                Tri(p, prev, nx);
                prev = nx;
            }
        }

        /// Juice.DrawGlowPass: the charge, each dash's flash and the residue's glow.
        void DrawLivingBoltGlow()
        {
            float t = game.AnimT;
            foreach (var p in game.Players.Values)
            {
                if (p.BoltT <= 0f || p.Downed || LaunchHides(p))
                    continue;
                float s = p.BoltAge < Game.BoltChannel ? 0.5f * Mathf.Clamp01(p.BoltAge / Game.BoltChannel) : BoltStrength(p, t);
                if (s > 0f)
                    GlowDisc(p.Disp, p.Def.BodyR * 3.2f, p.BoltAge < Game.BoltChannel ? Game.BoltViolet : Game.BoltCyan, (0.38f + 0.07f * Mathf.Sin(t * 9f)) * s);
            }
            foreach (var fx in game.Effects)
                if (fx.Kind == FxKind.LivingBolt && fx.T < BoltLit)
                {
                    float k = 1f - fx.T / BoltLit;
                    V2 hd = V2.Lerp(fx.Pos, fx.Pos2, Game.BoltHeadAt(fx.T));
                    GlowDisc(hd, 60f, Game.BoltCyan, 0.7f * k);  // the orb, then the landing
                    for (int i = 0; i <= 3; i++)
                        GlowDisc(V2.Lerp(fx.Pos, hd, i / 3f), 30f, Game.BoltCyan, 0.4f * k);
                }
            foreach (var z in game.Zones.Values)
            {
                if (z.Kind != ZoneKind.StaticResidue)
                    continue;
                float k = Mathf.Clamp01(z.T / 0.6f);
                V2 ex = V2.FromAngle(z.Aim);
                int n = Mathf.Max(1, Mathf.RoundToInt(z.Radius / 40f));
                for (int i = -n; i <= n; i++)
                    GlowDisc(z.Pos + ex * (z.Radius * i / n), 26f, Game.BoltCyan, 0.12f * k);
            }
        }
    }
}
