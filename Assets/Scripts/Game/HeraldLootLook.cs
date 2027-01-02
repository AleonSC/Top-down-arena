using UnityEngine;

namespace Arena
{
    /// How the Storm Herald's legendaries look (HeraldLoot.cs): the Storm Orb is its ball lightning (DrawBallLightning's
    /// look) with your colour round it; Rod Cage's rods are its rods, struck down from the sky, with its jagged bolts
    /// (DrawBolt) arcing between yours; Calm Eye is a slow ring of storm clouds at the strikes' reach round a still
    /// circle on you. (The zaps, arcs and strikes are FxKind.LootStreak.)
    public partial class ArenaApp
    {
        void DrawStormOrb(Minion m, float t)
        {
            Player owner;
            var mark = game.Players.TryGetValue(m.Owner, out owner) ? owner.Def.Color : Rgba.White;
            float r = m.Def.Radius;
            GlowDisc(m.Disp, r * 3.2f, StormBlue, 0.35f + 0.1f * Mathf.Sin(t * 9f + m.Id));
            Circle(m.Disp, r + 9f, StormBlue.WithAlpha(0.2f), 20);
            Arc(m.Disp, r + 12f, 1.5f, mark.WithAlpha(0.6f), 24);
            if (MsMinion(m, t))  // (a figure in the 3D view: Models/SculptedFamiliars.cs)
                return;
            Circle(m.Disp, r * 0.55f, Rgba.White, 14);
            int seed = (int)(t * 20f) + m.Id;
            for (int k = 0; k < 3; k++)  // crackling over its skin
                DrawBolt(m.Disp + V2.FromAngle(t * 11f + m.Id + k * 2.1f) * r * 0.6f, m.Disp + V2.FromAngle(t * 11f + m.Id + k * 2.1f + 1.6f) * (r + 7f), 1.5f, StormWhite, seed + k * 5, 3);
        }

        void DrawStormRod(Zone z, float t)
        {
            if (CfLook && AbMade("StormRod"))
            {
                CfRod(z);  // (and its fences: CfRodLight, Views/Models/CardBossMoves.cs)
                return;
            }
            float age = z.Duration - z.T, drop = Mathf.Clamp01(age / 0.15f), fade = Mathf.Clamp01(z.T / 0.5f);
            V2 tip = z.Pos - new V2(0f, 32f);
            int seed = (int)(t * 14f);
            foreach (var o in game.Zones.Values)  // the fences to the rods planted after it
                if (o.Id > z.Id && Game.RodsLinked(z, o))
                {
                    V2 ot = o.Pos - new V2(0f, 32f);
                    float a = Mathf.Min(fade, Mathf.Clamp01(o.T / 0.5f)) * Mathf.Min(drop, Mathf.Clamp01((o.Duration - o.T) / 0.15f));
                    DrawBolt(tip, ot, 3f, StormWhite.WithAlpha(a), seed + z.Id * 11 + o.Id);
                    DrawBolt(tip, ot, 1.5f, StormBlue.WithAlpha(0.8f * a), seed * 3 + z.Id + o.Id * 7);
                }
            Circle(z.Pos + new V2(0f, 6f), 12f, new Rgba(0f, 0f, 0f, 0.45f * fade), 14);
            Circle(z.Pos, 18f, StormBlue.WithAlpha(0.08f * fade), 14);
            if (MsThings)  // (the 3D view: its model, Views/Models/SculptedDeployables.cs)
            {
                MsStormRod(z, drop, fade, t);
                return;
            }
            PvThingUp(z.Pos + new V2(0f, 4f), 11f);  // (the 3D view: it stands up, Views/Models/ReliefThings.cs)
            FillRect(z.Pos.X - 5f, z.Pos.Y - 30f * drop, 10f, 4f + 30f * drop, new Rgba(0.29f, 0.35f, 0.46f, fade));
            Circle(tip, 14f, StormBlue.WithAlpha(0.25f * fade * drop), 14);
            Circle(tip, (7f + 1.5f * Mathf.Sin(t * 12f + z.Pos.X)) * drop, StormWhite.WithAlpha(fade), 12);
            PvFloor();
            if (z.T < 1.5f)  // about to go out: its light stutters
                Arc(z.Pos, 16f, 2f, StormWhite.WithAlpha(0.5f + 0.5f * Mathf.Sin(t * 30f)), 14);
        }

        void DrawCalmEye(Zone z, float t)
        {
            float age = z.Duration - z.T, k = Mathf.Clamp01(age / 0.4f);
            V2 c = z.Pos;
            Circle(c, z.Radius, StormBlue.WithAlpha(0.06f * k), 28);
            Arc(c, z.Radius, 1.5f, StormWhite.WithAlpha(0.45f * k), 28);
            float reach = Game.CalmReach;
            for (int i = 0; i < 40; i++)  // the wall of the storm: a band of cloud turning slowly at the strikes' reach
            {
                float a = MathX.Tau * i / 40f + t * 0.3f, wob = Mathf.Sin(t * 1.7f + i * 1.3f);
                V2 at = c + V2.FromAngle(a) * (reach + 8f + 5f * wob);
                Circle(at, 17f + 4f * wob, new Rgba(0.22f, 0.27f, 0.38f, 0.16f * k), 12);
            }
            for (int i = 0; i < 24; i += 2)  // its edge, dashed, turning
                Arc(c, reach, 2f, StormBlue.WithAlpha(0.45f * k), 4, -t * 0.3f + MathX.Tau * i / 24f, MathX.Tau / 24f);
            int seed = (int)(t * 8f);
            float flick = MathX.Fmod(t * 1.3f + z.Id * 0.37f, 1f);
            if (flick < 0.12f)  // now and then lightning in the cloud wall
            {
                float a = MathX.Tau * Mathf.Abs(Mathf.Sin(seed * 3.7f + z.Id));
                DrawBolt(c + V2.FromAngle(a) * (reach - 6f), c + V2.FromAngle(a + 0.25f) * (reach + 14f), 2f, StormWhite.WithAlpha(0.8f * k), seed, 4);
            }
            for (int i = 0; i < 3; i++)  // wind spiralling in toward the still middle
            {
                float a = t * 1.2f + i * MathX.Tau / 3f;
                Arc(c, reach * 0.55f, 2f, StormBlue.WithAlpha(0.3f * k), 10, a, 0.7f);
            }
        }
    }
}
