using UnityEngine;

namespace Arena
{
    /// A boss's warned red volley (Core/RedVolley.cs): one FxKind.RedWarn per red lane, `fx.T` its age, RedWarnTime long.
    /// The Warden's fan warning (WardenLook.cs) in every boss's colours: a lane brightening and thickening until the shot
    /// leaves, from the boss's edge (it follows the boss) out RedWarnLength, and a red arc on the boss facing it.
    public partial class ArenaApp
    {
        /// WorldEffects.cs: FxKind.RedWarn.
        void DrawRedWarnFx(Effect fx)
        {
            V2 from = fx.Pos, dir = (fx.Pos2 - fx.Pos).Normalized();
            float r = 30f;
            Enemy e;
            if (game.Enemies.TryGetValue((int)(fx.Radius + 0.5f), out e))
            {
                from = e.Disp;
                r = e.Radius;
            }
            float k = Mathf.Clamp01(fx.T / Mathf.Max(0.01f, fx.Dur));
            Line(from + dir * (r + 4f), from + dir * (r + Game.RedWarnLength), 2f + 2f * k, new Rgba(1f, 0.15f, 0.12f, 0.15f + 0.45f * k));
            Arc(from, r + 6f, 4f, new Rgba(1f, 0.2f, 0.15f, 0.4f + 0.5f * k), 16, dir.Angle - 0.3f, 0.6f);
        }
    }
}
