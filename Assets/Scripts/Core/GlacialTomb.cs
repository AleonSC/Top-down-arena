using System;

namespace Arena
{
    /// Glacial Tomb (Tank Elementalist's ultimate): every enemy bullet vanishes and every enemy freezes; a boss takes damage instead.
    /// Mastered: a longer freeze, and twice the damage to a boss. Look: Game/GlacialTombLook.cs.
    public partial class Game
    {
        /// Its entry (UltimateAbilities, Ultimates.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef GlacialTombDef() => new AbilityDef
        {
            Id = AbilityId.GlacialTomb, Kit = Kit.Elementalist, Role = Role.Tank, Choice = AbilityDef.Ult, Instant = true,
            Name = "Glacial Tomb", Cooldown = 75f, Desc = "Erase every enemy bullet and freeze every enemy.",
            Capstone = "Enemies stay frozen for 6 s and bosses take 500.",
            Bot = b => b.Danger,
        };

        const float TombTime = 4f, TombTimeMastered = 6f;  // the freeze
        const float TombDamage = 40f, TombBossDamage = 250f, TombBossDamageMastered = 500f;
        /// How long its Ring effect lives: the freeze and a second for the thaw. The look tells it by this.
        public const float TombFxTail = 1f;
        public static float TombFxTime(bool mastered) => (mastered ? TombTimeMastered : TombTime) + TombFxTail;

        void CastGlacialTomb(Player p, bool cap)
        {
            EraseEnemyBullets(p.Pos, 99999f);
            foreach (var e in AllFoes(by: p.Id))
            {
                if (e.Def.IsBoss)
                    HurtEnemy(e, (cap ? TombBossDamageMastered : TombBossDamage) * p.Stats.DmgMult, p.Id);
                else
                {
                    HurtEnemy(e, TombDamage * p.Stats.DmgMult, p.Id);
                    e.FrozenT = Math.Max(e.FrozenT, cap ? TombTimeMastered : TombTime);
                    e.SlowT = Math.Max(e.SlowT, e.FrozenT);
                }
            }
            BroadcastFx(FxKind.Ring, p.Pos, Defs.BulletColor(Defs.FrostShot), 900f, TombFxTime(cap), Sfx.GlacialTombCast);  // lasts the freeze plus the thaw; Game/GlacialTombLook.cs draws it
        }
    }
}
