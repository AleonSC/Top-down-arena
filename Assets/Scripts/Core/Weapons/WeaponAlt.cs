namespace Arena
{
    /// Every weapon Alt id: the kind byte of Msg.WeaponDash (LocalWeaponDash / HostWeaponDash, Ninja.cs). This is the one
    /// registry of taken numbers. The values go over the network, so never renumber one; a new Alt takes the next free
    /// number (10, 16, 18, 23 and 43 are free: they were the Kusarigama's whirl, the Rapier's Flourish and its old guard let go, Tear Gas and the Strider; the next new one is 108). The "classes" sim test (WeaponAltIdsTest,
    /// Tools/SimTest/Tests/Classes.cs) fails on a repeated value.
    public static class WeaponAlt
    {
        public const byte Dragnet = 1;            // Kusarigama: Dragnet
        public const byte Strike = 2;             // Twin Blades / Greatsword: Twin Fang, Skewer and Hurl
        public const byte Blink = 3;              // Kunai: blink to the mark
        public const byte Recall = 4;             // Shuriken: the stars come back
        public const byte KatanaDash = 5;         // Katana: the Hayate dash
        public const byte BoStance = 6;           // Bo Staff: stance
        public const byte Gather = 7;             // Quarterstaff: Gathering Light
        public const byte HammerSlam = 11;        // Storm Hammer: slam
        public const byte SearingDawn = 12;      // Lightbringer: Searing Dawn
        public const byte Lifeline = 13;          // Censer: Lifeline
        public const byte Hook = 14;              // Lance: hook
        public const byte Blowback = 15;          // Twin Rifle: Blowback
        public const byte RapierStance = 17;      // Rapier: stance, by Passata or Riposte
        public const byte PullOn = 19;            // Air Cannon: pull on
        public const byte PullOff = 20;           // Air Cannon: pull off
        public const byte Double = 21;            // tank Alt (TankAlts.cs)
        public const byte Effect = 22;            // the Flak Cannon's Fire for Effect (FlakCannon.cs)
        public const byte FumaStance = 24;        // Fuma Shuriken: stance switch
        public const byte ChainFist = 25;         // Arc Knuckles: Chain Fist
        public const byte Lock = 26;              // Twin Rifle Auto: lock
        public const byte Spin = 27;              // Out of Ammo: spin
        public const byte Both = 28;              // Double Barrel: both barrels
        public const byte BoneFuse = 29;          // Bone Guard: Ossuary Fusion (BoneGuard.cs)
        public const byte Volley = 30;            // Stonespear: volley
        public const byte Howl = 31;              // Wolf Whistle: Moon Howl (MoonHowl.cs)
        public const byte Fork = 32;              // Arc Lock: fork
        public const byte Storm = 33;             // Nimbus: Eye of the Storm
        public const byte DangerClose = 34;       // Grenade Launcher: Danger Close
        public const byte HoneyOn = 35;           // Honeybee Staff: on
        public const byte HoneyOff = 36;          // Honeybee Staff: off
        public const byte NunStance = 37;         // Nunchaku: stance
        public const byte WcStance = 38;          // Wind Clash: stance, by Tailwind or Thunderclap
        public const byte Embolus = 39;           // Embolus Spears
        public const byte BraceOn = 40;           // Bulwark Barrier: brace on
        public const byte BraceOff = 41;          // Bulwark Barrier: brace off
        public const byte PistolWhip = 42;        // Revolver: the Pistol Whip (Revolver.cs)
        public const byte Winterfall = 44;        // Frost Lance: Winterfall, hurled and called back (Winterfall.cs)
        public const byte Puppet = 45;            // Blood Brawler: Puppet Flail
        public const byte Tide = 46;              // Blood Blast: Tide
        public const byte WhaleBreach = 47;       // Spirit Chalk: Whale Breach (SpiritChalk.cs)
        public const byte NodStance = 48;         // Nodachi: stance
        public const byte WyvernSlam = 49;        // Wyvern Staff: slam
        public const byte Downpour = 50;          // Twin Pistols: Downpour
        public const byte VgStance = 51;          // Vowguard: stance
        public const byte ShardOn = 52;           // Arcanist: Shard Guard on
        public const byte ShardOff = 53;          // Arcanist: Shard Guard off
        public const byte BladeRecall = 54;       // Arcanist: the blades come back
        public const byte HeatDump = 55;          // Rail Beam: heat dump
        public const byte ArcCannon = 56;         // Static Shock: Arc Cannon
        public const byte Scatter = 57;           // Bow: scatter (MendersBow.cs)
        public const byte HbStance = 58;          // Halberd: stance, by Hook or Whirl
        public const byte Bolt = 60;              // Living Bolt
        public const byte Ravager = 61;           // Blood Ravager
        public const byte IronMaiden = 62;        // Needle Swarm: the Iron Maiden (NeedleSwarm.cs)
        public const byte ToriiGate = 63;         // Ofuda: Torii Gate (ToriiGate.cs)
        public const byte SwallowDance = 64;      // Twin Tessen: Swallow Dance
        public const byte ArmBash = 66;           // Iron Armadillo: bash
        public const byte BumbleBurst = 67;       // Bumble Remote: burst
        public const byte HiveCall = 68;          // Hive Censer: call
        public const byte StrawDoll = 69;         // Acupuncture Needles: the Straw Doll (StrawDoll.cs)
        public const byte Clot = 70;              // Blood Golem: Hurl Clot (BloodGolem.cs)
        public const byte HeartThrow = 71;        // Heart Flail: Open Heart
        public const byte GlyphSwap = 72;         // Glyph Stylus: switch the Harm and Mend glyphs (GlyphStylus.cs)
        public const byte HamBatter = 73;         // Warhammer: Batter Up (Warhammer.cs)
        public const byte DeadWeight = 74;        // Implosion: Dead Weight (DeadWeight.cs)
        public const byte RivetFan = 75;          // Rivet Gun: Rivet Fan (RivetGun.cs)
        public const byte BallLob = 76;           // Fireball, Waterball, Earthball: the Lob (BallLob.cs)
        public const byte FlameWave = 77;         // the Flamethrower and its variants: a tap's wave (FlameStream.cs)
        public const byte FlameBall = 78;         // the Flamethrower and its variants: the stream breaks off into a ball (FlameStream.cs)
        public const byte SpinOn = 79;            // Ice Shards: Shard Spin on (IceShards.cs)
        public const byte SpinOff = 80;           // Ice Shards: Shard Spin off
        public const byte RiftCollapse = 81;      // Rift Orb: collapse every orb (RiftOrb.cs)
        public const byte GrimoireHold = 82;      // Grimoire: hold the open page, or let it go (Grimoire.cs)
        public const byte BearRush = 83;          // Bear Totem: Bear Rush (BearTotem.cs)
        public const byte Grapple = 84;           // the Grapple card, on the Dodge key (Grapple.cs)
        public const byte MagDump = 85;           // Burst SMG: Mag Dump (MagDump.cs)
        public const byte Supernova = 86;         // Radiant Orb: Supernova (Supernova.cs)
        public const byte ChainWheel = 87;        // Chain Light: Chain Wheel (ChainWheel.cs)
        public const byte Rally = 88;             // Golem Staff: Rally (GolemStaff.cs)
        public const byte Bloom = 89;             // Sprite Staff: Bloom (SpriteStaff.cs)
        public const byte Uproot = 90;            // Treant Rod: Uproot (TreantRod.cs)
        public const byte LockUp = 91;            // Wisp Lantern: Lock-Up (LockUp.cs)
        public const byte RingDance = 92;         // Imp Caller: the Ring Dance begins (ImpCaller.cs)
        public const byte GreatFan = 93;          // Spirit Fan: the Great Fan (GreatFan.cs)
        public const byte RedLeap = 94;           // Gore Mortar: the Red Leap (RedLeap.cs)
        public const byte SwallowWhole = 95;      // Leech Tendrils: Swallow Whole (SwallowWhole.cs)
        public const byte FullDraw = 96;          // Transfusion Darts: Full Draw (FullDraw.cs)
        public const byte CrimsonMaw = 97;        // Sanguine Orb: the Crimson Maw (CrimsonMaw.cs)
        public const byte Lamprey = 98;           // Vein Tether: Lamprey (Lamprey.cs)
        public const byte Ram = 99;               // Iron Fist: Ram (IronFist.cs, NinjaEngineerAlts.cs)
        public const byte Triage = 100;           // Stasis Gun: Triage (StasisGun.cs, NinjaEngineerAlts.cs)
        public const byte Overdrive = 101;        // Vector Blade: Overdrive (VectorBlade.cs)
        public const byte GrappleLet = 102;       // the Grapple card: the Dodge key let go, ending the swing (Grapple.cs)
        public const byte Snap = 103;             // Double Barrel: Fire pressed right as it snaps shut (DoubleBarrel.cs)
        public const byte Beanbag = 104;          // Riot Repeater: Beanbag (RiotRepeater.cs)
        public const byte RingDanceOff = 105;     // Imp Caller: the Ring Dance let go (ImpCaller.cs)
        public const byte Calling = 107;          // a Calling weapon's Alt, whichever is in hand (CallingAlts.cs)
        public const byte ThousandLashes = 106;   // Blood Lash: Thousand Lashes (BloodLash.cs)
    }
}
