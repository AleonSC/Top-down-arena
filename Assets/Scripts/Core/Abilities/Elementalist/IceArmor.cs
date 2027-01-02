using System;

namespace Arena
{
    /// Ice Armor (Tank Elementalist, in Frost Nova's place: Docs/IceArmor.md): ice and a mane of icicles burst out of you and take the
    /// damage, IaSoak of it for IaTime s (`IceSoak`, from `Damage` in Combat.cs). An enemy that hits you up close is chilled (Chill.cs)
    /// as icicles shoot into it. Out of time or used up, what's left flies off. Mastered: that burst hurts and chills everyone in IaBurstR.
    /// Replicated: Player.IceT (time left, 0 = off), IceHp and IceMax. FxKind.IceArmorHit: a hit it took, and from where;
    /// FxKind.IceArmorBurst: its end; IceArmorOn: the cast. Look: Game/Views/Models/IceArmorLook.cs.
    public partial class Game
    {
        /// Its entry (ElementalistAbilities, Elementalist.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef IceArmorDef() => new AbilityDef
        {
            Id = AbilityId.IceArmor, Kit = Kit.Elementalist, Role = Role.Tank, Choice = 1,
            Name = "Ice Armor", Cooldown = 12f, Desc = "Grow ice that soaks damage and chills whoever hits you up close.",
            Capstone = "Ends in a burst of icicles that hurts and chills enemies.",
            Bot = b => b.Danger || b.HaveTarget && b.TargetD < 160f,
        };

        /// Its upgrade card (ElementalistCards, Elementalist.cs).
        static UpgradeDef IceArmorCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.IceArmor, MaxStacks = 2, Name = "Permafrost", Desc = "Ice Armor soaks 40 more damage and lasts 2 s longer",
            Apply = s => { s.IceArmorSoak += 40f; s.IceArmorTime += 2f; } };

        public const float IaSoak = 80f, IaTime = 6f;
        public const float IaChillTime = 3f, IaChillSpeed = 0.45f;  // whoever hits you up close: s it is slowed, and the share of its speed it keeps
        public const float IaReach = 120f;                          // how far off (from its edge) a hit still counts as up close
        public const float IaBurstR = 150f, IaBurstDamage = 40f;    // mastered: the burst
        public const float IaHitFx = 0.6f, IaBurstFx = 1f;

        public static bool IceArmorOn(Player p) => p.IceT > 0f && p.IceHp > 0f && !p.Downed;

        void CastIceArmor(Player p, bool mastered, float power)
        {
            p.IceT = IaTime + p.Stats.IceArmorTime;  // Permafrost: thicker, and longer
            p.IceMax = p.IceHp = (IaSoak + p.Stats.IceArmorSoak) * power;
            p.IceMastered = mastered;
            p.IcePower = power;
            p.IceTickT = p.IceT;
            BroadcastFx(FxKind.IceArmorOn, p.Pos, new V2(p.Id, 0f), Defs.BulletColor(Defs.FrostShot), 60f, 0.4f, Sfx.IceArmorOn);
        }

        /// Host, every tick: its time, and its end.
        void TickIceArmor(float dt)
        {
            foreach (var p in Players.Values)
            {
                if (p.IceT <= 0f)
                    continue;
                p.IceT = Math.Max(0f, p.IceT - dt);
                if (!IceArmorOn(p) || !AbilitiesRun || !HasAbility(p, AbilityId.IceArmor))
                    EndIceArmor(p);  // (used up: here rather than in Damage, in the middle of the enemies' turns)
            }
        }

        void EndIceArmor(Player p)
        {
            bool burst = p.IceMastered && !p.Downed && AbilitiesRun;
            p.IceT = p.IceHp = 0f;
            if (burst)
                foreach (var e in FoesInCircle(p.Pos, IaBurstR, by: p.Id))
                {
                    HurtEnemy(e, IaBurstDamage * p.Stats.DmgMult * p.IcePower, p.Id);
                    Chill(e, 1, IaChillTime, IaChillSpeed);
                }
            BroadcastFx(FxKind.IceArmorBurst, p.Pos, new V2(p.Id, 0f), Defs.BulletColor(Defs.FrostShot), burst ? IaBurstR : 0f, IaBurstFx, Sfx.IceArmorBurst);
        }

        Bullet iceShot;  // host: the shot doing the damage right now (ShotHitsPlayer, Combat.cs); null: a blow, a blast, a trap

        /// From Damage: the ice takes what it can, and returns what is left for shields and health. Hit up close, it answers.
        float IceSoak(Player p, float amount)
        {
            if (!IceArmorOn(p) || amount <= 0f)
                return amount;
            float soak = Math.Min(p.IceHp, amount);
            p.IceHp -= soak;
            var by = iceShot == null ? actingEnemy : null;  // (the enemy whose turn it is: TickEnemies)
            bool close = by != null && Targetable(by) && !by.Pos.FartherThan(p.Pos, by.Radius + IaReach);
            if (close)
                Chill(by, 1, IaChillTime, IaChillSpeed);
            if (!close && iceShot == null && p.IceT > p.IceTickT)
                return amount - soak;  // (fire and pools, every tick: a crack now and then)
            p.IceTickT = p.IceT - 0.25f;
            V2 from = close ? by.Pos - p.Pos : iceShot != null ? -iceShot.Vel : V2.Zero;
            BroadcastFx(FxKind.IceArmorHit, p.Pos, new V2(p.Id, close ? 1f : 0f), Defs.BulletColor(Defs.FrostShot), from.IsZero ? p.Aim : from.Angle, IaHitFx, close ? Sfx.IceArmorStrike : Sfx.FrostBreak);
            return amount - soak;
        }

        // --- Network: the player's Ice Armor fields (SyncPlayer) ---

        void SyncIceArmor(NetSync s, Player p)
        {
            s.Float(ref p.IceT);
            s.Float(ref p.IceHp);
            s.Float(ref p.IceMax);
        }
    }
}
