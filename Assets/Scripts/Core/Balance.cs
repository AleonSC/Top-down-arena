namespace Arena
{
    /// The game's general balance numbers in one place: change a value and rebuild. Host and client must run the
    /// same build (a changed number isn't sent over the network).
    ///
    /// Every class, boss and system keeps its own numbers in a block at the top of its file, beside the code that
    /// uses them:
    ///   Stats       Defs.cs (roles, weapons, enemies) · Kits.cs (minions, zones) · each ability's AbilityDef entry
    ///               (cooldown, health cost) in its class's file
    ///   Classes     Knight.cs · Ninja.cs · Hemomancer.cs · Minions.cs (minions, Bear Totem, bleeding, chain lightning;
    ///               Elementalist and Summoner ability numbers are written in KitAbility) · Ultimates.cs (written in the code)
    ///   Weapons     Weapons.cs (revolver, bow, fanning, Twin Rifle) · Combat.cs (Homing Rounds) · Parry.cs ·
    ///               Stun.cs (Stun Gun, guard companion)
    ///   Enemies     EnemyAI.cs (Shielder, Spinner, Twin Reapers, the Warden's cross, gravity wells) · Warden.cs ·
    ///               Queen.cs · Singularity.cs · LateGame.cs (written in the code)
    ///   Difficulty  Difficulty.cs (the presets and every Custom knob: enemy health and damage, damage growth per wave,
    ///               counts, fire rate, elites, bullet budget, regeneration, orbs, revive time, hit grace)
    ///   Runs        Upgrades.cs (cards) · Mastery.cs (XP per level) · Shop.cs (the Bazaar) · Paths.cs · Modifiers.cs
    public partial class Game
    {
        // --- Waves ---------------------------------------------------------------------------------------------------

        /// Wounds (Docs/PowerStacking.md, owner Nov 2026): this share of every hit you take can't be healed back until a boss falls or a
        /// shrine, the Medic or a Rest clears it (owner Nov 20: it carries across waves, capped at WoundCap), so healing can't erase everything that gets through. Both arenas.
        public const float WoundShare = 0.2f;
        public const float WoundCap = 0.7f;  // wounds carry across waves (owner Nov 20; cap 70% owner Nov 24) but never take more than this share of max health

        public const float LayoutEnemyMult = 1.3f;  // regular waves with an arena layout (Layouts.cs) have 30% more enemies: walls and gates make them predictable, so there is room for more
        public const float OpeningCountdown = 3f;  // the opening GET READY after a pick held it (the starting piece, Head Start's levels): Waves.cs, LaunchIntro.cs
        public static float StartDelay = 3f;  // the opening GET READY; the Unity game raises it to LaunchFightAt (ArenaApp.Awake), which times its beam-in to it; the sim tests keep 3 s
        public const float IntermissionTime = 4f;
        public const int MaxWave = 50;
        const int LateBossWave = 20;
        const float LateBossScaling = 0.1f;  // bosses after wave 20 get +10% health per wave on top (x2 at 30, x4 at 50)
        public const float BossHpBonus = 1.1f;  // every boss: 10% more health (owner, Nov 2026), on top of BossHpMult
        /// Each boss's health on top of the normal scaling, so its fight lasts about 60-120 s (measured in the Boss Lab with
        /// Good bots, solo to trio). They differ because fixed-length phases and adds stretch some fights more than others.
        static float BossHpMult(EnemyType t)
        {
            switch (t)
            {
                case EnemyType.Warden: return 2.6f;        // the Warden (was 2.5: a duo of Good bots left the Count at ~22 s, before its searchlight could play; 3.25 made it 130 s, longer than the next two bosses, and a wall on Hard and Nightmare: Dec 2 audit)
                case EnemyType.HiveQueen: return 2.5f;    // (was 3.5: also 273 s)
                case EnemyType.ReaperOfDusk:
                case EnemyType.ReaperOfDawn:
                case EnemyType.DualReaper: return 0.8f;   // their phases already stretch the fight (was 1.2: Good bots ran out the 300 s cap with 25-50% left, Nov 30 audit)
                case EnemyType.Singularity: return 3f;
                case EnemyType.Colossus: return 2f;       // its breathers and phase changes stretch the fight (Colossus.cs) (was 2.3: about 1.5x the early bosses' fights, Nov 30 audit)
                case EnemyType.Duelist: return 1.8f;      // (was 2.8: about 2.3x the early bosses' fights, Nov 30 audit)
                case EnemyType.Lich: return 1.5f;         // (was 3.2: about 2.6x the early bosses' fights with Good bots, Nov 30 audit; 1.9 still 2.2x)
                case EnemyType.StormHerald: return 1.9f;  // (was 3.5: about 1.9x the early bosses' fights, Nov 30 audit; 2.6: 2.8x the Lich's health on wave 80, fights to 354 s, Dec 2 audit)
                case EnemyType.Devourer: return 1.7f;      // (was 2: two bots lost to it once Deployable Turret replaced Artillery Assault)
                case EnemyType.Eclipse: return 2.0f;      // the final boss: five phases, about twice as long as the others (Eclipse.cs) (was 5.5: about 3.5x with Good bots, Nov 30 audit; 4.1 still 2.7x; 3.5 timed out 71% of Normal-bot grid fights, 2.6 still 56%: no one stall, the fight just ran long)
                default: return 2.5f;
            }
        }
        public const float EliteSize = 1.25f;

        // --- Level-up picks ------------------------------------------------------------------------------------------

        public const int StartingRerolls = 2;
        public const int BossRerolls = 2;
        public const int MidRerolls = 1;  // everyone, after the 5th wave of each boss's ten (waves 5, 15, 25...; Nov 30 gameplay audit: rerolls were scarce outside the Soldier)

        // --- Health: regeneration, health orbs, reviving -------------------------------------------------------------

        // Passive regeneration, the small orb drop chance, the revive time and the hit grace (iframes) are set by the
        // run's difficulty (Difficulty.cs; Normal: 0.25 HP/s, 12%, 4 s, 0.25 s).
        const float BigOrbChance = 0.03f;   // rare large health orb
        public const float OrbHeal = 15f;
        public const float TinyOrbHeal = 6f;   // the Repulsion Cannon knocks these loose (Repulsion.cs)
        public const float BigOrbHeal = 60f;
        public const float OrbLifetime = 12f;
        public const int StageOrbBase = 2;  // a boss changing phase drops this many small health orbs, plus one per player (Warden.cs: StageOrbs)
        const float OrbMagnetRange = 110f;
        // Blood orbs: a Hemomancer's kill sometimes drops one, a small health orb only that Hemomancer sees and drinks; it
        // lasts longer and drifts to them from much further off, so it isn't wasted on a big map.
        public const float BloodOrbChance = 0.15f;
        public const float BloodOrbHeal = OrbHeal;
        public const float BloodOrbLife = 20f;
        public const float BloodOrbRange = 600f;
        const float ReviveRange = 70f;

        // --- Taking hits ---------------------------------------------------------------------------------------------

        const float ContactDamage = 15f;
        const float MeleeContactGrace = 0.3f;  // a melee swing that hits something keeps contact damage off you this long (body touches only, not bullets)
        const float BossContactEvery = 1f, BossShoveTime = 0.15f, BossShoveSpeed = 700f;  // about 105 px out

        // --- Hit feedback (drawing only) --------------------------------------------------------------------------------

        // An enemy under steady fire builds FlashHeat (Entities.cs): its white hit flash fades to a light tint, so a boss
        // everyone is shooting doesn't turn into a white blob. A fresh hit after a pause still flashes full white.
        public const float FlashHeatUp = 2.5f, FlashHeatDown = 2f;

        // --- The Healer's aura (every Healer heals allies near them) -------------------------------------------------

        public const float AuraRange = 170f;
        // HP/s an ally gets: AuraHealNear next to the Healer, falling in a straight line to AuraHealRim at the edge
        // (about 9 HP/s averaged over the circle; x the aura's heal multiplier). AuraHealAt has the curve.
        public const float AuraHealNear = 17f, AuraHealRim = 5f;
        public const float AuraMend = 0.004f;  // a share of max health a second the Healer's aura mends off a wound (x the aura's heal multiplier): 24% a minute
        public const float AuraSelfHeal = 1f;  // HP/s the aura heals the Healer themselves (x the aura's heal multiplier)
        const string AuraSource = "aura";
        // A Healer's heals past full health become a shield: up to this share of the target's max health, for this long.
        public const float OverhealCap = 0.2f, OverhealTime = 4f;

        // --- Soldier abilities, and the ones only very rare cards give -----------------------------------------------

        const float BarrierTime = 4f;
        const float BarrierCapacity = 360f;
        public const float BarrierRadius = 105f;
        const float PulseRange = 260f;
        const float PulseHeal = 60f;
        public const float DashTime = 0.18f;
        // Walking has a little weight (Game.cs, your own movement): full speed in WalkStartTime, a turn of more than 90 degrees
        // in WalkStopTime, and letting go of every move key glides to a stop over WalkCoastTime. Short enough to dodge with,
        // long enough to feel.
        public const float WalkStartTime = 0.06f, WalkStopTime = 0.04f, WalkCoastTime = 0.16f;
        const float DashSpeed = 1200f;
        const float BulldozeSpeed = 750f, BulldozeTime = 0.35f, BulldozeDamage = 60f, BulldozeTail = 0.35f;
        const float RoarTime = 5f, RoarReduction = 0.4f;
        const float AdrenalineCooldown = 14f, AdrenalineTime = 8f, AdrenalineCut = 0.3f, AdrenalineFire = 1.4f, AdrenalineSplashRange = 250f, AdrenalineSplashTime = 0.5f;  // Adrenaline.cs
        /// Wildcard (Docs/Wildcard.md): damage and ability cooldowns of a role that borrows gear from every class. First guesses.
        public const float WildcardDmgMult = 0.9f, WildcardCdMult = 1.25f;
        public const float AdrenalineSpeed = 1.3f;
        public const float HealDashSpeed = 1.7f;  // Healing Dash: the Ninja's sprint (Ninja.cs)
        const float LinkHeal = 8f;  // Soul Lantern's regeneration a second (SoulLantern.cs)
        const float MedkitCooldown = 14f, MedkitReach = 360f, MedkitFlight = 0.5f, MedkitLife = 6f;  // Medkit.cs
        public const float GrenadeRadius = 110f;  // the Twin Rifle's grenades (TwinGrenades.cs; public: the grenade's flight look draws it, SoldierLooks.cs)
        const float BlinkRange = 300f;
        public const float ShockwaveRange = 230f;  // (Shockwave.cs; public: the preview places its scene by it)
        const float ShockwaveDamage = 60f;
        const float OverdriveTime = 5f;
        const float TurretTime = 10f;

        // --- Elementalist abilities (the rest of their numbers are written in their cast code, Minions.cs) -------------------

        const float AegisCapacity = 300f;
        const float SpellRange = 420f;
    }
}
