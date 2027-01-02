using UnityEngine;

namespace Arena
{
    /// How the Devourer's legendaries look (DevourerLoot.cs): the Tunnel Worm is a ripple of earth moving under the
    /// floor (its burrow, DrawDevourerFloor) that bursts into a little Devourer (DrawDevourLamprey) as it surfaces;
    /// Swallow is its inhale cone with air rushing into your mouth, and the bile ball a dripping green glob, bigger the
    /// more it ate; Jaws' snap is effects only (two rows of teeth closing: FxKind.LootStreak).
    public partial class ArenaApp
    {
        void DrawTunnelWorm(Minion m, float t)
        {
            float up = m.Wind;
            V2 p = m.Disp;
            if (up < 0.95f)  // the ripple of earth over it
            {
                float a = 1f - up;
                for (int j = 0; j < 2; j++)
                {
                    float f = Fmod(t * 40f + j * 14f + m.Id, 28f);
                    Arc(p, 8f + f, 2.5f, DirtBrown.WithAlpha((0.6f - f / 60f) * a), 18);
                }
                for (int j = 0; j < 4; j++)
                    Circle(p + new V2(Mathf.Cos(j * 1.6f + t * 5f + m.Id) * 10f, Mathf.Sin(j * 2.1f + t * 6f) * 7f), 2.5f, new Rgba(0.54f, 0.42f, 0.25f, a), 6);
                Player owner;
                if (game.Players.TryGetValue(m.Owner, out owner))
                    Arc(p, 6f, 1.5f, owner.Def.Color.WithAlpha(0.6f * a), 10);
            }
            if (up <= 0.02f)
                return;
            float r = 15f * (0.5f + 0.5f * up);
            Circle(p, 26f * up, new Rgba(0.1f, 0.06f, 0.04f, 0.6f * up), 18);  // the hole it came out of
            for (int k = 0; k < 6; k++)  // clods thrown up
            {
                float a = k * 1.05f + m.Id;
                Circle(p + V2.FromAngle(a) * (14f + 22f * up), 3f, DirtBrown.WithAlpha(up), 6);
            }
            if (MsMinion(m, t))  // (a figure in the 3D view: Models/SculptedMinions.cs)
                return;
            V2.Axes(m.Aim, out V2 fw, out V2 sd);
            DrawDevourLamprey(p, r, m.Aim, fw, sd, 0, up, DevourFlesh(0).WithAlpha(up), null, up, t);
        }

        void DrawBileBall(Minion m, float t)
        {
            float r = m.Def.Radius * m.Scale;
            V2 back = -V2.FromAngle(m.Aim);
            for (int k = 1; k <= 4; k++)  // drips falling off behind it
                Circle(m.Disp + back * (k * r * 0.7f) + back.Orthogonal() * Mathf.Sin(t * 20f + k) * 3f, r * (0.45f - 0.08f * k), BileGreen.WithAlpha(0.6f - 0.12f * k), 10);
            GlowDisc(m.Disp, r * 2.2f, BileGreen, 0.35f);
            if (MsMinion(m, t))  // (a figure in the 3D view: Models/SculptedFamiliars.cs)
                return;
            Circle(m.Disp, r, new Rgba(0.45f, 0.55f, 0.12f), 18);
            Circle(m.Disp - back * (r * 0.15f), r * 0.75f, BileGreen, 16);
            Circle(m.Disp + new V2(-r * 0.3f, -r * 0.3f), r * 0.25f, new Rgba(0.95f, 1f, 0.7f, 0.8f), 8);
        }

        void DrawSwallowCone(Zone z, float t)
        {
            V2 pos = z.Pos;
            float reach = Game.InhaleCardReach, half = Game.InhaleCardHalf, k = Mathf.Clamp01((z.Duration - z.T) / 0.12f);
            Wedge(pos, reach, z.Aim, half, BileGreen.WithAlpha((0.07f + 0.04f * Mathf.Sin(t * 12f)) * k), 20);
            Arc(pos, reach, 2f, BileGreen.WithAlpha(0.45f * k), 20, z.Aim - half, 2f * half);
            for (int side = -1; side <= 1; side += 2)
                DashedLine(pos, pos + V2.FromAngle(z.Aim + side * half) * reach, 1.5f, BileGreen.WithAlpha(0.35f * k));
            for (int j = 0; j < 14 && !CfLook; j++)  // air rushing in (3D: CfGulp, Views/Models/CardBossMoves.cs)
            {
                float a = z.Aim + (j / 13f - 0.5f) * 2f * half * 0.9f, d = reach - Fmod(t * 420f + j * 97f, reach - 30f);
                Line(pos + V2.FromAngle(a) * d, pos + V2.FromAngle(a) * Mathf.Max(20f, d - 34f), 2f, new Rgba(0.86f, 0.94f, 0.55f, 0.4f * k));
            }
        }
    }
}
