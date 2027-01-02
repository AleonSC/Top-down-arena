using System.Collections.Generic;

namespace Arena
{
    // What the match keeps about a player for the Elementalist's weapons and abilities.
    public partial class Player
    {
        public int Orbiters;                          // Ice Shards: shards circling you, waiting for an enemy (replicated)
        public bool ShardSpin;                        // Ice Shards: Alt held, the orbit spinning as a contact ring (replicated; IceShards.cs)
        public float LaunchCd;                        // host: until the next one launches
        public float GaleT, GaleAim;    // Gale Wall (GaleWall.cs), replicated: seconds the lens has left (0 = none), and the way it faces
        public V2 GalePos;            // ...where it was cast (replicated)
        public bool GaleWide;         // ...mastered: wider, holds more (replicated)
        public readonly List<int> GaleDots = new List<int>();  // ...each caught shot's place in it, two bytes (replicated; Game.GaleDot)
        public float GalePerShot;     // host: damage each caught shot adds (Momentum Bank)
        public float WwAng;         // Water Ward (WaterWard.cs), replicated: how far the ring of drops has turned
        public readonly List<float> WwOff = new List<float>();   // ...each drop's place on the ring (replicated as a byte)
        public readonly List<float> WwFall = new List<float>();  // ...and its seconds still falling, 0 = landed (replicated as a byte)
        public bool WwWide;         // host: mastered, splashes and bursts reach farther
        public float IceT, IceHp, IceMax;  // Ice Armor (IceArmor.cs), replicated: time left (0 = off), what it can still soak, what it went on with
        public bool IceMastered;           // host: it ends in a burst that hurts
        public float IcePower = 1f;        // ...this strong (the cast's mastery)
        public float IceTickT;             // host: no crack for steady damage until IceT is down to this
        public float NimbusStormCd, NimbusStormT, NimbusZapT;  // host: the Nimbus's Eye of the Storm cooling down, blowing, until its next bolt (Nimbus.cs)
        public float RodT;                     // Lightning Rod: seconds of charge left (replicated; LightningRod.cs)
        public float EyeT, EyeAge, EyeWallR;  // Eye of Calm (EyeOfCalm.cs), replicated: time left (0 = off), seconds since the cast, the wall's full reach
        public float EyeTickT, EyeHumT, EyeHealed;  // host: the damage tick's clock, the hum's, HP healed this run (tests)
        public float CwT, CwLen, CwR;  // Conduit Web (ConduitWeb.cs), replicated: time left (0 = off), its length, the field's full reach
        public float CwPulseT, CwHealed;  // host: until the next pulse, HP healed this run (tests)
        public bool CwUp;  // host
        public int CwWired, CwPulses, CwMostWired;  // host: enemies wired, pulses, most wired at once this run (tests)
        public bool EyeUp, EyeMastered;  // host (EyeUp: it blows, so it gusts when it ends)
        public int EyeHits, EyeSwept, EyeFlung;  // host: damage hits landed, shots gone, enemies caught in the gust (tests)
        public float VortexT, VortexAge, VortexR;  // Vortex (Vortex.cs), replicated: time left (0 = off), seconds since the cast, its radius
        public float VortexTickT, VortexHumT;  // host: the damage tick's clock, the hum's
        public bool VortexUp, VortexMastered;  // host (VortexUp: it blows, so it flings when it ends)
        public float BoltT, BoltAge;  // Living Bolt (LivingBolt.cs), replicated: time left (the channel included; 0 = off), seconds since the cast
        public float BoltLockT;       // host: until the next dash is taken
        public float GlvT, GlvAge, GlvPunch;  // Rock Gloves (RockGloves.cs), replicated: time left (the gather included; 0 = off), seconds since the cast, the punch number + its swing 0..1
        public float GlvCd, GlvSwingT = -1f;  // host: until the next punch is taken, the swing's clock (-1 = none)
        public int GlvStep, GlvJabs, GlvHays, GlvHits;  // host: punches thrown; jabs, Haymakers and enemy hits this run (tests)
        public bool GlvUp, GlvMastered;       // host (GlvUp: the fists are out, so they crumble when GlvT runs out)
        public int BoltHits;          // replicated: enemies hit since the cast (it grows with them)
        public bool BoltUp, BoltMastered;  // host (BoltUp: on, so it ends with the slam)
        public int BoltDashes, BoltShocks, BoltSlammed, BoltSmallHits;  // host: hops, enemies shocked, slammed, hit by a small ball (tests)
        public int VortexHits, VortexSwept, VortexFlung;  // host: damage ticks landed, shots swept away, enemies flung (tests)
        public float ColT, ColAge, ColWind;    // Stone Colossus (StoneColossus.cs), replicated: time left (0 = off), seconds since the cast, the slam (0..1)
        public float ColSlamT = -1f, ColSlamCd, ColSlamAng, ColWalk;  // host: the slam's clock (-1 = none), its cooldown and heading; px walked toward the next step
        public V2 ColLast;                     // host: where you stood last tick (the steps)
        public int ColSide, ColStomps, ColSlams;  // host: the foot that came down last; stomps and slams this run (tests)
        public bool ColSlamHit, ColMastered, ColUp;  // host (ColUp: it stands, so it crumbles when ColT runs out)
        public float BubT, BubR, BubCharge;      // Static Bubble (StaticBubble.cs), replicated: time left (0 = off), its size, its charge
        public float RushT, RushLen;           // ...Static Rush from its burst, replicated: time left, how long it was
        public float BubZapT;                   // host: until the next feed crackle
        public bool BubUp, BubMastered;          // host
        public int BubEaten, BubFed, BubBursts, BubFizzles, BubRushed;  // host: shots eaten, enemy touches, full bursts, smaller pops, Static Rushes given this run (tests)
        public int RodArcs;                    // host: how many enemies each bolt arcs on to (2, 3 mastered)
        public int SsMask, SsSide = Game.SsPerSide;  // Stonespear: the spears up (a bit a slot) and how many a side (replicated; Stonespear.cs)
        public float BallLobReadyAt;  // host: when a ball weapon's Lob is ready again, on the host clock (BallLob.cs)
        public int FlStep;                     // Frost Lance: the chain's next step, 0-3 (host; FrostLance.cs)
        public float FlIdle;                   // Frost Lance: since the last step (host: FlComboReset starts the chain over)
        public bool FlRime;                    // Frost Lance: a perfect parry primed the Rime Counter (replicated: the glow)
        public float WinterfallReadyAt;        // Frost Lance: host: when it can be hurled again, on the host clock (Winterfall.cs)
        public byte WcStance;                  // Wind Clash: 0 Gust, 1 Whirl (replicated; WindClash.cs)
        public float WcDashCd, WcClapCd, WcSwitchCd;  // host: until Tailwind, Thunderclap and the key itself are ready again
        public byte WcMove;                    // host: the WcMove played last
        public int WcPlayed;                   // host: moves so far
        public int SsLock;                     // Stonespear: the enemy a volley is going at, 0 none (replicated: the lock ring)
        public float SsAge, SsCdT, SsWindT, SsVolleyT;  // host only: since the slam landed, until the next slam, the wind-up left, until the next volley spear
        public bool SsHad;                     // host only: spears were up last tick
        public V2 SsLockAt;                    // host only: where the volley was aimed
        public readonly List<int> SsQueue = new List<int>();  // host only: the volley's slots still to go, in order
        public readonly List<int> ArcTags = new List<int>();  // Arc Lightning: the enemies tagged this draw, in order (replicated; ArcLightning.cs)
        public float ArcTagT, ArcIdleT, ForkCdT;  // host only: until the next tag, how long tags have sat with no draw, Forked Volley's cooldown
        public V2 ArcFrom;                     // host only: where the chain's next hop leaves from
        public readonly List<Game.ArcHit> ArcHits = new List<Game.ArcHit>();  // host only: chain and fork hits still to land
        public float GustT;                      // a Gust Gate's speed boost left (GustGate.cs); replicated, for the speed and the look
        public float GustCd;                     // host: time before another Gust Gate pass can boost
        public V2 GustLast; public bool GustSeen; // host: where this player stood at the last zone tick (and whether that was set), for Gust Gate's crossing test
        public bool RadiantOn;              // host: Radiant Orb: the ball is out of your hand (RadiantOrb.cs)
        public bool StaticOn;               // Static Shock: the cone is out (replicated; StaticShock.cs)
        public bool FtOn, FtBallOn;         // the Flamethrower and its variants: the stream is out; the ball is out (replicated; FlameStream.cs)
        public float FtLen, FtCool;  // ...the stream's length, until it relights after a ball (replicated)
        public V2 FtBallPos;                // ...where the ball is (replicated)
        public byte FtBall;                 // ...the ball's durability, 0-100 (replicated)
        public bool FtLive;                 // host: the stream weapon was in use this tick (TickFlameStream ran)
        public float FtHoldT, FtTapCd, FtBallDurF;  // host: Fire held so long, until a tap's wave can go again, the ball's durability unrounded
        public V2 FtBallVel;                // host: the ball's speed
        public V2[] FtChain;                // host: the stream's chain (each screen runs its own for the look)
        public readonly Dictionary<int, float> FtBallTouch = new Dictionary<int, float>();  // host: enemies the ball touched, until it can hurt each again
        public V2 FtBallDisp, FtBallDispVel;  // where this screen draws the ball
        public float ArcCd;                 // host: until the Arc Cannon can go again
        public V2 RadiantPos;               // host: ...and where it is
        public bool MetHeld;  // this machine only: your Meteor's key is down, at half speed (Meteor.cs)
    }
}
