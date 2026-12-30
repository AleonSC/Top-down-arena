using UnityEngine;

namespace Arena
{
    /// A boss's warned red volley (Core/RedVolley.cs): one FxKind.RedWarn per red lane, `fx.T` its age, RedWarnTime long.
    /// A thin lane filling until the shot leaves, red from the start (it's aimed), from the boss's edge (it follows the boss) out RedWarnLength (ZoneLook.cs).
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
            ZnWarnLine(from + dir * (r + 4f), from + dir * (r + Game.RedWarnLength), 4f, k, true, game.AnimT, 0.5f + 0.5f * k);  // (red from the start: it's set)
        }
    }
}
