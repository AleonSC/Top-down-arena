using System.Collections.Generic;

namespace Arena
{
    // What the match keeps about a player for the Arcanist's weapons and abilities.
    public partial class Player
    {
        // The Arcanist (Arcanist.cs). Replicated (SyncArcanist): the enemies Kinetic Grasp's knot holds and whether it's been thrown,
        // the Orbit Shards' guard (Alt held), Runic Array's time left (its rift). Host: how long the knot has been held.
        public readonly List<int> KgHeld = new List<int>();
        public bool KgThrown;
        public bool ShardGuard;
        public int ShardCaught;          // replicated: shots Shard Guard holds, fired back when Alt is let go (Refract, OrbitShards.cs)
        public float ArrayT, KgT;
        // Glyph Stylus (GlyphStylus.cs), host only (the glyphs carry what clients see): the Mend set is in the ring, the switch's
        // time left, and the wait before the stowed set starts reloading.
        public bool GlyphMend;
        public float GlyphSwap, GlyphWait;
        // Telekinetic Crush (TelekineticCrush.cs). Replicated: the grip is open, and the force meter (0-1). Host: the grip's zone and
        // velocity, how long it has been open, the time since it closed (recharge waits CrushDelay), the burnout lockout, its mastery.
        public bool CrushOn;
        public float CrushMeter = 1f;
        public int CrushZone;
        public V2 CrushVel;
        public float CrushT, CrushOff, CrushLockT;
        public float PsT;                      // Possess (Possess.cs), replicated: time left (0 = off)
        public int PsEnemy;                    // ...the enemy you're in (replicated while PsT > 0)
        public V2 PsBody;                      // ...where your body stands as a statue (replicated while PsT > 0)
        public float PsFireCd, PsLinkCd;       // host: until the host's next attack, until the next Soul Siphon beam
        public bool PsUp;                      // host
        public int PsAttacks;                  // host: attacks made in a host this run (tests)
        public float PsHealed;                 // host: HP Soul Siphon healed this run (tests)
    }
}
