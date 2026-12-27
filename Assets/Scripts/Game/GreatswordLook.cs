using UnityEngine;

namespace Arena
{
    /// The Greatsword as seen from above, and its indicators (Visual effects on). The moves are the 3D view's own poses
    /// (Views/Models/GreatswordMoves.cs), drawn flat; its wake too. Eight diamonds behind you count the chain, the Crater's gold; a ring under
    /// your own feet fills while Skewer and Hurl comes back.
    public partial class ArenaApp
    {
        static readonly Rgba GreatMoon = new Rgba(0.78f, 0.88f, 1f), GreatGold = new Rgba(1f, 0.84f, 0.51f);

        /// The Greatsword in hand, at rest or mid-move.
        void DrawGreatsword(Player p)
        {
            if (!GfHas(p) || GfSword(p))
                return;
            var b = GfOf(p);
            float u = p.Def.BodyR / 18f * MsHeroU;
            Vector3 h = KtV(b.Now, KtHand), way = KtWay(b.Now[KtBlade], b.Now[KtBlade + 1]);
            Vector3 hand3 = KtAt(b.Now, p.Disp, p.Aim, u, h), tip3 = KtAt(b.Now, p.Disp, p.Aim, u, h + way * GfLong);
            V2 hand = new V2(hand3.x, hand3.y), to = new V2(tip3.x, tip3.y) - hand;
            for (int i = 1; i < b.Path.Count; i++)  // its wake
            {
                KtPath q = b.Path[i - 1], r = b.Path[i];
                float a = r.E * Mathf.Clamp01(1f - (KnClock - r.T) / GfLife);
                if (a < 0.02f)
                    continue;
                Rgba col = r.Rose ? GreatGold : GreatMoon;
                Line(new V2(q.Tip.x, q.Tip.y), new V2(r.Tip.x, r.Tip.y), 26f * a, col.WithAlpha(0.22f * a));
                Line(new V2(q.Far.x, q.Far.y), new V2(r.Far.x, r.Far.y), 4f, col.WithAlpha(0.9f * a));
            }
            float len = to.Length, ang = len > 1f ? to.Angle : p.Aim;  // (raised, it's short from above)
            V2 dir = V2.FromAngle(ang), side = V2.FromAngle(p.Aim).Orthogonal();
            Rgba arm = ArmColor(p.Id);
            Line(p.Disp - side * 10f, hand, 7.2f, new Rgba(0.04f, 0.04f, 0.06f));
            Line(p.Disp + side * 10f, hand, 7.2f, new Rgba(0.04f, 0.04f, 0.06f));
            Line(p.Disp - side * 10f, hand, 5f, arm);
            Line(p.Disp + side * 10f, hand, 5f, arm);
            DrawMeleeModel(WeaponId.Greatsword, hand - dir * 24f, ang, Mathf.Max(62f, 24f + len), 1f, MeleeColor(WeaponId.Greatsword, Rgba.White), b.Now[KtCut] > 0.4f, 1f, arm);
        }

        /// The chain's diamonds, lit up to the step that played last; the Alt's cooldown.
        void DrawGreatPips(Player p)
        {
            if (!fxOn || p.Downed)
                return;
            if (p.Id == game.MyId && game.TwinFangCd > 0f)
                IndRing(p.Disp, p.Def.BodyR + 7f, 2f, new Rgba(1f, 1f, 1f, 0.1f), 2f, GreatMoon.WithAlpha(0.6f), 1f - game.TwinFangCd / Game.SkewerCooldown, 28);
            if (p.GreatStep == 0 || p.GreatStep > Game.GreatSteps)
                return;
            for (int d = 0; d < Game.GreatSteps; d++)
            {
                bool last = d == Game.GreatSteps - 1, lit = d < p.GreatStep, next = last && p.GreatStep == Game.GreatSteps - 1;
                V2 c = p.Disp + V2.FromAngle(p.Aim + MathX.Pi + (d - (Game.GreatSteps - 1) / 2f) * 0.22f) * 36f;
                Rgba col = lit ? (last ? GreatGold : GreatMoon) : next ? GreatGold.WithAlpha(0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 14f)) : new Rgba(1f, 1f, 1f, 0.14f);
                IndGem(c, last ? 5f : 4.2f, col);
            }
        }
    }
}
