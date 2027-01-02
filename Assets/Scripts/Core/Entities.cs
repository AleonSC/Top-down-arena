using System;
using System.Collections.Generic;
using System.IO;

namespace Arena
{
    // The match's small data types. The big ones have files of their own in Match/: Player.cs, Enemy.cs, Bullet.cs, Minion.cs,
    // FxKind.cs (effects) and Sfx.cs (sounds).
    public enum MatchState : byte { Idle, Fighting, Intermission, GameOver, Victory }

    public struct SoundCue
    {
        public Sfx Sfx;
        public bool Ally;  // your friend's shot: played quieter
        public float Quiet;  // 0..1, how much quieter for being far from you (0 = full volume; Game.QuietAt)

        /// The volume to play at, before the player's own sliders.
        public float Volume => (Ally ? 0.45f : 1f) * (1f - Quiet);

        public static implicit operator SoundCue(Sfx s) => new SoundCue { Sfx = s };
    }

    public class AbilitySlot
    {
        public AbilityId Id = AbilityId.None;
        public int Charges, MaxCharges = 1;
        public float Timer;  // time until the next charge comes back
    }

    /// A health pickup dropped by a dead enemy.
    public class Orb
    {
        public int Id;
        public int Owner;       // the player this copy is for (an enemy's or a crate's orb, Combat.cs SpawnOrbEach); 0: anyone's
        public bool Big, Tiny;  // Tiny: knocked loose by the Air Cannon
        public bool Blood;      // a blood orb: a Hemomancer's kill dropped it, for that Hemomancer only (Owner; Combat.cs DropBloodOrb)
        public bool Med;        // a medic orb: a Field Hospital's or a Supply Drop's
        public int Supply;      // host: the Supply Drop or Armor Drop zone that threw it (SupplyDrop.cs, ArmorDrop.cs; 0: none)
        public bool Vest;       // an Armor Drop's ballistic vest (ArmorDrop.cs): heals nothing, lies still, gives armor
        public int Hosp;        // host: the Field Hospital zone it lies in (FieldHospital.cs; 0: none): it only drifts to players inside
        public float MedHeal;   // host: what it heals
        public V2 Pos, Disp;
        public float Life;

        public float Radius => Vest ? Game.ArmorVestR : Big ? 11f : Med ? 8f : Blood ? 7f : Tiny ? 4f : 6f;
        public float Boost = 1f; // host: heals this much more (Undertow Pump's tiny orbs)
        public float Heal => Vest ? 0f : (Med ? MedHeal : Blood ? Game.BloodOrbHeal : Big ? Game.BigOrbHeal : Tiny ? Game.TinyOrbHeal : Game.OrbHeal) * Boost;
    }

    /// An area on the ground: Flame Wall, Blizzard, smoke, pools, wards, a meteor's warning and the like (ZoneKind).
    public class Zone
    {
        public int Id, Owner;
        public int RainStep;        // host: Danger Close's rounds up, then down, so far (GrenadeLauncher.cs)
        public bool Landed;         // host: a Proximity Shell or Gas Grenade has come down (its landing sound sent; TankAlts.cs)
        public ZoneKind Kind;
        public V2 Pos;
        public float Radius, T, Duration;
        public float DmgMult = 1f;  // host: owner's damage multiplier when cast
        public float HealMult = 1f; // host: the casting ability's mastery
        public float ExtraSlow;     // host: a mastered Blood Wall, Flame Wall or Smoke Bomb slows whoever it catches by this
        public int WallOpen;        // where a Blood Wall or Flame Wall can stand, a bit a piece (every game works it out: WallOpenAt, FlameOpenAt)
        public float ExtraRevive;   // host: mastered Healing Rain revives downed allies inside this much faster (1 = twice as fast)
        public bool Follow;         // host: mastered Soul Lantern moves with its owner
        public float DamageCut;     // host: allies inside take less damage (the Ninja's smoke)
        public bool Embers;         // host: a mastered Meteor leaves burning ground
        public bool Held;           // replicated: a Meteor still held over its caster's cursor (Meteor.cs)
        public float HeldT;         // host: for so long
        public float Aim;           // replicated: a Lumen Ward's cone points this way (follows its owner's aim) (radians; Pos is its apex, Radius its length); a Vein Trail: 1 when it will burst
        public bool Freezes;        // host: a mastered Lumen Ward freezes enemies outside its light (not bosses)
        public bool Consecrates;    // host: Hallowed Blade blesses the ground where it lands
        public float BlockHp;       // host: damage it can still soak (blocking zones)
        public float GuardFrac;     // replicated BlockHp fraction, for drawing (a Spirit Ward's soak)
        public bool Congealed;      // host: a Blood Pool that has set (GoreMortar.cs)
        public bool Bursts;         // host: a mastered Vein Rush trail that hasn't burst yet (VeinRush.cs)
        public float Soak, SoakMax, Soaked;  // host: a Spirit Ward's damage left to take for allies, its most, and what it has taken (SpiritWard.cs)
        public float TickT, HealBack;        // host: a Bloodbath's (a mastered Blood Totem's) time toward its next bleed (drain) tick, and the share of it that heals its owner (Bloodbath.cs)
        public byte[] Bones;        // replicated, a Bone Phalanx: each skeleton's health as a fraction of 255 (0 = broken); its length is how many (BonePhalanx.cs)
        public float Marched;       // replicated, a Bone Phalanx or a Stampede: px the line has walked from the gate; a Meteor: how far it has grown (0 to 1)
        public float[] BoneHp, SpearT;  // host, a Bone Phalanx: each skeleton's health and time to its next spear
        public float BoneMax;       // host, a Bone Phalanx: a skeleton's full health
        public V2 Origin;           // host, a Stampede: where its gate opened
        public float Heading;       // host, a Stampede: the way it charges out (Aim flips to face back on the return)
        public int Leg = -1;        // host, a Stampede: which charge it is on (0 out, 1 back)
        public float Bonk;          // host, a Decoy Dummy: what it deals swinging back at whoever hit it (DecoyDummy.cs)
        public HashSet<int> Passed;  // host, a Torii Gate: the players who have walked through it (ToriiGate.cs)
        public HashSet<int> Trampled, Slammed;  // host, a Stampede: enemy ids already hurt, and already slammed, on this charge
        public Dictionary<int, float> HitAt;  // host, a Mammoth Fall: when (its age) it last trampled each enemy (MammothFall.cs)
        public float Spool, GunCd; public int Side; public bool Quiet, Cap;  // host, a Deployable Turret (Cap also a mastered Blood Totem): Quiet folded away with no blast, Cap mastered; how far the barrels have spun up (0-1), time to its next round, which barrel fires next (DeployableTurret.cs)
        public V2 Origin2;          // replicated, a Tidal Tusker: where its second (mastered) stream ends; Origin the first's (TidalTusker.cs)
        public V2 OwnerAt;          // host, a Tidal Tusker: where its owner was last tick (the way they walk)
        public int Rider, BoltsLeft;  // replicated, a Ballista: who rides it (0 = nobody), bolts left (Ballista.cs); a Med Pylon: the teammate its laser heals (0 none; MedPylon.cs)
        public float BaReloadT;      // host, a Ballista: seconds between bolts (Windlass shortens it)
        public ZoneDef Def => Kits.Get(Kind);
    }

    public class Effect
    {
        public FxKind Kind;
        public V2 Pos, Pos2;  // Pos2: the far end of a lightning bolt
        public Rgba Color;
        public float Radius, T, Dur;
        public bool Juiced;  // the screen's visual effects have seen it (Game/Juice.cs); never sent
        public bool Heard;   // its sound has played on this machine (Game/ArcLockSoundBank.cs); never sent
    }

    public struct PlayerInput
    {
        public V2 Move;       // desired direction, length <= 1
        public V2 AimAt;      // point in arena coordinates
        public bool Fire;
        public bool Ability;  // held states; Game detects the presses
        public bool AbilityQ;
        public bool AbilityE;
        public bool AbilityShift;
        public bool Ultimate;
        public bool Parry;     // held: raise the parry shield toward the cursor
        public bool Dodge;         // pressed: dodge (Ctrl or a double tap of a movement key; Dodge.cs); this machine only
        public bool DodgeHeld;     // held: the key that started the dodge is still down (keep holding to sprint; Dodge.cs); this machine only
        public bool SwapWeapon;    // pressed: a second-slot Calling's Swap weapon key (SoldierCallings.cs); this machine only
        public bool WeaponAction;  // held: your weapon's secondary (Dragon Fang blink, Twin Blades lunge, Shuriken recall, Bo Staff stance, Kusarigama Dragnet); this machine only
    }
}
