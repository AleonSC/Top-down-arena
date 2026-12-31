using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// What of the Vowguard stands in the air in the 3D view (the figure and floor light are VowguardLook.cs): where a move
    /// carries the shield, the shield flying (Shield Toss, Snap), the Vow Lance, the Halo, Rampart's wall of light and the
    /// switch's Slam. Positions are px ahead of the knight, to its right and up; times are seconds of the move.
    public partial class ArenaApp
    {
        static readonly Rgba VfGold = new Rgba(1f, 0.8f, 0.38f), VfWarm = new Rgba(1f, 0.93f, 0.68f), VfWhite = new Rgba(1f, 0.99f, 0.94f), VfDeep = new Rgba(0.95f, 0.62f, 0.18f), VfDust = new Rgba(0.62f, 0.58f, 0.52f);

        /// Where a move takes the shield, in place of its pose's: { move s, x, y, up, the way it faces (degrees from the aim), size }.
        static readonly Dictionary<VgMove, float[][]> VgShieldKeys = new Dictionary<VgMove, float[][]>
        {
            [VgMove.RisingCut] = new[] { new[] { 0f, 7f, -12f, 0f, -60f, 1f }, new[] { 0.14f, 6f, -16f, 4f, -70f, 1.05f }, new[] { 0.2f, 4f, -18f, 0f, -90f, 1f }, new[] { 0.3f, 6f, -16f, 0f, -80f, 1f }, new[] { 0.55f, 7f, -12f, 0f, -60f, 1f } },
            [VgMove.ShieldToss] = new[] { new[] { 0f, 7f, -12f, 0f, -60f, 1f }, new[] { 0.07f, -4f, -18f, 4f, -110f, 1.05f }, new[] { 0.11f, -10f, -18f, 8f, -130f, 1.1f }, new[] { 0.14f, 22f, -8f, 8f, -10f, 1.15f }, new[] { 0.4f, 7f, -12f, 0f, -60f, 1f } },
            [VgMove.VowLance] = new[] { new[] { 0f, 7f, -12f, 0f, -60f, 1f }, new[] { 0.14f, 24f, -5f, 4f, 0f, 1.35f }, new[] { 0.26f, 18f, -18f, 4f, -45f, 1.15f }, new[] { 0.52f, 18f, -18f, 4f, -45f, 1.15f }, new[] { 0.68f, 9f, -13f, 0f, -55f, 1.05f }, new[] { 0.75f, 7f, -12f, 0f, -60f, 1f } },
            [VgMove.Halo] = new[] { new[] { 0f, 20f, 0f, 0f, 0f, 1.1f }, new[] { 0.16f, 4f, -14f, 34f, -60f, 1.2f }, new[] { 0.26f, 4f, -14f, 40f, -60f, 1.25f }, new[] { 0.33f, 18f, -10f, 0f, -20f, 1.2f }, new[] { 0.5f, 16f, -10f, 0f, -20f, 1.2f }, new[] { 0.72f, 20f, 0f, 0f, 0f, 1.1f } },
            [VgMove.Rampart] = new[] { new[] { 0f, 20f, 0f, 0f, 0f, 1.1f }, new[] { 0.09f, 6f, -12f, 26f, -30f, 1.2f }, new[] { 0.17f, 10f, -8f, 46f, -10f, 1.35f }, new[] { 0.25f, 76f, -4f, 0f, 0f, 1.5f }, new[] { 0.34f, 76f, -4f, 0f, 0f, 1.5f }, new[] { 0.48f, 22f, -10f, 4f, -10f, 1.2f }, new[] { 0.55f, 20f, 0f, 0f, 0f, 1.1f } },
            [VgMove.Slam] = new[] { new[] { 0f, 7f, -12f, 0f, -60f, 1f }, new[] { 0.02f, 10f, -10f, 6f, -30f, 1.1f }, new[] { 0.08f, 14f, -4f, 36f, 0f, 1.35f }, new[] { 0.12f, 24f, 0f, -6f, 0f, 1.5f }, new[] { 0.3f, 24f, -4f, 4f, 0f, 1.35f }, new[] { 0.45f, 20f, 0f, 0f, 0f, 1.1f } },
            [VgMove.Snap] = new[] { new[] { 0f, 20f, 0f, 0f, 0f, 1.1f }, new[] { 0.06f, 8f, -16f, 6f, -60f, 1.1f }, new[] { 0.12f, 30f, -6f, 6f, 0f, 1.2f }, new[] { 0.45f, 26f, -8f, 4f, -10f, 1.2f }, new[] { 0.5f, 8f, -14f, 0f, -60f, 1f }, new[] { 0.6f, 7f, -12f, 0f, -60f, 1f } },
        };

        const float VgPlantAt = 0.25f, VgSnapOut = 0.12f, VgSnapTurn = 0.25f, VgSnapBack = 0.45f, VgSlamAt = 0.27f;  // (move s; VgSlamAt: of the move, as the host has it)

        readonly Dictionary<Effect, V2> vgAnchors = new Dictionary<Effect, V2>();  // where the knight stood when a step's light went off
        readonly float[] vgWay = new float[5];

        /// The move time a step's figure is drawn at: held a moment on each hit, running on through the effect's tail.
        static float VgShownAt(Effect fx, VowguardMotion.Move m)
        {
            float dur = Mathf.Max(0.05f, fx.Dur - Game.VgFxTail);
            return VowguardMotion.ShownT(m, Mathf.Min(fx.T, dur) / dur * m.Dur, out _) + Mathf.Max(0f, fx.T - dur);
        }

        /// Where the step playing has the shield (null: where the pose puts it), and whether it's out of your hand.
        float[] VgShieldWay(Player p, Effect fx, VowguardMotion.Move m, out bool away)
        {
            away = false;
            foreach (var f in FxOf(FxKind.VgToss))
                if (f.Kind == FxKind.VgToss && f.T < f.Dur && Mathf.RoundToInt(f.Radius) / 10 == p.Id)
                    away = true;
            float[][] keys;
            if (fx == null || m == null || !VgShieldKeys.TryGetValue(m.Id, out keys))
                return null;
            float t = VgShownAt(fx, m);
            away |= m.Id == VgMove.Rampart && t >= VgPlantAt || m.Id == VgMove.Snap && t >= VgSnapOut && t < VgSnapBack;
            var a = keys[0];
            var b = a;
            foreach (var k in keys)
            {
                if (k[0] <= t)
                    a = k;
                b = k;
                if (k[0] > t)
                    break;
            }
            float u = b[0] > a[0] ? Mathf.Clamp01((t - a[0]) / (b[0] - a[0])) : 1f;
            u = u * u * (3f - 2f * u);
            for (int i = 0; i < 5; i++)
                vgWay[i] = Mathf.Lerp(a[i + 1], b[i + 1], u);
            return vgWay;
        }

        static Vector3 VgSpot(V2 o, V2 dir, float x, float y, float z) => new Vector3(o.X + dir.X * x - dir.Y * y, o.Y + dir.Y * x + dir.X * y, Mathf.Max(0.5f, z));

        /// Everything of the Vowguard's in the air, from KtTrails: `glow` the additive layers, else the covering ones.
        void VgDraw(bool glow)
        {
            if (vgAnchors.Count > 24)
                vgAnchors.Clear();
            foreach (var fx in game.Effects)
            {
                if (fx.T >= fx.Dur)
                    continue;
                if (fx.Kind == FxKind.VgWall)
                    VgWallLight(fx, glow);
                else if (fx.Kind == FxKind.VgToss)
                    VgTossLeg(fx, glow);
                else if (fx.Kind == FxKind.VgStep)
                    VgStepAir(fx, glow);
            }
        }

        void VgStepAir(Effect fx, bool glow)
        {
            int code = Mathf.RoundToInt(fx.Radius);
            var m = VowguardMotion.Of(code % 100);
            Player p;
            if (m == null || !game.Players.TryGetValue(code / 100, out p) || p.Downed)
                return;
            float dur = Mathf.Max(0.05f, fx.Dur - Game.VgFxTail), aim = (fx.Pos2 - fx.Pos).Angle;
            V2 dir = V2.FromAngle(aim);
            switch (m.Id)
            {
                case VgMove.RisingCut:
                {
                    float a = fx.T - m.Hits[0].T * dur;
                    if (a >= 0f)
                        VgWave(VgSpot(VgAnchor(fx, p), dir, 52f, 0f, 2f), a, 44f, Game.VgGold, glow);
                    break;
                }
                case VgMove.VowLance:
                {
                    float a = fx.T - m.Hits[0].T * dur;
                    if (a >= 0f)
                        VgLance(VgSpot(VgAnchor(fx, p), dir, 46f, 4f, 32f), VgSpot(VgAnchor(fx, p), dir, m.Hits[0].Reach, 2f, 32f), a, glow);
                    break;
                }
                case VgMove.Halo:
                {
                    float charge = fx.T - 0.27f * dur, drop = fx.T - m.WardT * dur;
                    if (charge >= 0f)
                        VgHaloLight(drop < 0f ? p.Disp : VgAnchor(fx, p), charge, drop, glow);
                    if (drop >= 0f)
                        VgSlamDebris(VgAnchor(fx, p), drop, 56f, Game.VgGold, code, glow);
                    break;
                }
                case VgMove.Slam:
                {
                    float a = fx.T - VgSlamAt * dur;
                    VgRing(VgSpot(p.Disp, dir, 0f, 0f, 36f), fx.T, 34f, Game.VgJade, glow);
                    if (a >= 0f)
                    {
                        VgWave(VgSpot(VgAnchor(fx, p), dir, 0f, 0f, 2f), a, Game.VgSlamR, Game.VgJade, glow);
                        VgSlamDebris(VgAnchor(fx, p) + dir * 30f, a, Game.VgSlamR * 0.8f, Game.VgJade, code, glow);
                    }
                    break;
                }
                case VgMove.Snap:
                {
                    float t = fx.T / dur * m.Dur;
                    VgRing(VgSpot(p.Disp, dir, 0f, 0f, 36f), fx.T, 34f, Game.VgGold, glow);
                    if (t < VgSnapOut || t >= VgSnapBack)
                        break;
                    V2 o = p.Disp;
                    VgThrown(s =>
                    {
                        Vector3 near = VgSpot(o, dir, 32f, -6f, 30f), far = VgSpot(o, dir, Game.VgSnapReach, -8f, 30f), home = VgSpot(o, dir, 26f, -8f, 30f);
                        return s < VgSnapTurn ? Vector3.Lerp(near, far, KnUp((s - VgSnapOut) / (VgSnapTurn - VgSnapOut)))
                            : Vector3.Lerp(far, home, Mathf.Pow(Mathf.Clamp01((s - VgSnapTurn) / (VgSnapBack - VgSnapTurn)), 1.7f));
                    }, t, VgSnapOut, fx.T, glow);
                    break;
                }
            }
        }

        V2 VgAnchor(Effect fx, Player p)
        {
            V2 at;
            if (!vgAnchors.TryGetValue(fx, out at))
                vgAnchors[fx] = at = p.Disp;
            return at;
        }

        /// A leg of the thrown shield: it bows a little to one side on its way; the leg home comes to where you are now.
        void VgTossLeg(Effect fx, bool glow)
        {
            int code = Mathf.RoundToInt(fx.Radius);
            Player p;
            V2 from = fx.Pos, to = code % 10 == 2 && game.Players.TryGetValue(code / 10, out p) ? p.Disp : fx.Pos2;
            float bow = (Mathf.RoundToInt(fx.Pos.X + fx.Pos.Y) & 1) == 0 ? 14f : -14f;
            V2 d = to - from, side = d.LengthSq > 1f ? d.Normalized().Orthogonal() : new V2(0f, 1f);
            VgThrown(u =>
            {
                float s = Mathf.Sin(MathX.Pi * Mathf.Clamp01(u));
                V2 at = from + d * Mathf.Clamp01(u) + side * (s * bow);
                return new Vector3(at.X, at.Y, 30f + s * 14f);
            }, Mathf.Clamp01(fx.T / fx.Dur), 0f, fx.T, glow, 0.011f / Mathf.Max(0.05f, fx.Dur));
        }

        /// The shield flying: spinning flat, a ribbon of light behind it. `path` by `t`; `step` of t a ribbon piece.
        void VgThrown(System.Func<float, Vector3> path, float t, float from, float clock, bool glow, float step = 0.011f)
        {
            Vector3 head = path(t);
            V2 c = new V2(head.x, head.y);
            if (!glow)
            {
                wpHot = new Rgba(1f, 0.86f, 0.46f, 0.85f);
                WpLoose("VowShield", c, clock * 24f, head.z, 1f, 1.2f, 0f, 3.2f);
                wpHot = default(Rgba);
            }
            EfBegin(c, head.z);
            if (glow)
                EfPuff(c, head.z, 24f, VfGold.WithAlpha(0.65f));
            Vector3 was = head;
            for (int i = 1; i <= 12; i++)
            {
                float s = t - step * i;
                if (s < from)
                    break;
                Vector3 q = path(s);
                float k = 1f - i / 13f;
                Rgba col = glow ? VfGold : VfWarm;
                EfBar(was, q, (glow ? 16f : 7f) * k, (glow ? 14f : 6f) * k, col.WithAlpha((glow ? 0.28f : 0.8f) * k), col.WithAlpha((glow ? 0.24f : 0.7f) * k));
                was = q;
            }
            EfEnd();
        }

        /// A ring of light going out from a point, a few px up.
        void VgRing(Vector3 w, float a, float r, Rgba col, bool glow)
        {
            if (a < 0f || a > 0.34f)
                return;
            V2 c = new V2(w.x, w.y);
            float u = a / 0.34f;
            EfBegin(c, w.z);
            if (glow)
                EfPuff(c, w.z, r * 1.2f, col.WithAlpha(0.5f * (1f - u)));
            else
            {
                EfWave(c, r * (0.3f + 0.9f * KnUp(u)), 9f * (1f - u) + 1f, col.WithAlpha(0.9f * (1f - u)), 32, 0f, MathX.Tau, 0.6f, w.z);
                EfWave(c, r * (0.2f + 0.7f * KnUp(u)), 4f * (1f - u) + 1f, VfWhite.WithAlpha(0.9f * (1f - u)), 32, 0f, MathX.Tau, 0.6f, w.z);
            }
            EfEnd();
        }

        /// A wave going out along the floor to `r`.
        void VgWave(Vector3 w, float a, float r, Rgba col, bool glow)
        {
            if (a < 0f || a > 0.45f)
                return;
            float u = a / 0.45f, rr = r * KnUp(u);
            V2 c = new V2(w.x, w.y);
            EfBegin(c, 8f);
            if (glow)
                EfWave(c, rr, 28f * (1f - u), col.WithAlpha(0.45f * (1f - u)), 56, 0f, MathX.Tau, 0.2f);
            else
            {
                EfWave(c, rr, 22f * (1f - u) + 2f, col.WithAlpha(0.9f * (1f - u)), 56, 0f, MathX.Tau, 0.4f);
                EfWave(c, rr * 0.95f, 8f * (1f - u) + 1f, VfWhite.WithAlpha(0.85f * (1f - u)), 56, 0f, MathX.Tau, 0.2f);
            }
            EfEnd();
        }

        /// What a blow into the floor throws up: cracks lit for a moment, dust rolling out, motes.
        void VgSlamDebris(V2 c, float a, float r, Rgba col, int seed, bool glow)
        {
            if (a > 1.1f)
                return;
            float cool = Mathf.Clamp01(1f - (a - 0.5f) / 0.6f), grow = Mathf.Clamp01(a / 0.09f);
            if (!glow)
                for (int i = 0; i < 8; i++)
                {
                    float g = i * MathX.Tau / 8f + 0.3f * EfNoise(seed + i), len = Mathf.Min(70f, r * 0.7f) * (0.75f + 0.3f * EfNoise(seed + i * 5)) * grow;
                    V2 was = c;
                    for (int k = 1; k <= 3; k++)
                    {
                        V2 n = c + V2.FromAngle(g + 0.18f * EfNoise(seed + i * 9 + k)) * (len * k / 3f);
                        Line(was, n, 3.4f * (1f - 0.7f * k / 3f), new Rgba(0.03f, 0.03f, 0.05f, 0.8f * cool));
                        if (a < 0.6f)
                            Line(was, n, 1.6f * (1f - 0.7f * k / 3f), col.WithAlpha(1f - a / 0.6f));
                        was = n;
                    }
                }
            if (glow)
                return;
            EfBegin(c, 6f);
            float spread = Mathf.Min(r, 100f);
            for (int i = 0; i < 12; i++)
            {
                float g = i * MathX.Tau / 12f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / (0.6f + 0.2f * EfNoise(seed + i)));
                if (v < 1f)
                    EfPuff(c + V2.FromAngle(g) * (spread * (0.3f + 0.7f * KnUp(v))), 4f + 14f * v, 6f + 9f * v, VfDust.WithAlpha(0.26f * (1f - v)));
            }
            for (int i = 0; i < 16; i++)
            {
                float g = i * MathX.Tau / 16f + 0.4f * EfNoise(seed + i * 7), v = a / 0.8f;
                if (v >= 1f)
                    continue;
                EfBall(c + V2.FromAngle(g) * (spread * (0.35f + 0.6f * KnUp(v))), 6f + (40f + 30f * EfNoise(seed + i * 3)) * KnUp(v), 1.9f * (1f - v), VfWarm.WithAlpha(1f - v), 6);
            }
            EfEnd();
        }

        /// The Vow Lance: a spear of light run out down the aim, rings left along it.
        void VgLance(Vector3 from, Vector3 to, float a, bool glow)
        {
            if (a > 0.5f)
                return;
            float u = KnUp(Mathf.Clamp01(a / 0.07f)), fade = 1f - Mathf.Clamp01((a - 0.2f) / 0.3f), pulse = 1f + 0.5f * (1f - Mathf.Clamp01(a / 0.14f));
            Vector3 p = from, q = Vector3.Lerp(from, to, u), d = (to - p).normalized, s = new Vector3(-d.y, d.x, 0f).normalized;
            for (int seg = 0; seg < 10; seg++)
            {
                Vector3 a0 = Vector3.Lerp(p, q, seg / 10f), a1 = Vector3.Lerp(p, q, (seg + 1) / 10f);
                float wide = Mathf.Lerp(0.55f, 1f, seg / 9f) * fade;
                EfBegin(new V2(a1.x, a1.y), a1.z);
                if (glow)
                    EfBar(a0, a1, 40f * wide * pulse, 40f * wide * pulse, VfGold.WithAlpha(0.3f * fade), VfGold.WithAlpha(0.3f * fade));
                else
                {
                    EfBar(a0, a1, 24f * wide * pulse, 24f * wide * pulse, VfGold.WithAlpha(0.5f * fade), VfGold.WithAlpha(0.5f * fade));
                    EfBar(a0, a1, 12f * wide, 12f * wide, VfWarm.WithAlpha(0.85f * fade), VfWarm.WithAlpha(0.85f * fade));
                    EfBar(a0, a1, 4.6f * fade, 4.6f * fade, VfWhite.WithAlpha(fade), VfWhite.WithAlpha(fade));
                }
                EfEnd();
            }
            V2 head = new V2(q.x, q.y);
            EfBegin(head, q.z);
            if (glow)
                EfPuff(head, q.z, 44f * fade, VfWarm.WithAlpha(0.8f * fade));
            else
            {
                EfBar(q - d * 6f, q + d * 26f, 26f * fade, 0.3f, VfWhite.WithAlpha(fade), VfGold.WithAlpha(0f));
                for (int side = -1; side <= 1; side += 2)
                    EfBar(q - d * 16f + s * (16f * side), q + d * 6f, 5f * fade, 0.3f, VfWarm.WithAlpha(fade), VfWarm.WithAlpha(fade * 0.3f));
            }
            EfEnd();
            if (glow)
                return;
            for (int k = 0; k < 4; k++)
            {
                float v = (a - 0.03f - 0.035f * k) / 0.3f;
                if (v < 0f || v >= 1f)
                    continue;
                Vector3 at = Vector3.Lerp(p, to, 0.18f + 0.22f * k), was = Vector3.zero;
                EfBegin(new V2(at.x, at.y), at.z);
                float rr = 9f + 24f * KnUp(v);
                for (int j = 0; j <= 20; j++)
                {
                    float g = j * MathX.Tau / 20f;
                    Vector3 n = at + s * (Mathf.Cos(g) * rr) + new Vector3(0f, 0f, Mathf.Sin(g) * rr);
                    if (j > 0)
                        EfBar(was, n, 2.6f * (1f - v), 2.6f * (1f - v), VfWarm.WithAlpha(1f - v), VfWarm.WithAlpha(1f - v));
                    was = n;
                }
                EfEnd();
            }
        }

        /// The Halo: a ring of light gathered overhead (`charge` s ago), falling and spreading to its reach (`drop` s ago).
        void VgHaloLight(V2 c, float charge, float drop, bool glow)
        {
            float r, z, k;
            if (drop < 0f)
            {
                float u = Mathf.Clamp01(charge / 0.16f);
                r = 12f + 22f * KnUp(u);
                z = 96f;
                k = u;
            }
            else
            {
                float u = Mathf.Clamp01(drop / 0.34f);
                r = 34f + (VowguardMotion.HaloR - 34f) * KnUp(u);
                z = 96f * Mathf.Max(0f, 1f - u * 2f) + 4f;
                k = 1f - Mathf.Clamp01((drop - 0.3f) / 0.2f);
            }
            if (k <= 0f)
                return;
            const int n = 48;
            float turn = Time.time * 1.5f;
            for (int i = 0; i < n; i++)
            {
                float g = i * MathX.Tau / n + turn, g2 = (i + 1) * MathX.Tau / n + turn;
                Vector3 p = new Vector3(c.X + Mathf.Cos(g) * r, c.Y + Mathf.Sin(g) * r, z), q = new Vector3(c.X + Mathf.Cos(g2) * r, c.Y + Mathf.Sin(g2) * r, z);
                EfBegin(new V2(p.x, p.y), z);
                if (glow)
                    EfBar(p, q, 15f, 15f, VfGold.WithAlpha(0.3f * k), VfGold.WithAlpha(0.3f * k));
                else
                {
                    EfBar(p, q, 5f, 5f, VfGold.WithAlpha(0.95f * k), VfGold.WithAlpha(0.95f * k));
                    if (i % 4 == 0)
                        EfBar(p, p + new Vector3(0f, 0f, 11f), 2.6f, 0.3f, VfWhite.WithAlpha(k), VfWarm.WithAlpha(0f));
                }
                EfEnd();
            }
            if (drop >= 0f)
                VgWave(new Vector3(c.X, c.Y, 2f), drop, VowguardMotion.HaloR + 10f, Game.VgJade, glow);
        }

        /// Rampart: the shield driven in ahead, the crescent of light it throws up, and the shards as it ends.
        void VgWallLight(Effect fx, bool glow)
        {
            const float Burst = 0.35f;
            V2 o = fx.Pos, dir = V2.FromAngle((fx.Pos2 - fx.Pos).Angle), apex = fx.Pos2;
            float a = fx.T, left = fx.Dur - fx.T, rise = KnUp(Mathf.Clamp01(a / 0.18f));
            if (a < 0.5f && !glow)
            {
                float land = Mathf.Clamp01(a / 0.1f), bounce = 1f + 0.18f * Mathf.Sin(a * 40f) * Mathf.Exp(-a * 14f);
                wpHot = new Rgba(1f, 0.82f, 0.4f, 0.5f);
                WpLoose("VowShield", apex, 0.85f, 17f + 26f * (1f - land), 1f - Mathf.Clamp01((a - 0.35f) / 0.15f), 2.5f * bounce);
                wpHot = default(Rgba);
            }
            if (left <= Burst)
            {
                VgShards(o, dir, 1f - left / Burst, glow);
                return;
            }
            const int n = 34;
            float half = VowguardMotion.WallHalf, r = VowguardMotion.WallR, aim = dir.Angle;
            System.Func<int, Vector3> foot = i =>
            {
                V2 at = o + V2.FromAngle(aim - half + 2f * half * i / n) * r;
                return new Vector3(at.X, at.Y, 1f);
            };
            System.Func<int, float> high = i =>
            {
                float e = Mathf.Abs(2f * i / n - 1f);
                return 66f * rise * (1f - 0.35f * e * e);
            };
            float shim = 0.85f + 0.15f * Mathf.Sin(a * 9f);
            for (int i = 0; i <= n; i++)
            {
                Vector3 b = foot(i), top = new Vector3(b.x, b.y, high(i));
                EfBegin(new V2(b.x, b.y), 30f);
                if (glow)
                    EfBar(b, top, 12f, 7f, VfGold.WithAlpha(0.07f * shim), VfGold.WithAlpha(0.02f));
                else
                {
                    EfBar(b, top, 7f, 7f, VfGold.WithAlpha(0.13f * shim), VfWarm.WithAlpha(0.24f * shim));
                    if (i % 4 == 1)
                        EfBar(b, top, 1.8f, 1.4f, VfWarm.WithAlpha(0.8f), VfWhite.WithAlpha(0.8f));
                    if (i < n)
                    {
                        Vector3 b2 = foot(i + 1);
                        foreach (float f in new[] { 0.36f, 1f })
                        {
                            Rgba col = f == 1f ? VfWhite.WithAlpha(0.95f) : VfWarm.WithAlpha(0.6f);
                            EfBar(new Vector3(b.x, b.y, high(i) * f), new Vector3(b2.x, b2.y, high(i + 1) * f), f == 1f ? 3.6f : 1.4f, f == 1f ? 3.6f : 1.4f, col, col);
                        }
                    }
                }
                EfEnd();
                if (!glow && i < n)
                {
                    Vector3 b2 = foot(i + 1);
                    V2 p = new V2(b.x, b.y), q = new V2(b2.x, b2.y);
                    Line(p, q, 9f, VfDeep.WithAlpha(0.3f * rise));
                    Line(p, q, 3f, VfGold.WithAlpha(0.95f * rise));
                }
            }
        }

        /// The wall breaking up: shards of light thrown forward.
        void VgShards(V2 o, V2 dir, float u, bool glow)
        {
            V2 side = dir.Orthogonal();
            for (int i = 0; i < 22; i++)
            {
                float y = EfNoise(i * 13 + 3) * 76f, speed = 90f + 90f * Mathf.Abs(EfNoise(i * 5 + 1));
                float x = VowguardMotion.WallR - 12f + speed * KnUp(u) * 0.5f, z = 24f * Mathf.Abs(EfNoise(i * 7)) + 8f + 30f * Mathf.Sin(MathX.Pi * u) * Mathf.Abs(EfNoise(i * 11));
                V2 at = o + dir * x + side * (y * (1f + 0.3f * u)), back = at - dir * (16f * (1f - u));
                Vector3 p = new Vector3(at.X, at.Y, z);
                EfBegin(at, z);
                if (glow)
                    EfPuff(at, z, 9f * (1f - u), VfGold.WithAlpha(0.5f * (1f - u)));
                else
                    EfBar(new Vector3(back.X, back.Y, z), p, 0.4f, 6.4f * (1f - u), VfGold.WithAlpha(0f), (i % 3 == 0 ? VfWhite : VfWarm).WithAlpha(1f - u));
                EfEnd();
            }
        }
    }
}
