using UnityEngine;

namespace Arena
{
    /// The Lifeline Tether's Live Wire in the 3D view (rules: Core/LifelineTether.cs; the reel on its shoulder and the body under it: MountMoves.cs): a real cable that sags and trails behind
    /// whoever runs with it, beads of healing running down it; enemies it touches get a jolt off it; and it swings as a jump rope, the body turning it.
    public partial class ArenaApp
    {
        const int WrSeg = 26;
        static readonly Rgba WrGreen = new Rgba(0.4f, 1f, 0.62f), WrSkin = new Rgba(0.1f, 0.3f, 0.2f);
        readonly Vector3[] wrAt = new Vector3[WrSeg + 1];

        /// s into its jump rope, or -1.
        float WrRope(Player p)
        {
            foreach (var fx in FxOf(FxKind.Calling))
                if (Mathf.RoundToInt(fx.Pos2.Y) == Game.CallRope && Mathf.RoundToInt(fx.Pos2.X) == p.Id && fx.T < Game.RopeTurn * Game.RopeTurns && Mathf.RoundToInt(fx.Radius) == p.TetherTo)
                    return fx.T;
            return -1f;
        }

        static float WrWide(float rope) => rope < 0f ? 0f : KtSoft(rope / 0.16f) * (1f - KtSoft((rope - Game.RopeTurn * Game.RopeTurns + 0.16f) / 0.16f));

        static float WrPhase(float rope) => rope < 0f ? 0f : MathX.Tau * rope / Game.RopeTurn;

        /// From MtOf, once a frame: the reel, and the cable's middle trailing behind.
        void WrStep(Player p, CwMount m, float now, float dt)
        {
            float rope = WrRope(p), wide = WrWide(rope), ph = WrPhase(rope);
            m.Heat = wide;
            int lows = rope < 0f ? 0 : Mathf.Min(Game.RopeTurns, Mathf.FloorToInt(rope / Game.RopeTurn + 0.55f));
            if (lows > m.Lows)
                MtJolt(m, p, V2.FromAngle(p.MountAim), 0.9f);  // (each turn's low point pulls it down and round)
            m.Lows = lows;
            m.Off = new Vector3(0f, 3.5f * Mathf.Sin(ph), 3.5f * Mathf.Cos(ph)) * wide;
            Vector3 mid = m.At;
            float was = m.Turn;
            if (p.TetherTo != 0 && game.Players.TryGetValue(p.TetherTo, out var q))
            {
                mid = (m.At + Cw3(q.Disp, 27f)) * 0.5f;
                m.Turn = (q.Disp - p.Disp).Length;
            }
            m.Spin += (m.Turn - was) * 0.12f + 1.2f * dt;  // (it pays out and winds in)
            m.Hub = Vector3.Lerp(m.Hub, mid, 1f - Mathf.Exp(-6f * dt));
            if ((m.Hub - mid).magnitude > 90f)
                m.Hub = mid;
        }

        /// The cable, `u` (0-1) along it, in a rope's turn `rope` s in (under 0: none).
        static Vector3 WrSpot(Vector3 a, Vector3 b, Vector3 drag, float u, float rope)
        {
            float h = 4f * u * (1f - u), w = WrWide(rope), ph = WrPhase(rope);
            V2 way = Cw2(b - a).Normalized();
            Vector3 q = Vector3.Lerp(a, b, u) + drag * (h * (1f - w)) + new Vector3(0f, 0f, -7f * h * (1f - w));
            q += Cw3(new V2(-way.Y, way.X) * (Mathf.Sin(ph) * Game.RopeWide * h * w), (Mathf.Cos(ph) * 44f + 16f) * h * w);
            q.z = Mathf.Max(1.5f, q.z);
            return q;
        }

        bool WrEnds(Player p, CwMount m, out Vector3 a, out Vector3 b, out Vector3 drag, out Player q)
        {
            a = b = drag = Vector3.zero;
            if (p.TetherTo == 0 || !game.Players.TryGetValue(p.TetherTo, out q))
            {
                q = null;
                return false;
            }
            V2 way = (q.Disp - p.Disp).Normalized();
            a = m.At + Cw3(way * 8f, 0f); b = Cw3(q.Disp - way * 6f, q.Downed ? 8f : 27f);
            drag = m.Hub - (m.At + Cw3(q.Disp, 27f)) * 0.5f;
            drag.z = 0f;
            return true;
        }

        void WrDraw(Player p, float now, bool glow)
        {
            var m = MtOf(p);
            if (!WrEnds(p, m, out Vector3 a, out Vector3 b, out Vector3 drag, out var q))
                return;
            float rope = WrRope(p), w = WrWide(rope), hot = Mathf.Max(0.25f, w);
            Rgba col = q.Downed ? CwAmber : WrGreen, live = col.Mix(CwWhite, 0.3f * hot);
            int beat = Mathf.FloorToInt(now * 18f);
            V2 mid = Cw2((a + b) * 0.5f);
            if (!glow)
            {
                EfBegin(mid, 1f); EfDown();
                V2 floor = Cw2(a);
                for (int i = 1; i <= 16; i++)
                {
                    V2 c = Cw2(WrSpot(a, b, drag, i / 16f, rope));
                    Line(floor, c, 13f, col.WithAlpha(0.1f));
                    floor = c;
                }
                for (int j = 0; j < Game.RopeTurns && rope >= 0f; j++)  // (burnt where each turn came down)
                {
                    float low = Game.RopeTurn * (j + 0.5f), u = 1f - KtSoft((rope - low - 0.05f) / 0.5f);
                    if (rope < low || u <= 0f)
                        continue;
                    floor = Cw2(a);
                    for (int i = 1; i <= 16; i++)
                    {
                        V2 c = Cw2(WrSpot(a, b, drag, i / 16f, low));
                        Line(floor, c, 8f, BtInk.WithAlpha(0.45f * u)); Line(floor, c, 2.6f, WrGreen.WithAlpha(u));
                        floor = c;
                    }
                }
                EfUp(); EfEnd();
            }
            for (int i = 0; i <= WrSeg; i++)
                wrAt[i] = WrSpot(a, b, drag, i / (float)WrSeg, rope);
            EfBegin(mid, 24f);
            if (glow)
                for (int i = 1; i < WrSeg; i += 2)
                    EfPuff(Cw2(wrAt[i]), wrAt[i].z, 13f + 9f * hot, col.WithAlpha(0.13f + 0.16f * hot));
            else
            {
                for (int g = 7; g >= 1 && w > 0.05f; g--)  // (the turn it has just come through)
                {
                    float s = rope - 0.011f * g, k = (1f - g / 8f) * w;
                    if (s < 0f)
                        continue;
                    Vector3 was = a;
                    for (int i = 2; i <= WrSeg; i += 2)
                    {
                        Vector3 at = WrSpot(a, b, drag, i / (float)WrSeg, s);
                        EfStick(was, at, 6f, 6f, col.WithAlpha(0.28f * k), col.WithAlpha(0.28f * k));
                        was = at;
                    }
                }
                for (int i = 0; i < WrSeg; i++)
                {
                    EfStick(wrAt[i], wrAt[i + 1], 6f, 6f, WrSkin, WrSkin);
                    EfStick(wrAt[i], wrAt[i + 1], 3.6f, 3.6f, live, live);
                    EfStick(wrAt[i], wrAt[i + 1], 1.3f, 1.3f, CwWhite, CwWhite);
                }
            }
            EfEnd();
            for (int i = 0; i < 5; i++)  // what it heals with, on its way
            {
                Vector3 at = WrSpot(a, b, drag, MathX.Fmod(now * 1.5f + i * 0.2f, 1f), rope);
                CwLight(at, 12f, col, 0.35f, glow);
                if (!glow)
                    CwPuff(at, 4.4f, CwWhite.Mix(col, 0.3f));
            }
            for (int i = 0; i < 3; i++)
            {
                Vector3 at = wrAt[1 + (beat * 7 + i * 6) % (WrSeg - 1)];
                BtZap(at, at + new Vector3(18f * EfNoise(i + beat), 18f * EfNoise(i * 3 + beat), 13f * EfNoise(i * 9 + beat)), 1.2f, col, 0.4f + 0.5f * w, i, glow);
            }
            for (int j = 0; j < Game.RopeTurns && rope >= 0f && !glow; j++)
            {
                float low = Game.RopeTurn * (j + 0.5f);
                if (rope >= low && rope < low + 0.3f)
                    for (int i = 4; i < WrSeg - 3; i += 3)
                    {
                        Vector3 at = WrSpot(a, b, drag, i / (float)WrSeg, low);
                        CwSparks(new Vector3(at.x, at.y, 2f), (b.y - a.y > 0f ? 0f : MathX.Pi) + 1.57f, 1.4f, 6, 170f, rope - low, 0.3f, WrGreen, i * 7 + j, 130f);
                    }
            }
        }

        /// A jolt off the cable into who it has touched.
        void WrMoment(Effect fx, bool glow)
        {
            float a = fx.T;
            if (Mathf.RoundToInt(fx.Pos2.Y) != Game.CallWire || a > 0.3f)
                return;
            int seed = (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f) % 9973;
            V2 on = game.Enemies.TryGetValue(Mathf.RoundToInt(fx.Radius), out var e) ? e.Disp : fx.Pos;
            Vector3 c = Cw3(on, 24f), from = c;
            if (game.Players.TryGetValue(Mathf.RoundToInt(fx.Pos2.X), out var p) && MtFigure(p) && WrEnds(p, MtOf(p), out Vector3 x, out Vector3 y, out Vector3 drag, out _))
            {
                float rope = WrRope(p), best = 1e9f;
                for (int i = 0; i <= WrSeg; i++)
                {
                    Vector3 q = WrSpot(x, y, drag, i / (float)WrSeg, rope);
                    if ((q - c).sqrMagnitude < best)
                    {
                        best = (q - c).sqrMagnitude; from = q;
                    }
                }
            }
            for (int i = 0; i < 2; i++)
                BtZap(from, c + new Vector3(8f * EfNoise(seed + i), 8f * (i * 2 - 1), 8f * (i * 2 - 1)), 2.4f, WrGreen, 1f - a / 0.3f, seed + i, glow);
            CwLight(c, 26f, WrGreen, 0.5f * (1f - a / 0.3f), glow);
            if (!glow)
                CwSparks(c, 0f, 3.1f, 8, 190f, a, 0.28f, WrGreen, seed, 120f);
        }
    }
}
