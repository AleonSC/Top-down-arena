using UnityEngine;

namespace Arena
{
    /// How the Duelist's legendaries look (DuelistLoot.cs): the Masquerade double is the Duelist itself (the Maestro,
    /// DuelistBodyLook.cs) as its violet decoys show it, flickering out as its time runs down; Hanging Blades are its
    /// blades left where it dashed (DrawDuelFloor), turning slowly and pulsing faster as they're about to fire, with
    /// faint lines showing where they'll cut. (Salute is a dash: its gold line is its effect.)
    public partial class ArenaApp
    {
        readonly Enemy doubleBody = new Enemy();

        /// A Masquerade double: the Maestro, washed violet with a mask-white rim, its sword on whoever it's throwing
        /// at, the owner's colour under it and a ring that empties with its time.
        void DrawMaskDouble(Minion m, float t)
        {
            Player owner;
            var mark = game.Players.TryGetValue(m.Owner, out owner) ? owner.Def.Color : Rgba.White;
            float r = 16f, left = m.Duration > 0f ? Mathf.Clamp01(m.T / m.Duration) : 1f;
            float on = m.T < 0.6f ? 0.5f + 0.5f * Mathf.Sin(t * 30f) : 1f;  // flickering out
            Circle(m.Disp, r + 9f, mark.WithAlpha(0.12f * on), 22);
            Arc(m.Disp, r + 8f, 2f, mark.WithAlpha(0.8f * on), 28, -MathX.Pi / 2f, MathX.Tau * left);
            doubleBody.Disp = m.Disp;
            doubleBody.Facing = m.Aim;
            doubleBody.Id = m.Id;
            var pose = new MaestroPose { Face = m.Aim, BladeAng = m.Aim + 0.05f, CapeLen = 1.2f, CapeWidth = 0.8f, LastSince = -1f };
            if (!MsMinion(m, t, 0.4f + 0.6f * on))  // (a figure in the 3D view: Models/SculptedSummons.cs)
                DrawMaestro(doubleBody, m.Disp, r, pose, t);
            Circle(m.Disp, r + 2f, DuelViolet.WithAlpha(0.3f * on), 22);
            Arc(m.Disp, r + 2f, 2.5f, DuelViolet.WithAlpha(0.9f * on), 24);
            if (m.GuardFrac < 0.999f)  // worn by the shots it has drawn
                Arc(m.Disp, r + 4f, 2f, DuelMask.WithAlpha(0.7f), 20, MathX.Pi / 2f, MathX.Tau * m.GuardFrac);
        }

        /// A hanging blade: the Duelist's, across your dodge, turning and pulsing faster as it nears firing, with the
        /// two lanes it will cut drawn faintly out to its reach.
        void DrawHangingBlade(Zone z, float t)
        {
            float k = Mathf.Clamp01(1f - z.T / Mathf.Max(0.01f, z.Duration)), pulse = 0.6f + 0.4f * Mathf.Sin(t * (10f + 30f * k));
            V2 across = V2.FromAngle(z.Aim + MathX.Pi / 2f), along = V2.FromAngle(z.Aim);
            for (int sd = -1; sd <= 1; sd += 2)
                for (float u = 24f; u < z.Radius; u += 26f)
                    Line(z.Pos + across * (sd * u), z.Pos + across * (sd * Mathf.Min(z.Radius, u + 12f)), 2f, DuelSteel.WithAlpha(0.12f + 0.3f * k));
            Circle(z.Pos, 18f, DuelSteel.WithAlpha(0.1f + 0.15f * k), 16);
            Line(z.Pos - across * 16f, z.Pos + across * 16f, 3.5f, DuelSteel.WithAlpha(pulse));
            Line(z.Pos + across * 10f - along * 7f, z.Pos + across * 10f + along * 7f, 3f, DuelGold.WithAlpha(0.9f));
            Circle(z.Pos - across * 16f, 2.5f + 2f * k, DuelWhite.WithAlpha(pulse), 8);
        }
    }
}
