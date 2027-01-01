using UnityEngine;

namespace Arena
{
    /// The Healer Knight's Censer, held and swung (Docs/CenserRework.md; the rules: Core/Censer.cs). Drawing only, with Visual effects on.
    ///   - On a figure its haft goes in the right hand and the move's clip does the rest (Views/Models/CenserMoves.cs: the body, the chain and the head, the smoke,
    ///     heals, Lifeline and the hits); otherwise the same poses (CenserMotion) seen from above.
    ///   - Four pips over the head for the chain, an Ember flame under the feet for each Ember, and under your own feet a ring filling as Lifeline comes back.
    public partial class ArenaApp
    {
        static readonly Rgba CenserBronze = new Rgba(0.54f, 0.37f, 0.13f), CenserDark = new Rgba(0.18f, 0.11f, 0.03f), CenserLid = new Rgba(0.93f, 0.78f, 0.45f),
            CenserGlow = new Rgba(1f, 0.81f, 0.43f), CenserEmber = new Rgba(1f, 0.59f, 0.24f), CenserChain = new Rgba(0.89f, 0.76f, 0.48f),
            CenserGold = new Rgba(0.95f, 0.8f, 0.45f), CenserArmDark = new Rgba(0.16f, 0.12f, 0.05f);

        static int CnMoveOf(Effect fx) => fx.Kind == FxKind.CenserLifeline ? (int)CnMove.Lifeline : Mathf.RoundToInt(fx.Radius) % 10;
        static int CnOwnerOf(Effect fx) => fx.Kind == FxKind.CenserLifeline ? Mathf.RoundToInt(fx.Radius) % 1000 : Mathf.RoundToInt(fx.Radius) / 10;

        /// How far into its own line a move is (s: CenserMotion's times, at any fire rate), and past its end on real time.
        static float CnShown(Effect fx, CenserMotion.Move m) => StepShown(fx, m.Len, Game.CnFxTail);

        /// The ally a Lifeline has hold of (null: nobody, it went to the cursor).
        Player CnHauled(Effect fx)
        {
            int id = Mathf.RoundToInt(fx.Radius) / 1000 - 1;
            return id >= 0 && game.Players.TryGetValue(id, out var ally) ? ally : null;
        }

        /// The move `p` is in (or has just been in), its newest; null: none, or the parry took it back (a Lifeline comes home all the same).
        Effect CnPlaying(Player p, out CenserMotion.Move move)
        {
            Effect best = null;
            for (int k = 0; k < 2; k++)
            {
                var kind = k == 0 ? FxKind.CenserStep : FxKind.CenserLifeline;
                foreach (var fx in FxOf(kind))
                    if (fx.Kind == kind && fx.T < fx.Dur && CnOwnerOf(fx) == p.Id && (best == null || fx.T <= best.T))
                        best = fx;
            }
            move = best == null ? null : CenserMotion.Of(CnMoveOf(best));
            return move == null || p.Parrying && move.Id != CnMove.Lifeline ? null : best;
        }

        /// The Censer in hand, for one player (from the player loop, after the body).
        void DrawCenser(Player p, float t)
        {
            if (!fxOn || p.Weapon.Id != WeaponId.Censer || p.Downed)
                return;
            if (KmOn(p) && WpPose(p.Disp, 1f, "CenserHaft", p))  // the haft in the right hand: the clip has the rest (CenserMoves.cs)
            {
                V2 dir = V2.FromAngle(p.Aim), right = p.Disp + dir * 14f + new V2(-dir.Y, dir.X) * 9f;
                WpAdd("CenserHaft", right, dir);
                WpArm(1, right, dir);
                WpArm(-1, p.Disp, dir);
                WpDone();
            }
            else
                DrawCenserFlat(p, t);
            DrawCenserHud(p, t);
        }

        /// From above: both arms, the haft, the chain straight to the head, and a short trail while it can hit.
        void DrawCenserFlat(Player p, float t)
        {
            var fx = CnPlaying(p, out var m);
            float s = fx == null ? 0f : CnShown(fx, m), far = game.CenserFar(p);
            V2 o = p.Disp, head = CenserFlatHead(p, fx, m, s, far), dir = V2.FromAngle(p.Aim);
            V2 along = (head - o).IsZero ? dir : (head - o).Normalized(), grip = o + dir * 12f + along * 8f;
            if (m != null)
                for (int i = 1; i <= 12; i++)
                {
                    float a = s - 0.008f * (i - 1), b = s - 0.008f * i, k = Sq(1f - (i - 1f) / 12f);
                    if (b >= m.From - 0.05f && a <= m.To + 0.05f)
                        Line(CenserFlatHead(p, fx, m, a, far), CenserFlatHead(p, fx, m, b, far), 9f * k, CenserGlow.WithAlpha(0.4f * k));
                }
            for (int k = -1; k <= 1; k += 2)
            {
                V2 from = o + new V2(-dir.Y, dir.X) * (11.5f * k), hand = k > 0 ? grip : o + dir * 15f - new V2(-dir.Y, dir.X) * 9f;
                Line(from, hand, 8f, CenserArmDark);
                Line(from, hand, 5.4f, p.Def.Color);
                Circle(from, 5.6f, CenserGold, 12);
                Circle(hand, 4.4f, new Rgba(0.72f, 0.56f, 0.34f), 12);
            }
            Line(grip - along * 6f, grip + along * 8f, 3f, CenserGold);
            Line(grip + along * 8f, head, 2.6f, CenserDark);
            Line(grip + along * 8f, head, 1.3f, CenserChain);
            Circle(head, 20f, CenserGlow.WithAlpha(0.14f), 16);
            Polygon(head, 10.4f, 8, t * 0.8f, CenserDark);
            Polygon(head, 9f, 8, t * 0.8f, CenserBronze);
            Circle(head, 4.8f, CenserLid, 12);
        }

        V2 CenserFlatHead(Player p, Effect fx, CenserMotion.Move m, float s, float far)
        {
            var b = CenserMotion.Rest;
            if (m != null)
            {
                var at = m.HeadAt(s);
                float back = Mathf.Clamp01((s - m.Len) / Game.CnFxTail);
                b.Deg = at.Deg + (b.Deg + 360f * Mathf.Round((at.Deg - b.Deg) / 360f) - at.Deg) * back;
                b.Out = Mathf.Lerp(at.Out, b.Out, back);
            }
            V2 q = p.Disp + V2.FromAngle(p.Aim + b.Deg * Mathf.Deg2Rad) * (b.Out * far);
            if (m != null && m.Id == CnMove.Lifeline)
                q += (CnLineAt(fx, p, s) - q) * CnLineOn(s);
            return q;
        }

        /// Where a Lifeline's head is while it's out: with the ally it has hold of, or at the cursor and then hauled home.
        V2 CnLineAt(Effect fx, Player p, float s)
        {
            var ally = CnHauled(fx);
            if (ally != null)
                return ally.Disp;
            float u = Mathf.Clamp01((s - CenserMotion.LinePull) / (CenserMotion.LineHome - CenserMotion.LinePull));
            return fx.Pos2 + (p.Disp + V2.FromAngle(p.Aim) * Game.LifelineSpot.X - fx.Pos2) * u;
        }

        /// ... and how far it's that rather than the swing's own (0 to 1).
        static float CnLineOn(float s) => KtSoft((s - CenserMotion.LineLand + 0.085f) / 0.085f) * (1f - KtSoft((s - CenserMotion.LineHome - 0.04f) / 0.2f));

        /// Four pips over the head for the chain (the last, the Benediction, glows when it is next), an Ember flame under
        /// the feet for each Ember, and under your own feet a ring filling as Lifeline comes back.
        void DrawCenserHud(Player p, float t)
        {
            if (p.Id == game.MyId && game.LifelineCd > 0f)
            {
                float k = 1f - game.LifelineCd / Game.LifelineCooldown;
                IndRing(p.Disp, p.Def.BodyR + 7f, 2f, new Rgba(1f, 1f, 1f, 0.1f), 2f, CenserGlow.WithAlpha(0.6f), k, 28);
            }
            int cap = game.EmberCap(p), n = Mathf.Min(cap, p.Embers);
            for (int i = 0; i < cap; i++)
            {
                V2 at = p.Disp + new V2((i - (cap - 1) / 2f) * 9f, p.Def.BodyR + 12f);
                if (i < n)
                {
                    float fl = 1f + 0.18f * Mathf.Sin(t * 16f + i * 2f);
                    Circle(at, 7f * fl, CenserEmber.WithAlpha(0.25f), 10);
                    SetColor(new Rgba(1f, 0.69f, 0.29f));
                    Tri(at + new V2(0f, -6f * fl), at + new V2(3.2f, 1f), at + new V2(-3.2f, 1f));
                    Circle(at + new V2(0f, 0.6f), 3.1f, new Rgba(1f, 0.69f, 0.29f), 8);
                    Circle(at + new V2(0f, 0.6f), 1.2f, new Rgba(1f, 0.94f, 0.75f), 6);
                }
                else
                    Arc(at, 2.2f, 1f, CenserEmber.WithAlpha(0.35f), 8);
            }
            int step = CenserMotion.StepOf(p.Combo);
            if (step == 0)
                return;
            V2 c = p.Disp + new V2(0f, -p.Def.BodyR - 16f);
            for (int i = 0; i < CenserMotion.Chain; i++)
            {
                V2 at = c + new V2((i - 1.5f) * 10f, 0f);
                float r = i == CenserMotion.Chain - 1 ? 3.8f : 3f;
                bool lit = i < step, next = i == CenserMotion.Chain - 1 && step == i;
                Rgba col = lit ? CenserGlow : next ? new Rgba(1f, 0.85f, 0.45f, 0.6f + 0.4f * Mathf.Sin(t * 14f)) : new Rgba(1f, 1f, 1f, 0.15f);
                IndOver(p, at, r, new Rgba(0f, 0f, 0f, 0.55f), r + 1f, col);
            }
        }
    }
}
