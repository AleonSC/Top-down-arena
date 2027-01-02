using System.Collections.Generic;

namespace Arena
{
    // A friendly unit.
    /// A friendly unit: turrets, summoner companions and summoned creatures.
    public class Minion
    {
        public int Id, Owner;
        public MinionKind Kind;
        public V2 Pos, Disp;
        public float Aim;
        public float T = -1f, Duration;  // seconds left; -1 = a companion that stays
        public float Cd, Ang, HealRate;
        public V2 ShotsWas;              // host: where it stood at the last tick's shots (Combat.Enters)
        public float BlockHp, StaggerT;  // host: damage it can still soak; a staggered companion doesn't block
        public float GuardFrac = 1f;     // replicated: 0 while staggered or broken
        public bool Companion;
        public float Scale = 1f;         // replicated: Treant Rod's treant grows with extra projectiles
        public float Power = 1f;         // host: mastery of the ability that summoned it
        public float Hp, MaxHp, HurtT;   // host: a Warden's Guard's or thrall's health, and its contact-damage cooldown
        public bool Mastered;            // host: summoned by a mastered ability (Phoenix)
        public byte Pact = 255;          // replicated: the EnemyType a Thrall was; PactSlot (host) is its Force Pact slot
        public int PactSlot;
        public float Hold;               // host: Legion's pack circles its owner this many seconds before it is let loose
        public int Stacks;               // replicated: Alpha Call's Blood Scent stacks, 0 when not in it (2..5); a Honeybee Staff bee: 1 golden; a turret: which side of you it trots on (1, 2; 0 it stands); a thrown scythe: 0 dusk's, 1 dawn's
        public bool NoFrenzy;            // host: Legion's pack, which doesn't frenzy (the frenzy is for your other minions)
        public MinionDef Def => Kits.Get(Kind);
        public bool Sent;                // host: an Imp Caller imp sent out at something
        public bool Returning;           // host: one flying back to you (Apiary bees, soul imps, wyverns; Sent is still on)
        public int GoalEnemy;            // host: what it was sent at (0: just the point Goal)
        public V2 Goal, From;            // (From: where a thrown scythe left)
        public float SentT;              // host: how long it has been out
        public int Stings;               // host: a Hive Drone's stings left on this sortie (QueenLoot.cs)
        public int LinkTo;               // replicated: the player a Soul Lantern is linked to (SoulLantern.cs)
        public int Seat;                 // host: an Imp Caller imp's place behind you, from 1 (0: none yet) (ImpCaller.cs)
        public float Launch;             // host: a Bat Swarm bat circles its owner this long before it dives (BatSwarm in BatSwarm.cs)
        public int BiteN;                // host: a Bat Swarm bat's bites so far (every other one shows a slash)
        public int Head;                 // host: a Hydra's next head to spit (Hydra.cs)
        public V2 Vel;                   // host: a World Tree butterfly's velocity (WorldTree.cs)
        public float Wind;               // replicated: a Titan's slam, 0 at rest and 0..1 over its wind-up and follow-through (Titan.cs); a bee: 0..1 hatching, 1 flying, 1..2 bouncing off honey (HoneybeeStaff.cs)
        public float SlamT = -1f;        // host: a Titan's time into its slam, -1 when not slamming
        public bool Stood, SlamHit;      // host: a Titan has finished rising; its slam has landed
        public System.Collections.Generic.HashSet<int> Burrowed;  // host: the enemies a Burrower has already bitten (Earthquake.cs)
        public bool Capstone;            // host: a Burrower from a mastered Earthquake (freezes what it bites)
        public float SeedCd;             // host: a Treant Rod Treant's time to its next seed (TreantRod.cs)
        public int Alpha;                // host: a Bone Colossus's Skeleton Guards fused into it, 0 a normal minion (BoneGuard.cs)
        public float Ring;               // host: a Twin Scythe's circle round its owner, signed by which way it spins (ReaperLoot.cs)
        public float Feast, FeastT;      // host: a Calling demon's Soul Feast bonus and the time before it fades (Callings.cs)
        public int CrySlot, CryN, CryBullet;  // host, a Clot Crystal: its place round its owner of CryN, and the bullet it is going for (0: none) (ClotCrystals.cs)
        public float CryT;                // host, a Clot Crystal: time in its state (Stacks)
        public V2 CryFrom, CryTo;          // host, a Clot Crystal: where a jerk (or the melt) starts, and where the jerk ends
    }
}
