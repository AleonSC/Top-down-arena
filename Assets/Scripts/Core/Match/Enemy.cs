using System.IO;

namespace Arena
{
    // An enemy: what the match keeps about one.
    public partial class Enemy
    {
        public int Id;
        public int GuardOf;     // host only: the placed room it guards, as its index in Expanded + 1 (0: none; BuffRooms.cs)
        public V2 KnockLeft;    // host only: a push still to travel, and how fast (Knock.cs)
        public float KnockSpeed, KnockFxAt = -10f;
        public bool Lured;  // host: a Decoy Dummy has it this tick: it runs there and holds its fire (DecoyDummy.cs)
        public float BarrierBumpAt = -10f;  // host: when (its T) it last bounced off a Barrier, or was in one, too heavy to hold (Barrier.cs)
        public float CoverTouchAt = -10f;   // host: when (its T) one too heavy to throw was last against a plate of Deployable Cover (DeployableCover.cs)
        public float WallGrabAt, WallFreeAt;  // host: when (hostClock) the hand of a Blood Wall throws it, and when one may go for it again (BloodWall.cs)
        public float FlameFreeAt;             // host: when (hostClock) a Flame Wall it's in may burn it again (FlameWall.cs)
        public int WallBy;                    // host: that wall's zone id, and the way it's thrown
        public V2 WallWay;
        public float BubFedAt = -10f;  // host: when it last fed a Static Bubble (its T; StaticBubble.cs)
        public int ImpactBy;    // host only: a Lance shove's owner id + 1 while it slides (0: none); fast enough, it hits what it meets (Lance.cs)
        public int ImpactLast = -1;  // host only: the enemy it last hit that way (each pair once)
        public V2 RoomAt;       // host only: its last spot inside a room of the map (KeepEnemiesInRooms, EnemyAI.cs)
        public bool HasRoomAt;
        public float LitT;      // host: seconds held in a Searchlight (below 0: just locked, resting) (Stun.cs)
        public EnemyType Type;
        public EnemyDef Def;
        public V2 Pos, Disp, Waypoint;
        public int DevSpawner;  // host only: the dev spawner that brought it in (Core/DevSpawners.cs), 0 none
        public int Home = -1;   // host only: the walled world's area it belongs to (Rooms.cs): a Gatekeeper room's mini-boss
        public V2 SpaceAt;         // host only: where it stood after the last enemy tick, and how long since something else moved it (a pull, a well, a shove: EnemySpacing.cs)
        public float PulledT;
        public bool Ferrying, FerryRun; // host only: this tick it may step on or off a floor that moves, and runs over it (Ferries.cs)
        public V2 SpaceV, SpreadV; // host only: this tick's steer away from enemies beside it, and round its player away from shooters beside it (EnemySpacing.cs)
        public float FarT;         // host only: how long it has been far from every player (Recycling.cs)
        public float Hp, MaxHp, Radius, Speed;
        public int Score;
        public float T, SpawnT, FireT, Ang, Strafe = 1f, RetargetT, Flash, T2;
        public float FlashHeat;  // every peer, drawing only: rises while it keeps getting hit, so a hit's white flash softens under sustained fire (Juice.cs HitFlashMix)
        public float Facing;    // direction it faces (shields, charges)
        public byte Phase;      // per-type state, e.g. charger wind-up / dash, boss shield
        public float PhaseT;
        public byte SeenPhase;  // every peer, drawing only: the Phase the swing look last saw, and how long ago it changed (Game.cs; Swordsman.cs)
        public float SeenT;
        public bool Elite;
        public bool HuntMiniBoss;  // a hunt map's miniboss (EnemyAI.cs: x HuntMiniBossSize), replicated so guests size it too
        public EnemyVariant Variant;  // a variant of its type that spawned in its place (EnemyVariants.cs; replicated)
        public byte Traits;           // an elite's traits (EliteTrait flags; Variety.cs; replicated)
        public int SquadId, SquadSlot;  // host: the squad it arrived with, and its place in it (Variety.cs)
        public float BubbleHp, BubbleMax, BubbleT;  // a bubble that soaks damage first: a Shielded elite's (host; drawn from BubbleFrac)
        public float BubbleFrac;      // replicated
        public float[] CellHp;        // host: a bubble's twelve cells, each holding a twelfth of its health; a hit wears down the cells on the side it came from (Variety.cs)
        public int Cells;             // replicated: bits 0-11 are the cells still up, bits 12-23 the ones worn down (drawn from Variety's look)
        public int CellsSeen;         // drawing only: the Cells this peer last saw, to flash the cells that changed
        public float[] CellHitT;      // drawing only: when each cell last took a hit
        public float[] CellDieT;      // drawing only: when each cell last broke
        public float BubbleBornT = -99f;  // drawing only: when this peer first saw the bubble go up (-98: seen without one, so the next bubble is new; -99: never seen without, so no growing in)
        public int LinkId;            // a Bound Wraith's partner (replicated, for the tether; ReaperFaction.cs); the player an iron ball is for (WardenBall.cs)
        public V2 BallVel;            // host: how an iron ball rolls (WardenBall.cs)
        public int MirrorCount;       // host: player shots that have hit it (Mirrored bounces every fourth)
        public float MarkT, MarkMult = 1f;  // Mark for Death (host); Marked is the replicated flag
        public float ChallengeT;            // replicated: seconds left of a Gauntlet's Challenge (Gauntlet.cs)
        public int ChallengeBy;             // replicated: who threw it
        public float PowerScale = 1f;       // host: a boss's extra health for a strong party (BuildPower.cs)
        public float ShootT, ShootRest, ShootWait;  // host: its turn to shoot, resting after one, and how long it's waited (Readability.cs)
        public bool Winding;                // about to fire a volley: it glows (replicated; Readability.cs)
        public V2 GasAt;                    // host: where a Gas Grenadier's winding-up lob will land, once locked (WardenFaction.cs)
        public bool GasLocked;              // host: GasAt is set for this wind-up
        public float FoamT;     // host: pressed against Hazard Foam just now (slowed; HazardFoam.cs)
        public float SlowT, SlowMult = 1f;  // the strongest slow and its time left (host; set with Game.Slow)
        public float SlowT2, SlowMult2 = 1f;  // the next-strongest slow, taken over when the strongest ends (Game.Slow)
        public float ImpTauntT; public int ImpTauntId;  // host: a Blood Ritual imp clawed it: it goes for that imp this long (BloodRitual.cs)
        public float WadeT, WadeMult = 1f;  // host: wading in a Bloodbath, for Heavy enemies and bosses, which the usual slow skips (Bloodbath.cs)
        public float BurnT, BurnDps;        // the Flamethrower's fire (host)
        public float BurnPool, PoolT;       // Incendiary Rounds: damage still to burn, and the time left to burn it in (host)
        public int BurnBy;
        public float BleedT, BleedDps;      // the shared bleed: claws, Sanguine Orb, the Needle Swarm, Vein Rush, Arterial Spray (host)
        public int BleedHits;               // the claw hits stacked on it, up to five (replicated, for the claw scars: Game/BearLooks.cs)
        public int BleedBy;
        public float CauterT;               // host: seconds before fire can cauterize it again (Cauterize.cs)
        public bool Burning, Chilled, Frozen, Bleeding;  // replicated, for drawing (Chilled = slowed but not frozen)
        public float WetT, WetArcCd;        // Tsunami: wet (slowed, and lightning arcs to it), and the pause before it can be arced again (host)
        public bool Wet;                    // replicated, for the drips (Game/TsunamiLook.cs)
        public float ChargedT, ChargePulseT;  // host: charged by lightning, and until a wet, charged one's next arc (Charged.cs)
        public int ChargedBy;
        public bool Charged;                // replicated, for the bolt icon and the arcs on its body
        public float BrittleT;              // host: Brittle (earth) seconds left: takes more damage; frozen, it shatters (Brittle.cs)
        public int BrittleBy;               // host: who made it brittle (the shatter is theirs)
        public bool Brittle;                // replicated, for the cracked-stone icon and the cracks on its body
        public float DazzleT;               // host: Dazzled (light) seconds left: its shots stray (Dazzled.cs)
        public bool Dazzled;                // replicated, for the sun icon and the glints round its head
        public float SteamCd;               // host: until it can turn to steam again (Steam.cs)
        public float IceSlowT, ChillGateT;  // host: slowed by ice (shown chilled, bosses too), and until steady ice can add a stack again (Chill.cs)
        public bool Slowed;                 // replicated: slowed by anything (Chill.cs ShowsSlowed; Chilled is ice only)
        public float WindCd, WindChillImmuneT;  // host: until wind can react with it again, and until wind can chill it again after a wind freeze (Wind.cs)
        public bool WasIced;                // host: frozen in real ice last tick (a freeze ending leaves it wet: Steam.cs)
        public float WetLeft, WetPeak;      // wet seconds left (replicated, in tenths) and the most seen since it began: the effect bar's fill (Game/EffectBar.cs)
        public byte FrostChill;             // Frost Lance: chill on it, 0-2 (3 freezes; replicated for the pips; FrostLance.cs)
        public float FrostChillT;           // host: until the chill wears off
        public float FrozenT;               // Glacial Tomb: can't move or shoot (host)
        public float IceT, IceMult = 1f;    // Blood Freeze: seconds left of its ice, and the damage multiplier while it lasts (host; BloodFreeze.cs)
        public int IceBy;                   // host: who froze it (its death while frozen heals them, FreezeKill)
        public float GraspT;                // Leech Tendrils: held, can't move or shoot (host)
        public int ReelBy;                  // host: Exsanguinate: the Hemomancer whose limb has hold of it (0: nobody; Exsanguinate.cs)
        public float ReelT, ReelHeal, ReelDmg;  // host: seconds since that cast, and what it drains
        public V2 ReelFrom;                 // host: where it was seized
        public float ReelPlace;             // host: its place round the caster (ExsPlace; 0: it can't be lifted)
        public bool ReelCap, ReelDrained;   // host: the cast was mastered (the drain slows it); it has been drained
        public float CageT;                 // host: held where it stands (can't move or shoot; tests pin enemies with it, PvP turns it into a stun)
        public float BoneMarkT;             // host: marked by a Bone Guard hit for this long (its skeletons go for it and hit it harder; BoneGuard.cs)
        public bool BoneMarked;             // replicated, for drawing the rune
        public float FsgSmokeT;              // host: in a Five Shadow Gong smoke cloud (it shoots slower; FiveShadowGong.cs)
        public float SmokeT;                 // host: jammed in a smoke cloud (no attacking; GrenadeLauncher.cs)
        public float DazeT, DazeImmuneT;    // host: dazed by a close-in hit (no attacking), and until it can be dazed again (Daze.cs)
        public float AirT, AirMax;          // replicated: thrown in the air by a heavy move, seconds left and in all (Launch.cs)
        public float AirFrom;               // how high it already was as it was thrown (drawing)
        public float LowT;                  // host: how long it's been pressed against a low wall, or on top of it (LowWalls.cs)
        public V2 LowDir;                   // host: the way it's climbing over one (zero: it isn't)
        public float AirRestT;              // host: just landed, can't be launched again yet
        public float StunT;                 // host: stunned (Daze.cs Stun): held like FrozenT, but shown as stars over its head, not ice
        public int PsBy;                    // host: the player possessing it (Possess.cs; 0: nobody): it follows them, has no AI and is no one's target
        public bool Dazed;                  // replicated, for the stars over its head
        public int CatMark;                 // host: the Sleepy Cat (zone id) whose meow marked it, 0 none (SleepyCat.cs)
        public float CatNapT;               // host: seconds left asleep after a Sleepy Cat's nap began (a Stun as long)
        public byte CatNap;                 // replicated: 0, 1 marked by a prowling cat, 2 + tenths left asleep (SleepyCat.cs)
        public float SigilT;                // replicated (in 1/60 s): a Grand Sigil's rune bind on it, seconds since the runes rose, 0 none (GrandSigil.cs)
        public float SigilImmuneT;          // host: until a Grand Sigil can bind it again
        public float DomainStored;          // replicated (whole points): hits taken while My Domain held it in stopped time, landing as it lets go (MyDomain.cs)
        public float RuinT;                 // Sigil of Ruin's mark (SigilOfRuin.cs), replicated in tenths: time left (0 = none)
        public float RuinStored;            // replicated (whole points): the share of its hits the mark has stored, bursting when it ends
        public float RuinShare;             // host: the share of each hit it stores (mastered: more)
        public int RuinBy;                  // host: the player who marked it
        public float DomainMult = 1f;       // host: what the stored hits are multiplied by when they land (MdRelease, mastered MdReleaseMastered)
        public int LastHitBy;
        public bool HeartKill;              // host: a Heartbeat wave killed it, so it drops a blood orb (Heartbeat.cs)
        public bool Dormant;                // replicated: asleep in an unseen room until it is seen or hit (DormantGroups.cs): no moving, shooting or counting for the wave
        public float WakeReach;             // host: asleep until a player is this close (a placed spawn's `SetSpawn.Wake`); 0 wakes with its room
        public int WakeGroup;               // host: the placed spawn it came from (they wake together)
        public bool Marked;
        public bool Risen;
        public float FrenzyT;   // host: a Shrieker's scream: 30% faster and set on you (Zombies.cs)
        public int GrabId;      // host: a Crawler holding this player (0: nobody)
        public float GrabHp;    //   and its health when it grabbed (25 damage since then frees you)      // host: a Zombie Infection zombie that got back up (no XP; won't rise again; Zombies.cs)
        public int TargetId, ParentId;
        public int CueSig = int.MinValue;  // host: the boss attack last announced with a sound
        public bool Spawning;  // replicated SpawnT > 0 on clients
        public BossFight Boss;      // a boss's fight (BossFight.cs; replicated by each boss's Sync), or null; one of these:
        public WardenState Warden { get { return Boss as WardenState; } set { Boss = value; } }        // Warden.cs
        public QueenState Queen { get { return Boss as QueenState; } set { Boss = value; } }           // the Hive Queen (Queen.cs)
        public SingState Sing { get { return Boss as SingState; } set { Boss = value; } }              // the Singularity (Singularity.cs)
        public HeraldState Herald { get { return Boss as HeraldState; } set { Boss = value; } }        // the Storm Herald (Herald.cs)
        public EclipseState Eclipse { get { return Boss as EclipseState; } set { Boss = value; } }     // Eclipse.cs
        public DevourState Devour { get { return Boss as DevourState; } set { Boss = value; } }        // the Devourer (Devourer.cs)
        public DuelState Duel { get { return Boss as DuelState; } set { Boss = value; } }              // the Duelist and the Court (Duelist.cs)
        public LichState Lich { get { return Boss as LichState; } set { Boss = value; } }              // Lich.cs
        public ColossusState Colossus { get { return Boss as ColossusState; } set { Boss = value; } }  // Colossus.cs
        public float ShedT;           // host: until the Air Cannon can knock another health orb out of it
        public int SweepMark;         // host: the last sweep in parts (`Swing.Sweep`) that hit it (once a sweep)
        public float ShieldHp, ShieldMax;  // host: a Shielder's shield, worn down by blocked hits and time (its Phase shows the cracks)
        public byte FpBrands;                // Forbidden Path's Blood Brands on it, up to Game.FpBrandMax (replicated; ForbiddenPath.cs)
        public float FpBrandT;               // host: the brands fade when this runs out
        public byte BlastStacks;             // Blood Blast stacks on it, up to Game.BlastStackMax: its blood heals BlastOwner when it dies (replicated, with the owner; BloodBlast.cs)
        public int BlastOwner, BlastPress;   // the player whose stacks they are (replicated); host: the last press that stacked it
        public int BleedStacks;              // bleed stacks on it from any source, up to five (KitWeapons.cs); a Needle Swarm cut that fills them bursts it (NeedleSwarm.cs NeedleBleed); replicated, drawn as drops
        public float Suppress;               // host: the Riot Repeater's suppression, 0 to SuppressMax (slows its shooting)
        public bool Suppressed;              // replicated, for drawing
        public float PoisonT, PoisonDps;     // host: Senbon Seekers' poison (stacking)
        public int NeedlesIn;                // Acupuncture Needles stuck in it (replicated, drawn; AcupunctureNeedles.cs)
        public float NeedleT;                // host: until they fall out
        public int NeedleBy;                 // host: whose they are
        public int PoisonBy;
        public bool Poisoned;                // replicated, for drawing
        public float VenomT, VenomDps, VenomReach, VenomFalloff;  // host: Poison Dart's venom, and how it spreads when this dies (PoisonDart.cs)
        public int VenomBy, VenomJumps;
        public bool Venomed;                 // replicated, for drawing
        public int SeededBy;                 // host: a Sprite Staff seed is stuck in it (killing it frees a sprite)
        public float SeededT;
    }
}
