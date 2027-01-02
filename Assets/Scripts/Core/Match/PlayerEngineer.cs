namespace Arena
{
    // What the match keeps about a player for the Engineer's weapons and abilities.
    public partial class Player
    {
        public float BotCd;          // host: Engineer: seconds until a broken robot can be summoned again (EngineerBots.cs)
        public bool BotFireWas;      // host: Engineer robot weapons: Fire was held last tick (a fresh click on an enemy sends the robot at it)
        public float BotSummonT;     // host: a robot was just summoned: no attack for this long (or until Fire is let go)
        public float DraftCarry;     // host: Engineer: Draftsman's part-vectors not yet paid
        public float RivetReadyAt;  // host: when the Rivet Gun's Rivet Fan is ready again, on the host clock (RivetGun.cs)
        public float BumbleCd;  // host: the Bumble Remote's Swarm Burst cooling down (BumbleRemote.cs)
    }
}
