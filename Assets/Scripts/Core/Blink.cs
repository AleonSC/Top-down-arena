using System;

namespace Arena
{
    /// Blink (a card ability): you strike down at your cursor as lightning. (Your own game moves you, LocalControl; where a teleport may land:
    /// TeleportLanding, Ninja.cs.) Mastered: it erases enemy bullets where you leave and land. Look: CardMoves.cs (CardPart.Blink).
    public partial class Game
    {
        /// Its entry (SoldierAbilities, Soldier.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef BlinkDef() => new AbilityDef
        {
            Id = AbilityId.Blink,
            Name = "Blink", Cooldown = 7f, Desc = "Strike down at your cursor as lightning.",
            Capstone = "Erases enemy bullets where you leave and where you land.",
            Bot = b => b.BotDanger > 2.5f,
        };

        const float BlinkRange = 300f;  // (Substitution and a Shadow Step with nobody in reach go this far too)
        const float BlinkSafe = 0.3f, BlinkClear = 120f;  // s you can't be hurt; px, mastered

        void CastBlink(Player p, V2 target, bool cap)
        {
            p.InvulnT = Math.Max(p.InvulnT, BlinkSafe);
            if (cap)
            {
                EraseEnemyBullets(p.Pos, BlinkClear);
                EraseEnemyBullets(target, BlinkClear);
            }
            CardFx(CardPart.Blink, p.Id, StepFrom.HasValue && StepFrom.Value.CloserThan(target, BlinkRange + 60f) ? StepFrom.Value : p.Pos, target, BlinkColor, BlinkFxTime, Sfx.BlinkCast);  // (CardMoves.cs)
        }
    }
}
