namespace Arena
{
    /// Shadow Step (DPS Ninja): you appear behind the enemy nearest your cursor and strike it. (Your own game moves you: ShadowStepLanding, from
    /// LocalControl. Where a teleport may land: TeleportLanding, Ninja.cs.) Look: Game/ShadowStepLook.cs.
    public partial class Game
    {
        /// Its entry (NinjaAbilities, Ninja.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef ShadowStepDef() => new AbilityDef
        {
            Id = AbilityId.ShadowStep, Kit = Kit.Ninja, Role = Role.Dps, Choice = 0, CapstoneCharge = true,
            Name = "Shadow Step", Cooldown = 7f, Desc = "Teleport behind an enemy and strike it hard.",
            Capstone = "+1 charge.",
            Bot = b => b.HaveTarget && b.TargetD > 120f && b.TargetD < 440f || b.BotDanger > 2.5f,
        };

        /// Its upgrade card (NinjaCards, Ninja.cs).
        static UpgradeDef ShadowStepCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.ShadowStep, MaxStacks = 2, Name = "Assassinate", Desc = "Shadow Step strikes 60% harder and reaches enemies 30% farther",
            Apply = s => { s.StepDmgMult += 0.6f; s.StepRangeMult += 0.3f; } };

        const float StepRange = 450f, StepDamage = 80f;
        public const float ShadowStepFxTime = 1f;
        V2? StepFrom;  // where the caster stood when they pressed Shadow Step (set around HostAbility; null: use their position)

        void CastShadowStep(Player p, V2 target)
        {
            // The player's own game moved them behind the enemy (LocalControl); strike whoever is right there.
            Enemy best = null;
            foreach (var e in AllFoes(by: p.Id))
                if (e.SpawnT <= 0f && e.Pos.CloserThan(target, e.Radius + p.Def.BodyR + 60f) && (best == null || e.Pos.DistanceSq(target) < best.Pos.DistanceSq(target)))
                    best = e;
            if (best != null)
            {
                float dmg = StepDamage * p.Stats.DmgMult * p.Stats.StepDmgMult * NinjaHitMult(p.Id, Defs.KnightSlash, best);
                HurtEnemy(best, dmg, p.Id);
                ModHit(best, p.Id, dmg, Defs.KnightSlash, (best.Pos - target).Normalized());
                BroadcastFx(FxKind.Slash, target, best.Pos + (best.Pos - target).Normalized() * best.Radius, new Rgba(0.75f, 0.6f, 1f), 0.12f, 0.2f, Sfx.NinjaStepStrike);
            }
            // The smoke look (Game/ShadowStepLook.cs) starts where they stood; the plain ring and slash above stay for Visual effects off.
            BroadcastFx(FxKind.ShadowStep, StepFrom ?? p.Pos, target, new Rgba(0.72f, 0.58f, 1f), p.Id * 1000f + (best != null ? best.Radius : 0f), ShadowStepFxTime, Sfx.NinjaStepCast);
        }

        /// Shadow Step (your own game, as you press it): just behind the enemy nearest your cursor, if one is in
        /// reach; otherwise a short step toward the cursor.
        V2 ShadowStepLanding(Player me, V2 aimAt)
        {
            float range = StepRange * me.Stats.StepRangeMult;
            Enemy best = null;
            foreach (var e in Enemies.Values)
                if (!IsSpawning(e) && e.Pos.WithinReach(me.Pos, range + e.Radius) && (best == null || e.Pos.DistanceSq(aimAt) < best.Pos.DistanceSq(aimAt)))
                    best = e;
            if (best == null)
                return TeleportLanding(me.Pos, me.Pos + (aimAt - me.Pos).LimitLength(BlinkRange), me.Def.BodyR);
            V2 away = (best.Pos - me.Pos).IsZero ? V2.FromAngle(me.Aim) : (best.Pos - me.Pos).Normalized();
            return TeleportLanding(me.Pos, best.Pos + away * (best.Radius + me.Def.BodyR + 8f), me.Def.BodyR);
        }
    }
}
