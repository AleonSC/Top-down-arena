using System.Collections.Generic;

namespace Arena
{
    // What the match keeps about a player for the Knight's weapons and abilities.
    public partial class Player
    {
        public float CaltropT;  // Caltrop Run (CaltropRun.cs), replicated: seconds of the run left (the speed and the look)
        public int CaltropLeft; public float CaltropAcc; public V2 CaltropLast;  // host: caltrops still to drop, px moved toward the next, where you were last tick
        public bool GauntletDown;  // The Gauntlet (Gauntlet.cs), replicated: it lies on the floor at GauntletRest until it comes back
        public V2 GauntletRest;
        public const int WallPlates = 7;  // Shield Wall: plates across the arc, slot 3 is dead ahead
        public readonly byte[] WallPlate = new byte[WallPlates];  // Shield Wall (replicated): each plate's health, 0 = broken; the wall is up while any plate is left
        public bool WallUp { get { for (int i = 0; i < WallPlates; i++) if (WallPlate[i] > 0) return true; return false; } }
        public int Light;                             // Lightbringer: its light gauge, hits landed toward a Radiant Noon (replicated; Lightbringer.cs)
        public KnuckleMove KnuckleMove;               // Arc Knuckles (ArcKnuckles.cs): what they're doing (replicated)
        public byte KnuckleCount;                     //   and a count of moves (replicated: every screen starts the move when it changes)
        public byte KnuckleStep;                      //   the combo's next step, 0 the Jab to 5 the Meteor Hammer (replicated: the pips)
        public bool KnuckleAir;                       //   up in the air, from the Uppercut until the Hammer or KnuckleHang runs out (replicated: you can't walk or Dodge up there)
        public bool KnuckleHooked;                    //   a Chain Fist's catch is in front of you: the next press is the Haymaker (replicated)
        public bool KnuckleArmed;                     //   a perfect parry armed the Counter Hammer, the next press fires it (replicated)
        public int KnuckleTarget;                     //   the enemy a Chain Fist flies at or holds (replicated; 0 none)
        public byte KnuckleDashes;                    //   times a chain pulled you to a heavy one (replicated: your own game flies you there when it changes)
        public V2 KnuckleDashTo;                      //   where the last one ends (replicated: the host picked it)
        public byte KnuckleGrabKills;                 //   enemies that died while a Chain Fist of theirs had them (replicated: half its cooldown comes off when it changes)
        public int KnuckleGrab;                       //   host: who the Chain Fist caught, until you let go or it lands from a Haymaker (0 none)
        public float KnuckleAirT, KnuckleHookT, KnuckleArmedT;    //   host: how long each of those has left
        public float KnuckleIdleT, KnuckleBufT, KnuckleChainCd;   //   host: since the last move; a click waiting for the move in progress; until Chain Fist is ready
        public bool KnuckleLanded, KnuckleFireWas;                //   host: the last move's first blow landed; Fire down last tick (a click is its edge)
        public float FangCd;                          // Twin Blades: until Twin Fang can be thrown again, counted from the catch (host)
        public byte FangOut;                          // Twin Blades: Twin Fang's sabres (replicated; TwinBlades.cs): 0 in hand, 1 winding up, 2 following the cursor, 3 flying back
        public V2 FangAt;                             //   where the spinning pair is (replicated; Game/TwinBladesLook.cs draws them there)
        public bool LanceRush;                        // Lance: the Rush stance, not the Shield stance (replicated; Lance.cs)
        public float LanceHookCd, LanceVaultCd;       // Lance: until Hook & Haul, the Pole Vault, are ready again (host)
        public bool LancePrimed;                      // Lance: a hook landed, so the next press is the Breaching Thrust (replicated: the fourth pip glows; Lance.cs)
        public float SearCd;                         // Lightbringer: until Searing Dawn is ready again (host)
        public float MercyT;                          // a Lightbringer's ward (Mercy's shaft, a Radiant Noon) is on you for this long (replicated; Game/LightbringerLook.cs draws it)
        public byte Embers;                           // Censer: Embers lit by hits, spent by Lifeline (replicated; Censer.cs)
        public float CenserCd;                        // Censer: until Lifeline can be thrown again (host)
        public int CnHits, CnHitSweep;                // Censer, host: enemies this step has struck; the step that last struck somebody
        public float GlassT, GlassAim;  // Sanctum Glass (SanctumGlass.cs), replicated: seconds the pane has left (0 = none), and the way it faces
        public V2 GlassPos;           // ...its middle (replicated)
        public bool GlassWide;        // ...mastered: wider (replicated)
        public float GlassHealed, GlassCap;  // ...healing it has sent, and its cap (replicated: the cracks and the bar)
        public float StdShieldHp, StdShieldMax;  // the Aegis Standard's shield and its most (AegisStandard.cs), replicated (0 = none)
        public float StdShieldHitT; public bool StdShieldIn;  // host: seconds since a hit (its regen waits), inside an Aegis Standard last tick
        public float CaltropPower = 1f; public bool CaltropMastered;  // host: Caltrop Run's cast
        public readonly float[] WallPlateHp = new float[WallPlates];  // host: Shield Wall plate health
        public float WallPlateMax;                                    // host: what each plate started with
        public bool WallReflect;                         // host: mastered Shield Wall
        public byte Radiance;        // Quarterstaff: the Radiance gauge, 0 to 100 (replicated, lights the lantern and the pips behind you; Quarterstaff.cs)
        public bool StaffGather;     // Quarterstaff: Gathering Light is on (replicated: your own game roots you)
        public float StaffGatherT, StaffCarry;  // host: how long it has run; Radiance toward the next point (Pilgrim's Staff fills it in fractions)
        public int StaffHitSweep, StaffMended;  // host: the step that last struck somebody, and how many of its hits have healed
        public byte GreatStep;       // Greatsword: the move that played last, a Game.GreatMove (replicated; GreatswordChain.cs)
        public readonly System.Collections.Generic.List<int> Skewered = new System.Collections.Generic.List<int>();  // Greatsword: who is on the blade, enemy ids, nearest the hands first (replicated; GreatswordSkewer.cs)
        public float LightCarry;     // host: Lightbringer light toward the next pip (Daybreak fills it in fractions)
        public float GreatGap;       // host: seconds since the last cut
        public int RapierTempo;      // Rapier: Tempo stacks, 0 to Game.RapierTempoMax: one per blow that hits somebody; each makes the moves quicker (replicated, drawn as diamonds behind you; Rapier.cs)
        public float RapierTempoF;   // host: the exact Tempo (it drains a little at a time)
        public float RapierHitAgo = 99f;  // host: seconds since a Rapier blow last hit an enemy (Tempo holds for RapierGrace, then drains)
        public byte RapierGraceLeft; // Rapier: how much of the grace period is left, 0 to 255 (replicated: the arc under the diamonds; 0 = draining)
        public byte RapierStance;    // Rapier: 0 Point, 1 Edge (replicated; Rapier.cs)
        public float RapierSwitchCd, PassataCd, RiposteCd;  // host: until the key changes stance again, and its Passata, Riposte, are ready again
        public byte RapierMove;      // host: the RpMove played last
        public int RapierPlayed, RapierHitPlay;  // host: moves so far; the move that last struck somebody
        public float ExcT, ExcAge, ExcSwing;  // Excalibur (Excalibur.cs), replicated: time left (the draw and the end included; 0 = off), seconds since the cast, the swing number + its progress 0..1
        public float ExcSwingT = -1f, ExcRest;  // host: the swing's clock (-1 = none), how long since the last one ended
        public int ExcStep, ExcHits, ExcCuts;  // host: the last swing's number; enemy hits and shots cut this run (tests)
        public readonly int[] ExcSwung = new int[Game.ExcSwings];  // host: how many of each swing this run (tests)
        public readonly HashSet<int> ExcStruck = new HashSet<int>();  // host: who this swing has hit
        public bool ExcUp, ExcMastered, ExcTabled, ExcPlanted;  // host (ExcUp: the sword is out; its end's two moments gone by)
        public int HorseId;                    // Trojan Horse (TrojanHorse.cs), replicated: the horse zone you ride in (0 = none)
        public float SallyT;                   // replicated: Sally Forth's damage boost left
        public float HorseCd;                  // host: time to your next arrow from the horse
        public int HorseBoards, HorseArrows;   // host: times you climbed in, arrows shot (tests, stats)
        public bool BbBrace;                   // Bulwark Barrier: braced, the weapon-action key held (replicated: the slow, the wide guard, the look; BulwarkBarrier.cs)
        public float BbRam;                    // Bulwark Barrier: Ram soaked into the shield, 0-100 (replicated: the pips)
        public byte BbStored;                  // Bulwark Barrier: shots hanging in the shield's light, sent back by Repulse (replicated: the look)
        public byte HbStance;                  // Halberd: 0 Reaper, 1 Pike (replicated; Halberd.cs)
        public float HbSwitchCd, HbHookCd, HbWhirlCd;  // host: until the key changes stance again, and its Hook, Whirl, are ready again
        public byte HbMove;                    // host: the HbMove played last
        public int HbPlayed, HbHitSweep;       // host: moves so far; the cut that last struck somebody
        public bool BbHeld;                    // host: the weapon-action key is down (the Brace comes back up after a Repulse or a stun)
        public float BbMeleeT;                 // host: until a body leaning on the braced plate counts again (BulwarkMelee)
        public float BbLock, BbIdle, BbBlockT; // host: until the Brace can rise again, since it dropped (Ram drains after BbRamHold), until a block can sound again
        public float BbSwingT = 5f, BbSwingDur;  // host: since the last chain step and its length (the guard narrows while it plays)
        public float BbBlastT;                 // host: until Repulse, winding up, lands (0: none)
        public float HamBatT, HamBatCd;        // Warhammer: Batter Up's wind-up still to go, and until the next (host; Warhammer.cs)
        public byte VgStance;                  // Vowguard: 0 Valor, 1 Sanctuary (replicated; Vowguard.cs)
        public byte VgAtV, VgAtS;              // Vowguard: each stance's place in its chain, the step the next press plays (replicated)
        public byte VgMoveId = (byte)VgMove.None, VgCount;  // Vowguard: the last step's move and a count of steps (replicated)
        public byte VgFaith;                   // Vowguard: Faith, 0-6, spent by finishers (replicated: the pips)
        public byte[] VgChain = VowguardMotion.DefaultPack;  // Vowguard: their chains (VowguardMotion.Pack), from the run's start on every machine
        public float VgT = 99f, VgDur, VgIdle, VgSwitchCd, VgBlockT;  // host only: the step's clock and length, since it ended, the key's and the block sound's cooldowns
        public float VgSlamCd, VgSnapCd;       // host only: until the switch's Slam, Snap, are ready again
        public bool StandOn;                   // Last Stand: planted behind the barrier (replicated; its wear is your health)
        public float StandAim;                 // Last Stand (replicated): where the barrier faces; it turns slowly toward your aim
        public float StandT;                   // host: how long you have been planted
        public bool StandMastered;             // host: a mastered Last Stand takes 5% instead of 10%
    }
}
