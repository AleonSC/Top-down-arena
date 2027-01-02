namespace Arena
{
    // What the match keeps about a player for the Summoner's weapons and abilities.
    public partial class Player
    {
        public float ScentT;           // host: Alpha Call's Blood Scent, which makes the frenzy build with each bite (Legion's frenzy stays flat)
        public byte PackKills;                        // Wolf Whistle: kills towards the next wolf (replicated; WolfPack.cs)
        public bool PackStarted;                      // host: the Wolf Whistle's starting wolves came
        public int PackGiven;                         // host: how many starting wolves (extra projectiles and Barrage add to them) have come
        public float BearRushT, BearRushWait;         // host: the Bear Totem's Bear Rush running (less damage taken) and its cooldown (BearTotem.cs)
        public float BearJoinT, BearJoinAim;          // host: how much longer the Bear does a move at your side, and which way
        public int BearJoinSide;                      //   on your right (1) or left (-1)
        public float BoneFuseCd;             // host: the Bone Guard's Ossuary Fusion cooling down (BoneGuard.cs)
        public byte BoneCharge;              // Bone Guard: enemies hit toward the next Skeleton Guard (replicated: the ring under your feet; BoneGuard.cs)
        public float ArmT, ArmAge;    // Iron Armadillo (IronArmadillo.cs), replicated: time left (the curl included; 0 = off), seconds since the cast
        public float ArmSpd, ArmBashCd;  // host: its rolling speed (from how you move), until the next wall bash counts
        public V2 ArmLast;            // host: where you were last tick
        public bool ArmMastered;      // host
        public int ArmHits, ArmBashes, ArmRicochets, ArmSlams;  // host: counts (tests)
        public float RmT, RmAng, RmLen;  // Rodent Minigun (RodentMinigun.cs), replicated: seconds since the cast (0 = off), the portal's heading, its full-fire time
        public float RmAcc, RmPw;        // host: rodents owed to the next tick, the cast's mastery power
        public int RodentsFired;         // host: rodents fired this run (tests, stats)
        public int MammothTramples;      // host: enemies a Mammoth Fall trampled this run (tests)
        public float Cinder = Game.CinderMax;  // Wyvern Staff: the Cinder meter (replicated; WyvernStaff.cs)
        public float WyvSlamCd, WyvTick, WyvFoes;  // host: the Wyrm Slam cooling down, the breath's next tick, enemies in the gale (WyvernStaff.cs)
        public float HoneyFill = Game.HoneyMax;  // Honeybee Staff: the honey meter (replicated; HoneybeeStaff.cs)
        public bool HoneyOn;                   // Honeybee Staff: spraying (replicated)
        public float HoneyWait, HoneyGlobT;    // host only: until the meter refills; until the next glob
        public bool HoneyHeld;                 // host only: Alt is held (a dry staff refills once it's let go)
        public readonly EnemyType[] PactType = new EnemyType[2];  // host: Force Pact: the enemy type each pact slot holds (slot 1 is the mastered second thrall; ForcePact.cs)
        public readonly bool[] PactSet = new bool[2];
        public readonly float[] PactCd = new float[2];    // host: until the slot's thrall arrives
        public readonly V2[] PactAt = new V2[2];          // host: where a freshly bound thrall appears (it is bound where the enemy stood)
        public readonly bool[] PactBinding = new bool[2]; // host: the pact is still binding (PactAt), not respawning at your side
        public byte PactRez;         // replicated: how far along the soonest respawn is, 1..255 (0: none waiting; Game/ForcePactLook.cs)
        public float ChitinHp;              // Hive Censer chitin: a barrier that wears off and takes hits first (replicated; HiveCenser.cs)
        public bool HiveOn;                 // Hive Censer: pouring (replicated)
        public V2 HivePour, HivePourDisp;   // ...where the insects come out (replicated), and where this screen draws it
        public float HivePourT, HiveCallT, HiveCallCd;  // host: the pour's stat clock; Hive Call's rush left and cooldown
        public V2 HiveCallAt;               // host: where Hive Call sends the swarms
    }
}
