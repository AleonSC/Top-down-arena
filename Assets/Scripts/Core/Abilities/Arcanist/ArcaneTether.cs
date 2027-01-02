using System;
using System.Collections.Generic;

namespace Arena
{
    /// Arcane Tether (Healer Arcanist): pulls the ally nearest your cursor to your side, untouchable on the way, and heals them.
    /// Mastered: twice the healing.
    public partial class Game
    {
        /// Its entry (ArcanistAbilities, Arcanist.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef ArcaneTetherDef() => new AbilityDef
        {
            Id = AbilityId.ArcaneTether, Kit = Kit.Arcanist, Role = Role.Healer, Choice = 0, FillsGaps = true,
            Name = "Arcane Tether", Cooldown = 12f,
            Desc = "Pull the ally nearest your cursor to your side, safe and healed.",
            Capstone = "It heals twice as much.",
            Bot = b => b.AllyDown || b.AllyThreatened,
        };

        /// Its upgrade card (ArcanistCards, Arcanist.cs).
        static UpgradeDef ArcaneTetherCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.ArcaneTether, MaxStacks = 2, Name = "Soul Anchor", Desc = "Arcane Tether reaches 25% farther and heals 40% more",
            Apply = s => { s.ArcTetherReach += 0.25f; s.ArcTetherHeal += 0.4f; } };

        public const float TetherRange = 480f, TetherHeal = 30f;

        class TetherRun { public int Ally; public V2 Dest; public float T; }
        readonly List<TetherRun> tethers = new List<TetherRun>();

        void CastTether(Player p, V2 target)
        {
            Player ally = null;
            foreach (var q in Players.Values)
                if (q.Id != p.Id && q.Pos.WithinReach(p.Pos, TetherRange * p.Stats.ArcTetherReach + q.Def.BodyR) && (ally == null || q.Pos.DistanceSq(target) < ally.Pos.DistanceSq(target)))
                    ally = q;
            if (ally == null)
            {
                CutCooldown(p, AbilityId.ArcaneTether, 0.8f);  // nobody to pull: most of it back
                return;
            }
            V2 from = ally.Pos - p.Pos;
            V2 dir = from.Length > 1f ? from.Normalized() : V2.FromAngle(p.Aim);
            V2 dest = ClampToArena(p.Pos + dir * (p.Def.BodyR + ally.Def.BodyR + 6f), ally.Def.BodyR);
            V2 path = dest - ally.Pos;
            float dist = path.Length, time = dist / KnockSpeed;
            if (dist > 1f)
            {
                if (ally.Downed)
                    tethers.Add(new TetherRun { Ally = ally.Id, Dest = dest, T = time + 0.1f });  // a downed ally can't be knocked: carried
                else
                    KnockPlayer(ally, path / dist, dist);
            }
            ally.InvulnT = Math.Max(ally.InvulnT, time + 0.4f);
            Heal(ally, TetherHeal * castPower * (castMastered ? 2f : 1f) * p.Stats.ArcTetherHeal, p);  // (Soul Anchor: more)
            BroadcastFx(FxKind.Link, p.Pos, ally.Pos, Kits.Get(ZoneKind.SanctumSigil).Color, 0f, time + 0.25f, Sfx.ArcaneTetherPull);
            BroadcastFx(FxKind.Ring, dest, Kits.Get(ZoneKind.SanctumSigil).Color, 36f, 0.35f, Sfx.None);
        }

        /// Host, every tick (TickArcanist): downed allies being carried.
        void TickTethers(float dt)
        {
            for (int i = tethers.Count - 1; i >= 0; i--)
            {
                var r = tethers[i];
                Player ally;
                r.T -= dt;
                if (!Players.TryGetValue(r.Ally, out ally) || r.T <= 0f)
                {
                    tethers.RemoveAt(i);
                    continue;
                }
                float step = Math.Min(KnockSpeed * dt, ally.Pos.DistanceTo(r.Dest));
                if (step > 0.01f)
                    MovePlayer(ally, ally.Pos + (r.Dest - ally.Pos).Normalized() * step);
            }
        }
    }
}
