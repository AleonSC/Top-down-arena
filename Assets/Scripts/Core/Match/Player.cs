using System;
using System.Collections.Generic;
using System.IO;

namespace Arena
{
    // A player: what the match keeps about one. Fields only one class's weapons and abilities use are in Player<Class>.cs,
    // or beside their code.
    public partial class Player  // (partial: the late Alts keep their fields beside their code, LateAlts.cs)
    {
        public int Id;
        public Role Role;
        public RoleDef Def;
        public Kit Kit;
        public bool Recruit;  // a Training recruit: no class look, no abilities, the Training Pistol (DrillGame.cs MakeRecruit)
        public WeaponDef Weapon;
        public AbilityId FirstAbility;
        public AbilityId WildcardAbility = AbilityId.None;  // a Wildcard ability: it sits on a 2nd–4th ability slot from the start (Game.Recalc)
        public Kit WildKit;                            // a Wildcard's ultimate comes from the class of its 1st ability
        public Kit UltKit => Role == Role.Wildcard ? WildKit : Kit;
        public byte UltPick;  // the key picked on the lobby's Ultimate row (LobbyEntry.Ult; 0 the default ultimate), sent in Msg.Start
        public float BaseHp;
        public string Name;
        public V2 Pos, Disp;
        public V2 Motion, MotionFrom;  // host only: how fast and which way they're moving, smoothed (Props.cs shoves crates with it; Variety.cs)
        public float Aim;
        public bool IsBot;       // a bot plays this player (a lobby bot, or F1's "Bot plays for you"); sent in Msg.Input and every snapshot, so cursor pickups skip it (Coins.cs)
        public V2 AimAt;         // the point they're aiming at (Implosion picks the enemy under it; sent with inputs)
        public bool Firing;
        public bool FiringSeen;  // holding fire, as everyone's screen knows it (for drawing beams; synced in snapshots)
        public float Hp, MaxHp;
        public float PortalT;   // your own game: just came out of a Rooms portal (Rooms.cs)
        public float Wound;     // health hits took that no heal brings back: WoundShare of each hit, up to WoundCap of max; carried across waves, cleared by a boss falling, a health shrine, the Medic's heal or a Rest (synced, saved)
        /// The most healing can bring you to: max health less the wound.
        public float HealCap => Math.Max(1f, MaxHp - Wound);
        public bool Downed;
        public string DownedBy;  // what downed them last (Msg.DownedBy; not in the snapshot): the DOWNED band names it (Game/DownedLooks.cs)
        public int MomentumStacks;  // the DPS role passive (Momentum.cs)
        public float MomentumT;
        public int MomentumKills;   // kills toward the next stack (synced)
        public float MomentumShow;  // display only: the look's eased level (MomentumLook.cs), not synced
        public float HealShow;      // display only: the healing aura's eased strength (HealingAuraLook.cs), not synced
        public float IronLost, IronWait;  // the Tank role passive (Ironhide.cs): shield taken off, seconds until it refills (replicated)
        public float IronCap;  // the most that shield holds now (Ironhide.cs: the host works it out each tick; replicated)
        public float Revive, FireCd, BarrierT, InvulnT, OverdriveT, AdrenalineT, SwiftT, Flash, LevelFlash;  // AdrenalineT: the Healer's Adrenaline Shot (Adrenaline.cs)
        public float HitGraceT;   // host: how much of InvulnT is only the grace after a hit (a dodge ends it): the Warden's cage still catches you through that (WardenCage.cs)
        public float TauntT;  // Roar: enemies target this player
        public float DashT;   // replicated: the Ninja's Healing Dash, seconds of sprint left (HealingDash.cs)
        public byte Sprint;   // replicated: the Dodge's held sprint, how much is left (255 fresh, 0 none; Dodge.cs); its owner's game sends it in Msg.Input
        public float SurgeT;  // replicated: Arcane Surge's faster firing, seconds left (the Elementalist's class card)
        public float GhostT;  // host: Ghost Step's damage cut after a dodge, seconds left (the Ninja's class card)
        public float AegisT, FrenzyT;  // Aeroaegis, Alpha Call
        public float LegionT;          // replicated: seconds of Legion's Blood Moon left (Legion.cs, Game/LegionLook.cs)
        public float UnbreakT;  // Knight: Unbreakable (replicated)
        public float GrappleCd;                       // host: the Grapple card's cooldown (Grapple.cs)
        public float GrappleSwingT;                   // host: seconds a Grapple swing may still run, untouchable (Grapple.cs; not sent)
        public byte MaelstromN;                          // the Maelstrom card: shots circling you (replicated; Maelstrom.cs)
        public float PhaseShiftT;                     // Phase Shift (the Dodge swap card): seconds of ghost left (replicated; MoveSwaps.cs)
        public int Combo;                             // Twin Blades, Censer and Bear Totem: the chain step last thrown, 1 to 5 (0: the next is the first), in the low 3 bits, and a count of steps thrown above them (replicated; your own game steps you forward when the count changes); ComboT: until the chain starts over (host)
        public float ComboT;
        public float AmbushT;                         // host: Vanish's double-damage hit is ready for this long
        public GadgetId Gadget = GadgetId.None;       // the gadget in your free hand (replicated; Gadgets.cs)
        public float GadgetLeft;                      // its seconds of use left (replicated)
        public bool GadgetOn;                         // switched on: using up GadgetLeft (replicated)
        public readonly GadgetId[] BagKind = { GadgetId.None, GadgetId.None, GadgetId.None, GadgetId.None };  // gadgets carried besides the one in hand (replicated; Gadgets.cs)
        public readonly float[] BagLeft = new float[4];  // each one's seconds of use left
        public byte GadgetUses;                       // the gadget in hand's uses left (the Lodestone, the Medkit, the throwables; replicated)
        public readonly byte[] BagUses = new byte[4];  // each bagged gadget's uses left
        public float GadgetCd;                        // host: until the next throwable charge can go
        public float BroodCd;                         // host: Brood Mother's next turret while hitting a boss (Combat.cs)
        public int BroodDue;                          // host: Brood Mother turrets to place behind you this tick
        public float BoltStore, BoltCd;               // host: Ricochet on hits that can't bounce, stored toward the next bounce bolt (Combat.cs)
        public float GrazeGap;                        // host: until the next graze can count (Graze.cs)
        public int Grazes;                            // grazes this run: the host's count for everyone, a client's for its own player (Graze.cs; the HUD flashes the ultimate on a new one)
        public int SwingCount;  // host: Knight weapon state
        public float MintCarry;      // host: the Mints' part-vectors not yet paid (BuffRooms.cs)
        public float BlinkBoost = 1f; // host: Shadow Mark's extra on the hit after a Kunai blink
        public float MeleeBiteAt = -9f;  // host: Game.AnimT when a melee hit last sounded (MeleeHit.cs)
        public float MeleeGraceT;   // host: a melee swing just landed: bodies you're touching can't hurt you for a moment (Balance.MeleeContactGrace)
        public float BossContactT;  // host: a boss's body can only hurt you once a second
        public float StunT;         // stunned by the Warden's stun shot: can't move (replicated; your own game stops you)
        public float BashGraceT;    // host: until a Riot Shield can bash this player again (WardenFaction.cs)
        public float BleedT, BleedDps;  // host: a Rioter's bottle cut them: bleeds this much a second for this long (WardenFaction.cs)
        public float WarpT;         // beamed into the hub before a boss wave: can't move or shoot (replicated; BossBeam.cs)
        public float PvpStunImmuneT;  // host: PvP: no new stun from another player until this runs out (Pvp.cs)
        public float PvpSlowT, PvpSlowMult = 1f;  // PvP: slowed by another player's attack, this long, to this speed (replicated; Pvp.cs)
        public float SwallowT;      // inside the Devourer: hidden, can't fire or be hit from outside (replicated; your own game holds you in it)
        public float UltT;                     // ultimate time left (Fortress: its dome's time, too)
        public bool WasFiring, TapQueued;      // host: Fire last tick (a click is a new press); a click kept until it can be used (Revolver, Katana, ...)
        public bool Parrying;                  // holding the parry shield up (replicated)
        public float ParryHp = Game.ParryCapacity;  // damage the shield can still take (replicated)
        public float CounterT;                 // host: Counterstance fire-rate boost time left
        public float ParryBroken;              // seconds until a broken shield can be raised again (replicated)
        public float ParryHeld, ParryDown = 10f;  // host: how long it's been up / down
        public bool ParryPerfect;              // host: raised fresh, so the first moment reflects
        public float ParryBumpT;               // host: a melee hit on the shield counts once per bump
        public bool ParryActive => Parrying && ParryBroken <= 0f && !Downed && ApT <= 0f;  // (Astral Projection: the parry key switches teammate instead)
        public float BarrierHp, BarrierMax, AegisHp;  // damage the Barrier / Aegis can still soak (host)
        public bool BarrierReflect;                   // host: a mastered Barrier sends bullets back
        public V2 ShotsWas;                           // host: where they stood at the last tick's shots (Combat.Enters)
        public float BarrierFull, BarrierPower = 1f;  // host: how long this one lasts, its mastery power
        public bool BarrierBroke;                     // host: shattered this tick
        public float BarrierHeat;                     // how much of a full Payback the shots it stopped have heated it to, 0-1 (Barrier.cs; replicated)
        public float AegisReflectMult = 1f;           // host: a mastered Aegis reflects twice as hard
        public Dictionary<AbilityId, float> MasteryXp = new Dictionary<AbilityId, float>();  // ability mastery (Mastery.cs)
        public float BarrierFrac;                     // replicated BarrierHp / BarrierMax, for drawing
        public float ShieldHp, ShieldT;        // Energy Ward
        public float WardT, WardFrac, WardInvuln;  // Martyr's ward: going down while it lasts gets you straight back up (WardT replicated)
        public float CompanionCd;              // host: summoner companion timer

        public int Level = 1, PendingPicks, Rerolls = Game.StartingRerolls;
        public RelicId Relic = RelicId.None;   // the relic slot (Relics.cs, replicated)
        public float OverHp;                     // health past max from a health shrine: soaked by damage after shields, never decays, lost when downed (Shrines.cs, replicated)
        public ulong ShrinesUsed;                // the health shrines this player has used, a bit per shrine (Shrines.Bit; replicated and saved)
        public readonly byte[] Stash = new byte[Market.Count];  // Black Market buys not yet placed, by BuildKind (Market.cs, replicated)
        public readonly int[] Hand = new int[Expansion.HandMax];  // room cards held, Piece values, empty slots 0 at the end (Pieces.cs, replicated)
        public bool CardsDealt;  // host: this player has had the starting hand (Pieces.cs, not replicated)
        public int Vectors = Game.VectorStart;  // the one currency (Docs/OneCurrency.md): shops, services and building, no cap (ExpansionGame.cs, replicated)
        public int MapSpent;  // host: vectors this player spent on the map in play; half come back when it resets (MapReset.cs, saved, not on the wire)
        public readonly int[] Shelf = NewShelf();  // this player's shop: upgrade ids, the first Game.ShelfLen of them are live (replicated)
        public int ShelfSold;                  // bit per shelf slot: bought (replicated)
        public int ShelfLen;                   // cards on the shelf now (replicated; Game.MaxShelf at most)
        public int Restocks;                   // Add stock bought this visit (replicated; each costs more, no limit)
        static int[] NewShelf() { var a = new int[Game.MaxShelf]; for (int i = 0; i < a.Length; i++) a[i] = -1; return a; }
        public bool ShopDone;                  // clicked Done shopping (replicated)
        public bool ReviveToken;               // bought at the Bazaar: get back up once by yourself (replicated)
        public bool SecondWind;                // the Second Wind modifier: get back up once by yourself this boss cycle (replicated)
        public float TokenT;                   // host: how long you've been down with a token
        public float Xp;
        public int[] Offer;  // three upgrade ids while choosing, otherwise null
        public OfferKind Offering;   // what the current offer is (replicated; Docs/CardKinds.md step 3). The Offer* flags below read it
        public bool OfferLegendary => Offering == OfferKind.Legendary;  // the current offer is a boss reward
        public int PendingLegendary; // boss rewards still to pick (host keeps the queue below)
        public readonly List<EnemyType> LegendaryQueue = new List<EnemyType>();
        public int PendingMods;      // weapon mods still to pick (one per boss, after its legendary)
        public bool OfferMod => Offering == OfferKind.Mod;  // the current offer is the weapon mod list
        public int PendingCards;     // boss card picks still to make (Expanding arena, room cards on: one per boss, after its legendary; BossCards.cs)
        public bool OfferCards => Offering == OfferKind.BossCards || OfferWave;  // the current offer is a card pick (boss or wave): Offer holds BossCards codes, not upgrade ids
        public int WavePicks;        // how many of PendingCards are wave card picks (2 cards after each wave, taken after the boss's; Hand.cs)
        public bool OfferWave => Offering == OfferKind.WaveCards || OfferStart;  // the current card offer is a wave card pick (no reroll)
        public bool StartPick;       // host: the starting piece pick (one of two, the first build round) is still to make; it is one of PendingCards (Hand.cs)
        public bool OfferStart => Offering == OfferKind.StartCards;  // the current card offer is the starting piece pick (a wave pick too: no reroll; the picker rolls the cards in, HudPicker.cs)
        public int PendingMilestones;  // milestone picks still to take: one every 10 levels, and lucky ones from the Milestone Compass
        public bool OfferMilestone => Offering == OfferKind.Milestone;  // the current offer is from the milestone pool
        public int PrizePicks;       // challenge room prizes still to pick: rare or better (Challenges.cs)
        public bool OfferPrize => Offering == OfferKind.Prize;  // the current offer is a challenge room's prize
        public int StunShots;        // Stun Gun: bolts left while it's out (replicated; StunGun.cs)
        public float GuardCd;        // host: until the next Warden's Guard arrives
        public WeaponDef LobbyWeapon;  // the weapon picked in the lobby, kept while a Soldier Calling's weapon is in your hands (SoldierCallings.cs; every game)
        public bool SecondOut;         // replicated: a second-slot Calling's weapon is out (Swap weapon; SoldierCallings.cs)
        public float CallingCd, CallingT;  // host: until a fallen Calling spider comes back; the Calling capstone's timer (Callings.cs)
        public float DroneCd, DroneBossCd, BomberCd;  // host: Hive Drones (next one back; next sting while hitting a boss) and Bomber Escort (QueenLoot.cs)
        public V2 LightPos, LightDisp;  // Searchlight: its pool (replicated), and where this screen draws it (Stun.cs)
        public float OverchargeT;           // Overcharge from a Static Shock: time left (replicated)
        public float Armor;                 // ballistic armor from an Armor Drop's vest (0-ArmorCap): soaks damage, never regenerates, kept between waves (replicated; ArmorDrop.cs)
        public RunStats Run = new RunStats();
        public int ReviveBy;         // host: who is reviving this downed player (credited when it completes)
        public bool Ready;           // pressed Ready for the next wave (replicated by Msg.WaveReady; WaveReady.cs)
        public BreakStatus Break;    // what they're doing in the break (host-worked out, replicated by Msg.WaveReady; WaveReady.cs)
        public byte BreakUi;         // host: what their screen shows in the break (BreakUiBox, BreakUiBuild, BreakUiShop, BreakUiOut)
        public bool AutoReady = true;  // 'Auto-ready from now on': counts as ready as soon as their picks are done (replicated; the app sets it from the player's saved choice)
        public float LifestealPool;  // host: Royal Jelly heals at most 10 HP per second
        public readonly List<int> Taken = new List<int>();
        public Stats Stats = new Stats();
        // Which ability sits on the 2nd, 3rd and 4th slots (the player picks; host-authoritative, sent with the upgrades).
        public AbilityId[] CardAbilities = { AbilityId.None, AbilityId.None, AbilityId.None };
        public Dictionary<int, float> StatOverrides = new Dictionary<int, float>();  // dev menu: hand-edited stats (index into Game.StatFields)
        public bool DevGod;  // dev menu: takes no damage
        public PerkId[] Perks = Arena.Perks.Empty;  // the perks brought into the run (host; RiotGear.cs)
        public float RiotT;  // Riot Gear: seconds until the shield is back, 0 = ready (RiotGear.cs)
        public bool DeathsDoorUsed, FirstLightUsed;  // host: the once-a-run perks spent (BossPerks.cs; saved)
        public float HonourT;  // host: Point of Honour's damage after a perfect parry (BossPerks.cs)
        public int FlourishN;  // host: Flourish's hits in the current string (BossPerks2.cs)
        public float FlourishAt, StaticIdleT;  // host: Flourish's last hit (RunTime); Static Charge: seconds without firing (BossPerks2.cs)
        public readonly AbilitySlot[] Slots = { new AbilitySlot(), new AbilitySlot(), new AbilitySlot(), new AbilitySlot(), new AbilitySlot() };  // Upgrades.SlotCount

        public float Speed => Def.Speed * Stats.SpeedMult * Game.MomentumMult(this) * Defs.KitSpeedMult(Kit) * (AdrenalineT > 0f ? Game.AdrenalineSpeed : 1f) * (OverchargeT > 0f ? Game.OverchargeMove : 1f) * (Game.Supplied(this) ? Game.SupplyMove : 1f) * Game.GustMult(GustT) * (DashT > 0f ? Game.HealDashSpeed : 1f) * (SwiftT > 0f ? Game.HolySwiftMult : 1f) * (CaltropT > 0f ? Game.CaltropSpeed : 1f) * (HarvestHold > 0f ? Game.HarvestSlow : 1f) * (RepelPull ? Game.RepelPullSelfSlow : 1f) * (MagGrab != 0 ? Game.MagSlow : 1f) * (NunStance == 1 ? Game.NunGuardSlow : 1f) * (NodStance == 1 && Weapon.Id == WeaponId.Nodachi ? Game.NodGuardSlow : 1f) * (VgStance == 1 && Weapon.Id == WeaponId.Vowguard ? Game.VgSanctSlow : 1f) * (JuggT > 0f ? Game.JuggSlow : 1f) * Game.ColSpeed(this) * Game.GolSpeed(this) * Game.SpSpeed(this) * Game.BoltSpeed(this) * Game.GlvSpeed(this) * Game.ExcSpeed(this) * Game.RodentSpeed(this) * Game.RavagerSpeed(this) * Game.BoilSpeedMult(this) * (TankT > 0f ? Game.TankSlow : 1f) * (Game.RocketOn(this) ? Game.RocketSlow : 1f) * (Game.FoamOn(this) ? Game.FoamSlow : 1f) * (TitheClock > 0f ? Game.TitheSlow : 1f) * (BbBrace ? Game.BraceSlow : 1f) * (ShardGuard ? Game.ShardGuardSlow : 1f) * (Game.EnergyDrinkOn(this) ? Game.EnergySpeed : 1f) * (PvpSlowT > 0f ? PvpSlowMult : 1f) * Game.FpSpeed(this) * Game.ApSpeed(this) * Game.SacSpeedOf(this) * Game.StaticRushSpeed(this) * Game.EyeSpeed(this) * (TtTailT > 0f ? Game.TtTailSpeed : 1f) * Game.CrMoveMult(this) * Game.OmSpeed(this) * Game.FfeSpeed(this) * (MetHeld ? Game.MeteorWalk : 1f);
        public float BarrierRadius => Game.BarrierRadius * Stats.BarrierRadiusMult;
        public float AuraRange => Game.AuraRange * Stats.AuraRangeMult;
    }
}
