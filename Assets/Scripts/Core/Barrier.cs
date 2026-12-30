using System;

namespace Arena
{
    /// The Tank Soldier's Barrier (AbilityId.Barrier, cast in Abilities.cs, its shots stopped in Combat.cs): the bubble
    /// also shoves every enemy inside it out on the cast (BarrierShove px past its edge) and holds enemies outside it while
    /// it stands, bouncing each one that touches it back BarrierBump px with a ripple on the bubble (FxKind.BarrierPush),
    /// so it moves with you and pushes them along; heavy enemies and bosses aren't moved (host).
    ///
    /// Payback (Docs/BarrierRework.md): every shot it stops heats it (Player.BarrierHeat, 0-1; `BarrierHot`), any shot, though only a
    /// boss's wear it down. Pressed again (`BarrierPress`), out of time or shattered, it goes off (`BarrierGoesOff`, FxKind.BarrierBlast):
    /// BarrierBlastBase + BarrierBlastShare of the damage it stopped, up to BarrierBlastMost, to everyone within BarrierBlastPast px of
    /// its edge, and throws them back. You walk and shoot on: no cast, no cooldown. Downed, it's simply gone.
    public partial class Game
    {
        public const float BarrierShove = 60f;  // px past the edge an enemy caught inside at the cast is thrown
        public const float BarrierBump = 40f, BarrierBumpEvery = 0.35f;  // an enemy walking into it bounces back this far, at most this often
        public const float BarrierPushFx = 0.45f;  // FxKind.BarrierPush's life
        public const float BarrierBlastBase = 40f, BarrierBlastShare = 0.5f, BarrierBlastMost = 160f, BarrierBlastPast = 95f, BarrierBlastShove = 110f;
        public const float BarrierPressAfter = 0.35f;  // it can't go off sooner than this after the cast (a double tap)
        public const float BarrierBlastFx = 1.4f;      // FxKind.BarrierBlast's life
        static readonly Rgba BarrierPushColor = new Rgba(0.5f, 0.8f, 1f);

        /// The push's look and sound where enemy e touched the bubble (FxKind.BarrierPush).
        void BarrierPushAt(Player p, Enemy e, V2 dir, float r, bool loud)
        {
            e.BarrierBumpAt = e.T;
            BroadcastFx(FxKind.BarrierPush, p.Pos + dir * r, p.Pos, BarrierPushColor, r, BarrierPushFx, loud ? Sfx.Clang : Sfx.None);
        }

        /// This slot is a Barrier that's up: pressing it sets it off instead of casting again.
        public bool BarrierPress(Player p, int slot) => p.Slots[slot].Id == AbilityId.Barrier && p.BarrierT > 0f;

        /// Walking at a shot, you carry the ring past it between two ticks: it came in all the same (Enters asks only where the ring is now).
        bool BarrierWalkedOver(Player p, Bullet b)
        {
            float r = p.BarrierRadius + b.Radius;
            return b.HasPrev && b.Prev.DistanceSq(p.BarrierWas) >= r * r && b.Pos.DistanceSq(p.Pos) < r * r;
        }

        /// It just stopped a shot for `dmg`: hotter.
        void BarrierHot(Player p, float dmg)
        {
            float full = (BarrierBlastMost - BarrierBlastBase) / BarrierBlastShare * p.Stats.BarrierCapacityMult * p.BarrierPower;
            p.BarrierHeat = Math.Min(1f, p.BarrierHeat + dmg / Math.Max(1f, full));
        }

        /// What it would do now, before your damage cards.
        public static float BarrierBlastDamage(Player p) =>
            (BarrierBlastBase + (BarrierBlastMost - BarrierBlastBase) * p.BarrierHeat * p.Stats.BarrierCapacityMult) * p.BarrierPower;

        /// It goes off: pressed again, out of time or shattered.
        void BarrierGoesOff(Player p)
        {
            float reach = p.BarrierRadius + BarrierBlastPast, dmg = BarrierBlastDamage(p) * p.Stats.DmgMult, heat = p.BarrierHeat;
            p.BarrierT = 0f;
            p.BarrierHeat = 0f;
            foreach (var e in AllFoes(by: p.Id))
            {
                if (e.Pos.FartherThan(p.Pos, reach + e.Radius))
                    continue;
                if (!Heavy(e) && !e.Def.IsBoss)
                    ShoveFrom(e, p.Pos, BarrierBlastShove);
                HurtEnemy(e, dmg, p.Id);
            }
            BroadcastFx(FxKind.BarrierBlast, p.Pos, new V2(p.Id, heat), BarrierPushColor, reach, BarrierBlastFx, Sfx.BarrierBlast);
        }

        /// The cast: enemies inside the bubble are knocked out past its edge.
        void BarrierThrow(Player p)
        {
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
                KnockEnemy(e, dir * (lim - d + BarrierShove));
                BarrierPushAt(p, e, dir, r, false);  // (the cast has its own sound)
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
                    if (e.T - e.BarrierBumpAt >= BarrierBumpEvery)
                    {
                        KnockEnemy(e, dir * BarrierBump);  // it bounces off
                        BarrierPushAt(p, e, dir, r, true);
                    }
                }
            }
        }
    }
}
