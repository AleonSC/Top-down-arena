using UnityEngine;

namespace Arena
{
    /// The Kusarigama drawn flat (Visual effects off, or the retired top-down view): the sickle, the chain and the weight wherever the player's state has them
    /// (Core/Kusarigama.cs), with a plain arc for the cuts. The 3D figure's is Views/Models/KusariMoves.cs, which has the ends' flights both use.
    public partial class ArenaApp
    {
        static readonly Rgba KusariLilac = Game.KusariColor;
        static readonly Rgba KusariSteel = new Rgba(0.77f, 0.78f, 0.84f), KusariIron = new Rgba(0.23f, 0.235f, 0.3f), KusariWood = new Rgba(0.43f, 0.31f, 0.18f);
        const float KusariHangs = -19f;  // how far under the hand the weight hangs

        /// Its weight is off the hand now.
        bool KusariFlies(Player p) => KsWeightAt(p, p.KusariMove, p.KusariT, Vector3.zero, Vector3.zero, out _);

        void DrawKusarigama(Player p)
        {
            if (p.Downed || p.KusariMove == 0 || KsOn(p))
                return;
            float t = p.KusariT;
            KtAxes(p.KusariAim, out V2 dir, out V2 side);
            V2 o = p.Disp;
            var hand = new Vector3(14f, 6f, 28f);
            if (KsSickleAt(p, p.KusariMove, t, hand, out Vector3 s))
            {
                V2 at = o + dir * s.x + side * s.y;
                DrawKusariChain(o + dir * hand.x + side * hand.y, at, 0f, 1f);
                DrawKusariSickle(at, p.KusariAim + KsSpin(p.KusariMove, t), 1f, 1f);
            }
            var hang = new Vector3(10f, -14f, 14f);
            if (KsWeightAt(p, p.KusariMove, t, hang, new Vector3(Game.KusariSlamAhead, 0f, 7f), out Vector3 w))
            {
                V2 at = o + dir * w.x + side * w.y;
                DrawKusariChain(o + dir * hang.x + side * hang.y, at, 0f, 1f);
                DrawKusariWeight(at, 1f, game.AnimT * 14f, 0f);
            }
            float hit = Game.KusariPieces[p.KusariMove].Strike, a = 1f - Mathf.Abs(t - hit) / 0.14f;
            if (a <= 0f)
                return;
            Rgba col = KusariLilac.WithAlpha(0.8f * a);
            if (p.KusariMove == Game.KusariCut || p.KusariMove == Game.KusariBackhand)
                Arc(o, game.KusariCutFar(p), 6f, col, 24, p.KusariAim - Game.KusariCutArc * MathX.Pi / 360f, Game.KusariCutArc * MathX.Pi / 180f);
            else if (p.KusariMove == Game.KusariSlam && t >= hit)
                Arc(o + dir * Game.KusariSlamAhead, game.KusariCrater(p), 5f, col, 40);
            else if (p.KusariMove == Game.KusariChop && t >= hit)
                Arc(o + dir * Game.KusariChopAhead, Game.KusariChopRadius, 5f, col, 32);
        }

        /// A blow of it on an enemy: sparks (the 3D view's are KusariMoves.cs's, KsStrike).
        void DrawKusariHitFx(Effect fx, float f)
        {
            if (!Ef3D && fx.T < 0.15f)
                Circle(fx.Pos, 8f * (1f - fx.T / 0.15f), KusariLilac.WithAlpha(0.8f), 10);
        }

        /// The chain: links from a to b, alternating face-on (rings) and edge-on (bars), sagging `sag` px at the middle.
        void DrawKusariChain(V2 a, V2 b, float sag, float alpha)
        {
            V2 to = b - a;
            float len = to.Length;
            if (len < 2f || alpha <= 0f)
                return;
            V2 n = to.Orthogonal() / len;
            int count = Mathf.Max(3, Mathf.RoundToInt(len / 6.5f));
            var dark = new Rgba(0.08f, 0.08f, 0.12f, 0.75f * alpha);
            V2 prev = a;
            for (int i = 1; i <= count; i++)
            {
                float f = (float)i / count;
                V2 pt = a + to * f + n * (sag * 4f * f * (1f - f));
                V2 mid = (prev + pt) * 0.5f, d = (pt - prev).Normalized();
                if (i % 2 == 1)
                {
                    Arc(mid, 2.6f, 2.6f, dark, 8);
                    Arc(mid, 2.6f, 1.3f, KusariSteel.WithAlpha(alpha), 8);
                }
                else
                    Line(mid - d * 3.2f, mid + d * 3.2f, 1.7f, KusariSteel.WithAlpha(0.9f * alpha));
                prev = pt;
            }
        }

        /// The kama: a wooden grip pointing back along `ang`, the blade hooking off its end the way it sweeps (`s` = +1 for a sweep
        /// toward larger angles).
        void DrawKusariSickle(V2 at, float ang, float s, float alpha)
        {
            if (alpha <= 0f)
                return;
            V2 d = V2.FromAngle(ang), sd = d.Orthogonal() * -s;
            Line(at - d * 16f, at, 4f, KusariWood.WithAlpha(alpha));
            Line(at - d * 14f, at - d * 11f, 4.4f, new Rgba(0.24f, 0.17f, 0.12f, alpha));
            V2 b0 = at - sd * 1.5f, tip = at + sd * 18f - d * 5f, cOut = at + d * 11f + sd * 8f, cIn = at + d * 4f + sd * 7f;
            const int N = 8;
            SetColor(new Rgba(0.59f, 0.61f, 0.69f, alpha));
            V2 po = b0, pi = at;
            for (int i = 1; i <= N; i++)
            {
                float u = (float)i / N;
                V2 qo = Bez(b0, cOut, tip, u), qi = Bez(at, cIn, tip, u);
                Quad(po, qo, qi, pi);
                po = qo;
                pi = qi;
            }
            po = b0;
            for (int i = 1; i <= N; i++)
            {
                V2 qo = Bez(b0, cOut, tip, (float)i / N);
                Line(po, qo, 1.3f, Rgba.White.WithAlpha(0.85f * alpha));
                po = qo;
            }
            Circle(at, 2.2f, new Rgba(0.24f, 0.24f, 0.3f, alpha), 8);
        }

        static V2 Bez(V2 a, V2 c, V2 b, float u) => a * ((1f - u) * (1f - u)) + c * (2f * u * (1f - u)) + b * (u * u);

        /// The weight: a small iron fundo with a ring. `primed` (0-1): a lilac glow when the next press slams it.
        void DrawKusariWeight(V2 at, float alpha, float spin, float primed)
        {
            if (primed > 0f)
            {
                GlowDisc(at, 22f, KusariLilac, 0.45f * primed * alpha);
                Arc(at, 9.5f, 1.6f, KusariLilac.WithAlpha(0.9f * primed * alpha), 16);
            }
            Circle(at + new V2(2f, 3f), 7.5f, new Rgba(0f, 0f, 0f, 0.35f * alpha), 12);
            Circle(at, 7f, new Rgba(0.78f, 0.8f, 0.87f, alpha), 14);
            Circle(at, 5.8f, KusariIron.WithAlpha(alpha), 14);
            Circle(at + new V2(-2.2f, -2.2f), 1.8f, Rgba.White.WithAlpha(0.75f * alpha), 6);
            Arc(at + V2.FromAngle(spin) * 7f, 2.2f, 1.4f, KusariSteel.WithAlpha(alpha), 8);
        }
    }
}
