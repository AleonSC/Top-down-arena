using System.Collections.Generic;

namespace Arena
{
    /// Smoke Bomb (Tank Ninja): a cloud where you stand. Allies in it take less damage and enemy bullets in it fly slower.
    /// Mastered: enemies in it are slowed.
    public partial class Game
    {
        /// Its entry (NinjaAbilities, Ninja.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef SmokeBombDef() => new AbilityDef
        {
            Id = AbilityId.SmokeBomb, Kit = Kit.Ninja, Role = Role.Tank, Choice = 1,
            Name = "Smoke Bomb", Cooldown = 14f, Desc = "A smoke cloud that slows enemy bullets and shields allies.",
            Capstone = "Enemies inside the smoke are also slowed by 40%.",
            Bot = b => b.Danger,
        };

        /// Its upgrade card (NinjaCards, Ninja.cs).
        static UpgradeDef SmokeBombCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.SmokeBomb, MaxStacks = 2, Name = "Thick Smoke", Desc = "Smoke Bomb is 40% bigger and lasts 2 s longer",
            Apply = s => { s.SmokeRadiusMult += 0.4f; s.SmokeBonusTime += 2f; } };

        const float SmokeRadius = 140f, SmokeTime = 5f, SmokeCut = 0.3f, SmokeBulletSpeed = 0.5f, SmokeSlowMastered = 0.4f;
        readonly List<Zone> smokes = new List<Zone>();

        void CastSmokeBomb(Player p, bool cap)
        {
            var z = AddZone(ZoneKind.SmokeBomb, p, p.Pos, SmokeRadius * p.Stats.SmokeRadiusMult, SmokeTime + p.Stats.SmokeBonusTime);
            z.DamageCut = SmokeCut;
            if (cap)
                z.ExtraSlow = SmokeSlowMastered;
            BroadcastFx(FxKind.Ring, p.Pos, z.Def.Color, z.Radius, 0.4f, Sfx.SmokeBombPop);
        }

        /// From PrepareNinjaBullets, before the bullets move: the clouds there are.
        void GatherSmokes()
        {
            smokes.Clear();
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.SmokeBomb)
                    smokes.Add(z);
        }

        /// Enemy bullets inside a Smoke Bomb move at half speed (on every peer, from the replicated zones).
        float SmokeSpeed(Bullet b)
        {
            if (smokes.Count == 0 || !Defs.IsEnemyShot(b.Kind))
                return 1f;
            foreach (var z in smokes)
                if (b.Pos.DistanceSq(z.Pos) < z.Radius * z.Radius)
                    return SmokeBulletSpeed;
            return 1f;
        }
    }
}
