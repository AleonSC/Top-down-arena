using System.Collections.Generic;

namespace Arena
{
    // What the match keeps about a player for the Hemomancer's weapons and abilities.
    public partial class Player
    {
        public float DebtT;                           // Hemomancer: Blood Debt's window, paid-in-full bonus included (replicated; BloodDebt.cs)
        public float Debt, DebtOwed;                  // Blood Debt: health still owed, and what the cast took (replicated, to draw the ledger)
        public float DebtRepay = 1f;                  // host: Blood Debt's repayment multiplier (mastery, Usury, power)
        public bool SprayOn;                          // Arterial Spray is gushing (replicated; ArterialSpray.cs)
        public float VeinPoolT;                       // Vein Rush: sunk in the pool, drawing the vein (replicated; VeinRush.cs)
        public float SprayT, SprayTick, SprayPower = 1f;  // host: how long it has run, until the next damage tick, mastery power
        public bool SprayMastered;                    // host: a mastered spray washes away enemy bullets
        public float BloodReserve;                    // Sanguine Orb: heal reserve filled by hitting enemies (replicated, whole points)
        public float CoatT;                           // coated in a Sanguine Orb's healing blood: heals while it lasts (replicated)
        public int CoatBy;                            // host: who coated them
        public float CoatPower = 1f;                  // host: and how strongly (extra projectiles)
        public int Clot, ClotMax = 5;                 // Blood Lash: Clot stacks and the most it can hold (replicated)
        public float ClotT;                           // host: until the next Clot stack fades
        public readonly List<int> Chains = new List<int>();      // Blood Lash: the enemies chained (replicated; BloodLash.cs)
        public readonly List<byte> ChainLinks = new List<byte>(); // and the links on each (replicated)
        public readonly List<float> ChainT = new List<float>();  // host: until each chain's next link fades
        public int BsTarget;                          // Blood Brawler: the marked enemy (replicated; BloodBrawler.cs); BsT: the thread's time left (replicated)
        public float BsT;
        public float PuppetT, PuppetArc, PuppetCd;    // its Puppet Flail (BloodBrawlerPuppet.cs): s since the press (0: none) and the angle it starts from (replicated); cooldown (host)
        public int PuppetSrc, PuppetTurns;            // who is in the claws, and its rounds (0: too heavy to lift, hammered instead); replicated
        public V2 PuppetFrom, PuppetTo;               // where it was grabbed, and where it lands (replicated)
        public readonly Dictionary<int, float> PuppetHits = new Dictionary<int, float>();  // host: who it was swung into, and when
        public float HarvestClock, HarvestBlood, HarvestHold;  // Crimson Harvest (CrimsonHarvest.cs), all replicated: seconds since the cast, blood in the ball, and the hold's length (0 = no ball)
        public float RainClock;  // Sanguine Rain (SanguineRain.cs), replicated: seconds since the cast (0 = not raining)
        public float RainAcc;    // host: until the next heal tick
        public float TitheClock;  // Vein Tithe (VeinTithe.cs), replicated: seconds since the cast (0 = not holding anyone)
        public readonly List<int> Tithed = new List<int>();  // Vein Tithe: the enemies held right now, in the order the tendrils reach them (replicated)
        public readonly Dictionary<int, float> TitheStrikes = new Dictionary<int, float>();  // host: when (by TitheClock) each one's artery strikes it
        public float TithePower = 1f;  // host: the cast's ability power, for the burst at its end
        public bool TitheSqueezed;  // host: the ending's sound is out
        public bool HarvestMastered;  // (host)
        public float RvT, RvLen;  // Blood Ravager (BloodRavager.cs), replicated: seconds since the cast (0 = off), its length
        public float RvPw, RvLashCd;  // host: the ultimate's power at the cast, until the next lash is taken
        public RavagerGait RvGait;  // host: the legs' walk (where a foot lands, it stomps)
        public readonly List<Game.RavagerLash> RvLashes = new List<Game.RavagerLash>();  // host: the legs lashing now
        public float BoilT, BoilLen;  // Blood Boil (BloodBoil.cs), replicated: seconds since the cast (0 = off), its length
        public int RvLashCount, RvLashHits, RvStomps, RvTrampled, RvRams;  // host: lashes, lash hits, steps landed, enemies stomped, rams (tests)
        public float GolT, GolAge, GolCoats, GolPunch;  // Blood Golem (BloodGolem.cs), replicated: time left (0 = off), since the cast, armour in coats (the gather's count before it forms), the punch number + its swing 0..1
        public float GolArmor, GolPer, GolPunchCd, GolSwingT = -1f, GolLandT = -1f, GolClotCd, GolPaid;  // host: the armour, a coat's worth, the swing's cooldown, clock and time left till it lands, Hurl Clot's cooldown, coats paid for
        public int GolStep, GolNeed = -1, GolShown, GolBurst, GolRipped, GolPunches, GolSlams, GolKills;  // host: punches thrown, coats to pay, coats shown (the shedding), the last collapse's coats; counts for tests
        public bool GolUp, GolMastered;  // host (GolUp: on, so it collapses when it ends)
        public float SacT, SacAge;              // Sacrificial Ritual (SacrificialRitual.cs), replicated: time left (0 = off), seconds since the cast
        public V2 SacBody;                      // ...where your body lies (replicated while on)
        public int SacKills;                    // ...kills' worth stored so far (replicated while on)
        public float SacClawCd;                 // host: until the next scythe swing
        public bool SacUp, SacMastered;         // host (SacUp: on, so it returns you when it ends)
        public int SacClaws, SacReturns;        // host: swings and returns this run (tests)
        public float HbT;                       // Heartbeat (Heartbeat.cs), replicated: seconds since the cast (0 = off)
        public bool HbMastered;                 // host
        public int HbBeatCount, HbHits, HbOrbs; // host: beats, wave hits and blood orbs from its kills this run (tests)
        public float HbPaid;                    // host: health the beats have cost this run (tests)
        public float HsT;                       // Heart of the Swarm (HeartOfTheSwarm.cs), replicated: seconds since the cast (0 = off)
        public int BgBursts;                    // host: Blood Garden saplings of yours that burst into an orb (BloodGarden.cs; tests)
        public V2 HsPos;                        // ...the heart, following the cursor (replicated while on)
        public bool HsMastered;                 // host
        public int HsBeatCount, HsPulls;        // host: beats and enemy pulls this run (tests)
        public float HsHealed;                  // host: health the beats have healed this run (tests)
        public float BlastTideCd;              // Blood Blast: Crimson Tide's cooldown (host; BloodBlast.cs)
        public byte BlastStep;                 // Blood Blast: the chain's last step, 1-5 (0: none yet; host; BloodBlast.cs)
        public bool ShellOn;                   // Blood Shell is up (replicated; its wear is your health)
        public bool ShellMastered;  // host: a mastered shell erases bullets as it bursts
        public float ShellT, ShellPower = 1f;  // host: how long it has stood; mastery power
        public byte HfMode, HfPhase, HfBpm = 60, HfBeats;  // Heart Flail: its move (Game.HfRest ...) and the part of it, beats a minute, beats so far (replicated; HeartFlail.cs)
        public float HfT, HfCd, HfZ;        // Heart Flail: time in the move, Open Heart's cooldown, how high the heart is (replicated)
        public int HfSide, HfHeld;          // Heart Flail: which way round it goes, +1 or -1; the enemy its chain has caught, 0 none (replicated)
        public V2 HfPos, HfVel;             // Heart Flail: where the heart is and how fast it goes (replicated)
    }
}
