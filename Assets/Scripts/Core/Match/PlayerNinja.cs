using System.Collections.Generic;

namespace Arena
{
    // What the match keeps about a player for the Ninja's weapons and abilities.
    public partial class Player
    {
        public float DashHeal = 1f, DashRadius;  // host: the footprints it leaves heal this much more, and are this wide
        public V2 DashLast;   // host: where the last footprint went down
        public float VanishT;                         // Ninja: Vanish (replicated)
        public int PlateN;                            // Ninja: Ceremonial Armor's plates up (replicated; CeremonialArmor.cs)
        public float PlateClock, PlateNewT, PlateMax; // ...their turning clock, the newest one's drop-in left, a full plate's health (replicated)
        public readonly float[] PlateHp = new float[Game.CerePlateMax];  // ...each plate's health (replicated as a byte of PlateMax)
        public bool PlateBurst;                       // host: mastered, a breaking plate bursts
        public int SbN;                               // Ninja: Senbon Seekers' needles held (replicated; SenbonSeekers.cs)
        public float SbClock, SbNewT;                 // ...their schooling clock, the last cast's flourish left (replicated)
        public bool SbCap;                            // ...mastered: holds 12 (replicated, for the key's cap)
        public float SbGapT, SbPw = 1f;               // host: until the next launch; the cast's power
        public V2 VanishFrom;                         // where enemies last saw you before you vanished (replicated since 158: the smoke bank is drawn there)
        public float OrbitT;                          // Ninja: Blade Fan's kunai still orbiting you, seconds left (replicated)
        public int OrbitN;                            // ...and how many there are (replicated)
        public float OrbitClock;                      // host: counts up while they orbit, for each enemy's 0.5 s between cuts
        public readonly Dictionary<int, float> OrbitCut = new Dictionary<int, float>();  // host: enemy id -> OrbitClock of its last cut
        public int NeedleN;                           // Acupuncture Needles in you, each healing over time (replicated: drawn in your body)
        public float NeedleT;                         // until they fall out (replicated); each new one starts it again
        public float NeedleHps;                       // host: how much each needle heals a second
        public int NeedleBy;                          // host: who placed the last one
        public V2 KunaiMark;                          // Dragon Fang Kunai: where it bit last or stopped, to blink to (replicated)
        public float KunaiMarkT;                      //   for this much longer (replicated)
        public float FangBuffer;                      // host: a Dragon Fang click kept this much longer, to throw once one is ready (DragonFangKunai.cs)
        // The Katana (Katana.cs; Docs/KatanaCombo.md): the combo's next step (0-4 a quick slash, 5 Engetsu, 6 the Momentum Burst), the last move
        // (the same, or 7 the Hayate dash) and a count of them (your own game steps or plants you as it changes, and the pose follows it).
        public byte KatanaNext, KatanaStep, KatanaCount;  // (all replicated)
        public byte BoStance;                         // Bo Staff: 0 River, 1 Mountain (replicated; BoStaff.cs)
        public byte BoRiver, BoMountain;              // Bo Staff: each stance's place in its chain, the step the next press plays (replicated)
        public byte BoCode, BoCount;                  // Bo Staff: the last step's code (stance * 8 + step) and a count of steps (replicated: your game moves you)
        public float BoT = 99f, BoAim, BoSwitchCd, BoKickCd, BoGateCd;  // host only: since the last step and its aim, until the key switches again, until each way's move is ready
        public float KatanaIdle, KatanaDashCd;      // host (Katana): time since the last move (the combo starts over after a while); until the next dash
        public byte KusariMove, KusariStep;           // Kusarigama: what's playing (Game.KusariCut ... KusariDragnet, 0 none), and the string's last piece (replicated; Kusarigama.cs)
        public float KusariT, KusariRate = 1f, KusariAim;  //   how far into it (s at its own speed), how fast it plays, the way it was aimed (replicated)
        public float KusariFar;                       //   how far out the Slam lands, or how far the Chop leaps (replicated)
        public float KusariGap, KusariLock;           // host: seconds since the last piece was over (below 0 while it holds Fire); seconds before the next Dragnet
        public readonly System.Collections.Generic.List<Game.KusariCaught> KusariNet = new System.Collections.Generic.List<Game.KusariCaught>();  // host: who the Dragnet has
        // The Fuma Shuriken (FumaShuriken.cs; Docs/FumaRework.md). Replicated: the stance (0 Throw, 1 Orbit); its move (FumaMotion.cs; 0 none), when that
        // started, how fast it plays, its aim and where the star came into it from; the stars out; stolen stars; the clock all of that goes by; and the
        // circle's anchor (angle FumaAng0 at clock FumaClk0, turning FumaSpin radians a second, easing out from FumaR0 since FumaOutAt), so every screen
        // works out the same star from the clock alone; when the last shot was stolen.
        public byte FumaStance, FumaMove, FumaStars, FumaMinis;
        public float FumaClock, FumaAng0, FumaClk0, FumaSpin, FumaR0, FumaOutAt, FumaMoveAt, FumaRate = 1f, FumaLashAim, FumaFromA, FumaFromR, FumaMiniAt;
        public float FumaFastT, FumaRevCd, FumaSwitchCd, FumaReelCd, FumaFlingCd, FumaMult;  // host: Reversal's speed-up left, its cooldown; until the key switches again, Reel In and Fling Off are ready; the move's damage against its own
        public V2 FumaHome; public bool FumaHomed;  // host: where the star left the hand in this move
        public int FumaPass, FumaMarks;             // host: which of the move's passes it's in, and the enemies struck in it
        public readonly Dictionary<int, float> FumaCut = new Dictionary<int, float>();  // host: who (and, thrown, by which star: FumaSaw) -> FumaClock of the star's last cut
        public readonly List<int> FumaMiniFrom = new List<int>();  // host: who fired each stolen shot
        public byte StarStance;                       // the Shuriken's stance: 0 the skipping stars, 1 the Great Star (GreatStar.cs; replicated)
        public float StarSwitchCd, StarCatchCd;       // host: the stance switch's cooldown; the wait after the Great Star is caught
        public bool StarRiding;                       // on the Great Star, out on a route (every game works it out from the star: GreatStar.cs)
        public byte StarStep;                         // host: the last throw's place in the Shuriken's three (2: the two stars; Shuriken.cs)
        public float StarIdle = 9f;                   // host: s since it
        public float HpcT;                     // Hundred Paper Cranes (HundredPaperCranes.cs), replicated: seconds since the cast (0 = off)
        public int HpcN;                       // ...cranes still in the ring (replicated while on)
        public int HpcGone, HpcHits;           // host: cranes released this cast; cranes that hit this run (tests)
        public float HpcDealt;                 // host: crane damage this run (tests)
        public float OmT, OmLen;               // Oni Mask (OniMask.cs), replicated: time left (0 = off), how long it will have lasted
        public bool OmCap;                     // host: this cast is mastered
        public int OmKills;                    // host: kills this cast (tests)
        public float OmAdded;                  // host: seconds kills added this run (tests)
        public float FpT, FpAge, FpStageT;  // Forbidden Path (ForbiddenPath.cs), replicated: beast time left (0 = off), seconds since the cast, seconds into the stage
        public byte FpStage;                // ...the combo stage running (0: none, 1 Pounce .. 5 Gate; replicated)
        public int FpTarget = -1;           // ...the locked enemy's id (-1: none; replicated)
        public V2 FpAt, FpFrom;             // ...the stage's anchor (the target where it started) and where you stood (replicated)
        public byte FpNext = 1;             // host: the stage the next Fire starts
        public float FpIdle;                // host: seconds since the last stage ended (the combo starts over after FpReset)
        public bool FpUp;                   // host
        public readonly int[] FpShades = new int[3];  // host: Shadow Rend's three targets (ids; -1: none)
        public int FpHits, FpKills, FpStages;  // host: combo hits, kills and stages this run (tests)
        public float ApT, ApLinkT;            // Astral Projection (AstralProjection.cs), replicated: time left (0 = off); on a host, held up while a tether is on them
        public int ApHost;                     // ...the player the spirit rides (your own id: your body; replicated)
        public V2 ApPos;                       // ...the spirit (replicated)
        public float ApFireCd, ApSwapCd;       // host: until the next bolt, until the next switch
        public bool ApUp, ApMastered, ApParryWas;  // host (ApParryWas: the parry key was held last tick)
        public int ApBolts, ApSwaps;           // host: bolts and switches this run (tests)
        public float ApHealed;                 // host: HP healed this run (tests)
        public int PppPresses;                 // Pressure Point Press (PressurePointPress.cs), host: presses this run (tests)
        public int FsgCuts, FsgKills;          // Five Shadow Gong (FiveShadowGong.cs), host: cuts and kills this run (tests)
        public float SpT, SpAge, SpWind, SpAng;  // Spirit Avatar (SpiritAvatar.cs), replicated: time left (0 = off), seconds since the cast, the cleave (0 none, 0..1 wind-up, 1..2 sweep), its heading
        public float SpCastT = -1f, SpCd;      // host: the cleave's clock (-1 = none), its cooldown
        public int SpCleaves, SpSwallowed;     // host: cleaves and shots swallowed this run (tests)
        public bool SpMastered, SpUp;          // host (SpUp: it's out, so it bursts when SpT runs out)
        public readonly HashSet<int> SpHit = new HashSet<int>();  // host: enemies this cleave has struck
        public bool DogmaOn;                   // Dragon's Dogma: the dragon is out (replicated; DragonsDogma.cs)
        public V2 DogmaHead;                   // Dragon's Dogma: its head (replicated while it's out)
        public int DogmaTgt;                   // Dragon's Dogma: the enemy it's after (0 = none; replicated while it's out)
        public float DogmaAng, DogmaAge;       // host: its heading, seconds out
        public bool DogmaHealOn;               // host: mastered (each enemy devoured heals)
        public int DogmaEaten, DogmaBites;     // host: enemies devoured, big ones bitten (tests)
        public readonly System.Collections.Generic.List<V2> DogmaTrail = new System.Collections.Generic.List<V2>();  // every game: the points the head has passed (UpdateDogmaView)
        public V2 DogmaDisp;                   // every game: the head on screen
        public float DogmaSince, DogmaSink;    // every game: seconds since it came out; how far the body has drained back in
        public byte NunStance;                 // Nunchaku: 0 Storm, 1 Windmill (replicated: you walk slower, the wheels send shots back; Nunchaku.cs)
        public byte NunCode, NunCount;         // Nunchaku: the last step's code (stance * 8 + step) and a count of steps (replicated: your game moves you)
        public int NunSwats;                   // Nunchaku: shots deflected since the last volley, up to NunSwatCap (replicated: the pips)
        public float NunT = 99f, NunSwitchCd, NunRotorCd, NunFallCd;  // host only: since the last step, until the key switches again, until each way's move is ready
        public int NunVolley, NunVolleyK;      // host only: bolts of the volley still to go, and gone
        public float NunVolleyT;               // host only: until the next of them
        public readonly Dictionary<int, float> NunDiscHit = new Dictionary<int, float>();  // host only: each enemy a disc hit, and how long until it can again
        public byte NodStance;                 // Nodachi: 0 Arashi (Storm), 1 Mamori (Guard) (replicated; Nodachi.cs)
        public byte NodStorm, NodGuard;        // Nodachi: each stance's place in its combo, the step the next press plays (replicated)
        public byte NodCode, NodCount;         // Nodachi: the last step's code (stance * 8 + step) and a count of steps (replicated: your game moves you)
        public float NodT = 99f, NodSwitchCd, NodEbbCd, NodSurgeCd;  // host only: since the last step, until the key switches again, until each way's move is ready
        public byte TtDanceN;               // Twin Tessen: how many the Swallow Dance passes, 0 not dancing (replicated; TwinTessen.cs)
        public V2[] TtDance;                // ... where it began and where it goes past each of them (replicated while it's on)
        public int[] TtDanceOn;             // host: whom it passes there
        public float TtDanceT, TtDanceCd;   // host: how far into it; until it can go again (replicated)
        public float TtTailT;               // Tailwind from a Twin Tessen: time left (replicated; faster moving)
        public float CrSurgeT, CrSurgeMax;  // a Chakra Surge from Chakra Reserves: time left, and how long it was (replicated; ChakraReserves.cs)
        public byte TtBreeze;               // Twin Tessen: Breeze, 0-100 (replicated: the meter, a full bar sends the next Swallow Dance past two more)
        public float TtBreezeF;             // host: Breeze unrounded
    }
}
