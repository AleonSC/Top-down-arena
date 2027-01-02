using System.Collections.Generic;

namespace Arena
{
    // What the match keeps about a player for the Soldier's weapons and abilities.
    public partial class Player
    {
        public float JuggT, JuggArmor, JuggMax;  // the Juggernaut Suit (JuggernautSuit.cs), replicated: time left (0 = off), armour left, armour it went on with
        public bool JuggMastered;                // host: worn with the capstone (bigger shards)
        public int JuggShards;                   // host: flak shards thrown this run (tests, stats)
        public float TankT, TankArmor, TankMax;  // A Literal Tank (LiteralTank.cs), replicated: time left (0 = off), armour left, armour it came with
        public float TankCd;                     // host: until the main gun can fire again
        public float RocketT;                    // Rocket Drop (RocketDrop.cs), replicated: the launcher's time left (0 = off)
        public float FoamT, FoamTank;            // Hazard Foam (HazardFoam.cs), replicated: the sprayer's time left (0 = off), foam left in its tank
        public float FoamGlobT;                  // host: until the next glob
        public bool FoamMastered;                // host: strapped on with the capstone (the foam lasts longer)
        public int FoamGlobs;                    // host: globs sprayed this run (tests)
        public float RocketCd;                   // host: until the launcher fires again
        public bool RocketMastered;              // host: taken with the capstone (longer, bomblets)
        public int RocketShots;                  // host: rockets fired (tests)
        public bool TankMastered;                // host: driven with the capstone (wider blasts)
        public int TankShells, TankCrushes, TankWrecks;  // host: shells fired, enemies run over, tanks blown up this run (tests, stats)
        public float TwinAimL, TwinAimR;  // Twin Rifle Auto: each gun's heading relative to your facing, radians, + toward your right (replicated; TwinRifleAuto.cs)
        public int TwinLock;         // Twin Rifle Auto: the enemy id both guns are locked on, 0 none (replicated)
        public float TwinAutoCd;     // host: Alt can't lock or let go again for this long
        public byte AmmoMove, AmmoSeq;   // Out of Ammo: the beat of Pin and Carve running (1-5: Cross Cut, Rifle Jab, Pincer, Carve, Boot; 0 none) and a count that rises with every beat started (replicated; OutOfAmmo.cs)
        public int AmmoGrab;             // Out of Ammo: the enemy between its rifles, 0 none (replicated)
        public bool AmmoLifts;           // host: they can lift it
        public float AmmoGrabT, AmmoRest;  // host: seconds since they shut on it; until Fire works again after the Mincer
        public byte SwatSeqL, SwatSeqR;  // Out of Ammo: counts that rise with each rifle's swat (replicated)
        public float SwatAngL, SwatAngR; // Out of Ammo: the world angle each rifle last swatted at (replicated)
        public float AmmoSpin;           // Out of Ammo: seconds of Alt's spin left, 0 none (replicated)
        public int AmmoCombo;            // host: the string's next beat, 0-4
        public float AmmoT, AmmoIdle, AmmoCd, AmmoSwatCdL, AmmoSwatCdR, AmmoTick;  // host: seconds into the beat, since the last one, Alt's cooldown, each rifle's swat recovery, the spin's tick
        public int AmmoHits;             // host: how many times this beat has landed
        public byte ScatShells;      // Scattergun: Skeet's shock grenades loaded, 0 to 3, refilling over time (replicated; Scattergun.cs)
        public float ScatAcc;        // host: ScatCharge's exact value (the byte would drop each tick's fraction at the slow reload)
        public byte ScatCharge;      // Scattergun: percent toward the next grenade (replicated)
        public byte ScatBlast, ScatSeq;  // Scattergun: Slamfire's last blast (1-6, 0 none yet) and a count that rises with each (replicated)
        public int ScatStep, ScatLoad;   // host: how far up Slamfire's pace is (0-5: the next blast's place in ScatGap), the shells thumbed in this reload
        public float ScatIdle;           // host: s since it last fired or lost a step
        public readonly HashSet<int> ScatSlammed = new HashSet<int>();  // host: who the last sixth blast has thrown
        public float FfeT;               // Flak Cannon: s left of Fire for Effect (replicated; FlakCannon.cs)
        public float FfeCd, SkipIdle = 9f; public bool SkipBack;  // host: ...its cooldown; Skip Shot: s since the last shell, and whether that was a backhand
        public float ScatCd;             // host: the Scattergun's Alt cools down (TankAlts.cs)
                public byte RepelMeter;      // Air Cannon: the Undertow meter, 0 to 100, filled by blasts that hit (replicated; AirCannon.cs)
        public float RepelMeterF;    // host: the exact meter
        public byte RailHeat;        // Railgun: the heat meter, 0 to 100, filled by shots, emptied by Heat Dump (replicated; Railgun.cs)
        public float RailHeatF;      // host: the exact heat
        public float DumpCd;         // host: Heat Dump's cooldown
        public bool RepelPull;       // Air Cannon: the weapon-action key is held and the Undertow is pulling (replicated; you move at 75% and can't fire)
        public float RepelTickT;     // host: till the pull's next sting
        public float RepelHumT;      // host: till the pull's hum plays again
        public byte HeliGuns;                  // Attack Helicopter: its guns (1, 2 mastered; 0 = not out), replicated (AttackHelicopter.cs)
        public int HeliTgt, HeliTgt2;          // Attack Helicopter: each gun's target's enemy id (0 = none), replicated
        public float HeliLock, HeliLock2, HeliCd, HeliCd2, HeliSpin;  // host: each gun's lock-on and next round, the barrels' spin-up
        public int HeliRounds;                 // host: rounds that hit (tests)
        public float DomeT;                    // Fortress: the dome's time left (replicated; Fortress.cs)
        public V2 DomePos;                     // Fortress: where the dome stands (replicated)
        public int EchoLeft;                   // Riot Repeater: balls still to fire on this trigger pull
        public float EchoT, EchoGap;
        // The Revolver (Revolver.cs). Replicated: the step (RevIdle, RevCharge, RevFan), the rounds loaded for
        // Fan the Hammer, the hammer (cocked, or the pull's time left), the fan's reload left and the Pistol Whip's cooldown left.
        public byte RevStep, RevCharge;
        public bool RevCocked = true;
        public float RevCockT, RevFanReload, RevWhipCd;
        public float RevHoldT;                   // host: how long Fire has been held (-1: wait for a release)
        public int RevFanLeft, RevFanCount;      // host: fan rounds still to go, and in this fan
        public float RevFanNext, RevFanAim, RevBotClick;  // host: until the next fan round; the fan's aim; a bot's next click
        public int GlUsed, GlShot;  // Grenade Launcher: rounds spent, shots fired (replicated; GrenadeLauncher.cs)
        public float GlReload, GlRainCd;  // Grenade Launcher: reload time left, until Danger Close is ready (replicated)
        public float DrawT;                    // Mender's Bow: how long the current draw has been held (replicated; your own is local)
        public float BowRelease;               // Mender's Bow (host): a release waiting to fire, as its draw time; the shooter measures it
        public float BowShotDraw;              // Mender's Bow (host): the draw of the arrow being fired
        public bool BowFocus;                  // Mender's Bow (host): the release waiting to fire was timed in the Focus bar's zone (MendersBow.cs)
        public bool BowShotFocus;              // Mender's Bow (host): the arrow being fired is a Focus shot
        public float ScatterCd;                // host: the Mender's Bow's Scatter cools down for this long (MendersBow.cs)
        public float MountAim;         // replicated: where a Calling's shoulder mount points (SoldierCallings.cs)
        public byte MountSpin;         // replicated: the Shoulder Minigun's spin, 0-255
        public byte TetherTo;          // replicated: the player the Lifeline Tether's beam is on (0 none)
        public int CallingN;           // replicated (byte): shocks since the last full Defib charge; Siege shells towards Bombardment; the Railspike's spikes out; Breach and Clear's loaded slugs
        public float ChanceT;          // host: Second Chance's beam time on a downed ally; the Shoulder Minigun's non-stop fire (Bullet Storm)
        public float SupplyT;               // standing in an open Supply Drop: faster cooldowns, shooting and moving while > 0 (replicated; SupplyDrop.cs)
    }
}
