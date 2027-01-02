using System;
using System.Collections.Generic;

namespace Arena
{
    // A bullet, a player's or an enemy's.
    public class Bullet
    {
        public int Id;
        public Sfx? SoundOverride;  // host: the sound it was spawned with when that isn't its kind's or weapon's own (an ability's shotSfx); sent in Msg.Spawn
        public byte Kind;
        public V2 Pos, Vel;
        public V2 Prev;           // host only: where it was before this tick's move (Combat.Enters), once HasPrev
        public bool HasPrev;
        public V2 From;           // where whoever fired it stood: from right behind a low wall it goes over (LowWalls.cs)
        public float AngVel, Life, Radius, Dmg;
        public float Life0;       // its lifetime when fired (for drawing it aging: the Flamethrower's flames)
        public float Charge;      // replicated: a Fireball, Waterball or Earthball's charge, 0 a tap to 1 full (its size: BallCharge.cs)
        public int Owner, Pierce, LastHit;
        public int PrevHit;       // host: the enemy hit before LastHit, so a piercing shot inside two overlapping enemies doesn't hit them by turns
        public List<int> Within;  // host: everyone a piercing shot has hit and not left yet (null until it pierces one): it hits each once as it passes, however many overlap
        public int Shooter;       // host only: the enemy that fired it, when known (0: not known); the Juggernaut Suit's flak goes back at it
        public bool FromWeapon;   // host only: fired by the player's gun (for accuracy)
        public bool Siphon;       // host only: a possessed enemy's shot: half its damage heals an ally (Possess.cs)
        public bool WeaponDmg;    // host only: its hits are the weapon's in the session recording (FromWeapon, or launched later by it: Ice Shards, hammer throws)
        public float Splash;      // host only: explosion radius on impact
        public int Beaten;        // host only: the players a Defib Cannon beat has reached, a bit each (DefibCannon.cs)
        public byte CallShot;     // host only: a Soldier Calling weapon's shot, its CallingId (stuns, shoves, bursts: SoldierCallings.cs)
        public bool Full;         // a full-charge Defib shock or Railspike (SoldierCallings.cs; sent in Msg.Spawn, protocol 599)
        public bool Nails;        // host only: a Railspike's spike that stays in who it hits (Railspike.cs)
        public int Hellfire;      // host only: a Calling demon's fireball with this many Hellfire cards: its burst leaves the ground burning (Callings.cs)
        public V2 FallOrigin;     // host only: a Double Barrel pellet: where it left the gun, for its damage falling off with distance (DoubleBarrel.cs)
        public bool PointBlank;   // host only: a Scattergun pellet (double damage and a shove up close)
        public bool Slam;         // host only: one of Slamfire's sixth blast (Scattergun.cs)
        public ShotLook Look;     // its shape: a dart (aimed), a crescent (curving) or round (sent with its spawn; Readability.cs)
        public Bullet Sent;       // host only: its entry in the spawn message still to go out (so its Look can be set after)
        public byte Stitch;       // host only: a round of the Burst SMG's third burst, 2 its last (BurstSmg.cs)
        public bool Grazed;       // host only: it already skimmed past a player (each shot grazes once; Graze.cs)
        public bool Suppressive;  // host only: a Riot Repeater ball, which slows how fast what it hits shoots
        public int Skips;         // host only: a Flak Cannon shell: how often it still skips after this burst (FlakCannon.cs)
        public float SkipStep, SkipShove;  // host only: ...how far apart, and how far each burst shoves (px)
        public bool SkipHit;      // host only: ...it has already counted as a hit
        public HashSet<int> Struck;  // host only: a Riot Repeater ball: whom it has hit, bounces and all (RiotRepeater.cs); a Defib Cannon beat's too (DefibCannon.cs)
        public bool Medicine;     // host only: an Acupuncture Needle: sticks in an enemy or a hurt teammate (AcupunctureNeedles.cs)
        public bool ShadowKunai;  // host only: a shadow kunai, which leaves a mark where it lands to blink to
        public bool Gilt;         // one of ours that has been through a Torii Gate: harder, and drawn gold (each screen works it out: ToriiGate.cs)
        public bool Pins;         // host only: a mastered Ballista bolt pins what it passes (Ballista.cs)
        public bool Bolts;        // host only: a piercing shot whose hits fling Ricochet's bounce bolts instead of it bouncing (Combat.cs)
        public bool FanRound;     // host only: a Revolver's Fan the Hammer round (harder on stunned enemies: Revolver.cs)
        public bool Breath;       // host only: a Double Barrel's dragon's breath pellet, which burns (DoubleBarrel.cs)
        public bool TwinRound;    // host only: a Twin Rifle round, whose hits load its Blowback (TwinBlowback.cs)
        public bool Crossfire;    // host only: a locked Twin Rifle Auto round, harder near Cross (where the streams meet)
        public V2 Cross;
        public float HealAlly;    // host only: heals an ally it passes through
        public int Burst;         // host only: mortar bombs burst into this many bullets when they land
        public float Course, FlySpeed;  // host only: a Sprite Staff sprite's heading under its flutter, and its cruising speed (SteerFirefly, SpriteStaff.cs)
        public int Hops;          // host only: a Sprite Staff firefly hops to this many more unseeded enemies when it lands (KitWeapons.cs)
        public int Chain;         // host only: lightning jumps to this many more enemies
        public int Shock;         // host only: electrifies the enemy it hits, which arcs to this many others round it (the Storm Hammer)
        public float SlowAmt;     // host only: frost slows enemies hit
        public float Ignite;      // host only: sets enemies hit burning for this much a second (Flamethrower)
        public float IgniteBonus; // host only: and this much longer than FlameBurnTime (Wildfire)
        public bool FromBoss;     // fired by a boss (only these wear blockers down; drawn with a dark core)
        public float Homing;      // Homing Rounds: turn rate toward the nearest enemy (host corrects clients)
        public int Bounces;       // host only: Ricochet bounces left
        public byte WallHops;     // host only: times it has bounced off a wall (the Wall Bounce relic, Relics.cs)
        public int Frags;         // host only: on hit, throws this many fragments (Frost Lance, Railgun, Fireball)
        public byte FragKind;
        public float FragDmg, FragSpeed, FragLife, FragSplash;
        public bool FragSideways; // fragments fly out to the sides (shatter, shrapnel) rather than all around (bomblets)
        public byte GlSkip;       // host only: a Grenade Launcher's skipping grenade: 1, and one more for each touch so far (TickGlSkips: GrenadeLauncher.cs; Splash is its owner's area multiplier)
        public Dictionary<int, float> SkipHurt;  // host only: ... what its touches have done to each enemy so far
        public bool GlNade;       // host only: a Grenade gadget's (it bursts with GlBlast: GrenadeLauncher.cs)
        public bool Incendiary;   // host only: an Incendiary gadget's bottle: it lands as burning ground (IncendiaryBurst: Gadgets.cs; Dmg is its damage multiplier)
        public bool Bomblet;      // host only: a lobbed bomblet: it pops where it lands (Burst marks it as landing)
        public bool Pulled;       // host only: bent by a gravity well (so the host sends its course)
        public bool StunBack;     // host only: a Warden's stun shot sent back by a perfect parry (stuns the Warden)
        public bool Tossed;       // host only: a Katana caltrop still in the air: it flies over enemies and lies where it lands (Katana.cs)
        public EnemyType? Source; // host only: the enemy that fired it (for the session record)
        public int ShooterId;     // host only: the id of the enemy that fired it (0: not known); Lightning Rod calls its bolt on it
        public V2 ShooterPos;     // host only: where that enemy stood when it fired (the bolt still lands there if it has died)
        public HashSet<int> Gusted; // host only: a Focus arrow: the enemies its wind has shoved (MendersBow.cs)
        public bool Senbon, SbHome;  // host only: a Senbon Seekers needle (SteerSenbon, poisons on a hit), flying back into the ring
        public float SbAge;       // host only: how long the needle (or paper crane) has steered (it turns harder)
        public bool Crane;        // host only: a Hundred Paper Cranes crane homing on HomeOn (SteerCrane; HundredPaperCranes.cs)
        public int HomeOn;        // host only: a Stonespear volley spear's or Runic Array blade's enemy it curves in on (SteerSpear; Pulled sends its course)
        public bool ArrayBlade;   // host only: a Runic Array blade curving in on HomeOn (SteerArrayBlade, RunicArray.cs)
    }
}
