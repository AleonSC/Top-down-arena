using System;

namespace Arena
{
    /// How a bot likes to play, on top of its skill (Docs/BotAi.md step 14). Lobby bots get one at random
    /// (PartyBots.cs), so a party of them doesn't play as one; the F1 bot and the lab's bots stay Balanced, so the
    /// benchmarks measure the same bot every time.
    ///   Aggressive: fights nearer (Range), takes a little more risk before it dodges, spends its ultimate without
    ///     waiting on a teammate's.
    ///   Cautious: stands farther off, keeps a wider margin round shots, takes cover sooner when hurt.
    ///   Support: stays by the most hurt teammate whatever its role, and is first to a downed one.
    public enum BotStyle : byte { Balanced, Aggressive, Cautious, Support }

    public partial class Game
    {
        public BotStyle BotStyle;  // this game's bot's style (lobby bots: PartyBots.cs)

        /// Scales the distance the bot likes to fight from.
        float StyleRange => BotStyle == BotStyle.Aggressive ? 0.75f : BotStyle == BotStyle.Cautious ? 1.2f : 1f;

        /// Added to its skill's margin round shots (px).
        float StyleMargin => BotStyle == BotStyle.Aggressive ? -1.5f : BotStyle == BotStyle.Cautious ? 3f : 0f;

        /// The health share below which it wants cover.
        float StyleCoverHurt => BotStyle == BotStyle.Cautious ? 0.7f : BotStyle == BotStyle.Aggressive ? 0.3f : CoverHurt;

        /// Whether it waits after a teammate's ultimate before spending its own.
        bool StyleWaitsOnUlts => BotStyle != BotStyle.Aggressive;

        /// A style for a new lobby bot.
        public static BotStyle RandomStyle(Random rng) => (BotStyle)rng.Next(4);
    }
}
