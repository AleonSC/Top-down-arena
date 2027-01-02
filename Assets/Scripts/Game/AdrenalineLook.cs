using UnityEngine;

namespace Arena
{
    /// The Adrenaline Shot's buff on a player with Visual effects off: a gold ring, flickering for the last 1.5 s. With them on it's gold fire
    /// (Views/Models/BoosterMoves.cs).
    public partial class ArenaApp
    {
        void DrawAdrenaline(Player p, float t)
        {
            if (fxOn || p.Downed)
                return;
            float fade = p.AdrenalineT < 1.5f && MathX.Fmod(t, 0.24f) > 0.14f ? 0.3f : 1f;
            Arc(p.Disp, p.Def.BodyR + 6f, 3f, Game.AdrenalineGold.WithAlpha(0.8f * fade), 28);
        }
    }
}
