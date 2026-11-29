using System;

namespace Arena
{
    /// The Tank Soldier's Barrier (AbilityId.Barrier, cast in Abilities.cs, its shots stopped in Combat.cs): the bubble
    /// also shoves every enemy inside it out on the cast (BarrierShove px past its edge) and holds enemies outside it while
    /// it stands, so it moves with you and pushes them along; heavy enemies and bosses aren't moved (host).
    public partial class Game
    {
        public const float BarrierShove = 60f;  // px past the edge an enemy caught inside at the cast is thrown

        /// The cast: enemies inside the bubble are knocked out past its edge.
        void BarrierBlast(Player p)
        {
            float r = p.BarrierRadius;
            foreach (var e in Enemies.Values)
            {
                if (e.SpawnT > 0f || e.Def.Heavy || e.Def.IsBoss)  // (heavies and bosses walk in: only its shot-stopping holds them)
                    continue;
                float lim = r + e.Radius;
                float d = (e.Pos - p.Pos).Length;
                if (d < lim)
                    ShoveFrom(e, p.Pos, lim - d + BarrierShove);
            }
        }

        /// While a Barrier stands, enemies touching it are put back at its edge.
        void KeepOutOfBarriers()
        {
            foreach (var p in Players.Values)
            {
                if (p.BarrierT <= 0f || p.Downed)
                    continue;
                float r = p.BarrierRadius;
                foreach (var e in Enemies.Values)
                {
                    if (e.SpawnT > 0f || e.Def.Heavy || e.Def.IsBoss)  // (heavies and bosses walk in: only its shot-stopping holds them)
                        continue;
                    float lim = r + e.Radius;
                    V2 off = e.Pos - p.Pos;
                    float d = off.Length;
                    if (d >= lim)
                        continue;
                    V2 dir = d > 0.01f ? off * (1f / d) : V2.FromAngle((e.Id % 7) * 0.9f);
                    e.Pos = ClampToArena(p.Pos + dir * lim, e.Radius);
                }
            }
        }
    }
}
