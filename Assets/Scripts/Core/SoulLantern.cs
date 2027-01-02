using System;

namespace Arena
{
    /// Soul Lantern (Healer Summoner): a lantern lands beside the player nearest your cursor (you, when you're alone)
    /// and links to them. It hovers by them for 6 s, heals them a little every moment, and spits teal flames at the
    /// nearest enemy within reach. Mastered: 9 s, and the linked player can't go down (InLantern, Minions.cs).
    public partial class Game
    {
        /// Its entry (SummonerAbilities, Summoner.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef SoulLanternDef() => new AbilityDef
        {
            Id = AbilityId.SoulLantern, Kit = Kit.Summoner, Role = Role.Healer, Choice = 2,
            Name = "Soul Lantern", Cooldown = 18f, Desc = "A lantern links to an ally, healing them and burning nearby enemies.",
            Capstone = "Lasts 9 s, and the linked player can't go down.",
            Bot = b => b.AllyHurt && b.HaveTarget,
        };

        /// Its upgrade card (SummonerCards, Summoner.cs).
        static UpgradeDef SoulLanternCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.SoulLantern, MaxStacks = 2, Name = "Kindred Spirits", Desc = "Soul Lantern heals twice as fast", Apply = s => s.LinkHealMult += 1f };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef SoulLanternMinion() => new MinionDef { Name = "Soul Lantern", Radius = 14f, Sides = 6, Color = new Rgba(0.47f, 1f, 0.88f), Move = MinionMove.Static };  // moved, healing and flaming by SoulLantern.cs

        const float LanternTime = 6f, LanternMasteredTime = 9f;
        const float LinkHeal = 8f;  // the health a second it gives who it is linked to
        const float LanternFlameRange = 260f, LanternFlameDamage = 7f, LanternFlameSpeed = 520f;
        static readonly V2 LanternOffset = new V2(-32f, -40f);

        void SpawnSoulLantern(Player p, V2 target, bool mastered, float power)
        {
            // The player nearest the cursor, you included (downed allies count).
            Player linked = p;
            foreach (var q in Players.Values)
                if (q.Pos.DistanceSq(target) < linked.Pos.DistanceSq(target))
                    linked = q;
            foreach (var old in Minions.Values)
                if (old.Owner == p.Id && old.Kind == MinionKind.SoulLantern)
                    old.T = 0.01f;  // a new lantern replaces the last
            var m = SpawnMinion(MinionKind.SoulLantern, p, linked.Pos + LanternOffset, (mastered ? LanternMasteredTime : LanternTime) * power);
            m.LinkTo = linked.Id;
            BroadcastFx(FxKind.Ring, m.Pos, m.Def.Color, 60f, 0.5f, Sfx.SoulLanternLight);
        }

        /// Host, each tick. Returns false once the player it was linked to has gone.
        bool TickSoulLantern(Minion m, Player owner, float dt)
        {
            Player linked;
            if (!Players.TryGetValue(m.LinkTo, out linked))
                return false;
            V2 goal = linked.Pos + LanternOffset;
            m.Pos += (goal - m.Pos).LimitLength(450f * dt);
            // The link: a steady trickle of health (Kindred Spirits doubles it).
            if (!linked.Downed)
                Heal(linked, LinkHeal * owner.Stats.LinkHealMult * m.Power * dt, owner);
            var e = NearestEnemy(m.Pos, LanternFlameRange, by: owner.Id);
            if (e == null)
                return true;
            m.Aim = (e.Pos - m.Pos).Angle;
            if (m.Cd <= 0f && Battle)
            {
                m.Cd = 0.6f;
                V2 dir = V2.FromAngle(m.Aim);
                shotSfx = Sfx.SoulLanternWisp;
                SpawnBullet(Defs.WispShot, m.Pos + dir * 12f, dir * LanternFlameSpeed, 0f, LanternFlameRange / LanternFlameSpeed,
                    LanternFlameDamage * owner.Stats.DmgMult * m.Power, m.Owner);
                shotSfx = null;
            }
            return true;
        }
    }
}
