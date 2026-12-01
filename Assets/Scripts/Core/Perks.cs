using System;
using System.Collections.Generic;

namespace Arena
{
    /// Perks: one-per-boss rules you bring into a run, unlocked by winning that boss's Boss Hunt. See Docs/RiotGear.md and
    /// Docs/BossHuntsAndPerks.md. New ids go at the end, before None (they will be sent over the network).
    public enum PerkId : byte { RiotGear, Contraband, SweetTooth, DeathsDoor, TimeDilation, Stoneset, PointOfHonour, SoulJar, Tailwind, HeartyAppetite, FirstLight, HiveSwarm, Reaping, EscapeVelocity, Landslide, Flourish, SoulTithe, StaticCharge, SecondCourse, Afterglow, None }

    public class PerkDef
    {
        public PerkId Id;
        public EnemyType Boss;
        public string Name;
        public string Line;        // the card's one line
        public string Tip;         // the tooltip
        public string UnlockText;  // what a locked card says
        public Func<Profile, bool> Unlock;
        /// False: listed but not playable yet (its effect isn't built), so it can't be equipped even if unlocked.
        public bool Built;
        /// A boss's second perk (won on Hard or Nightmare), not its first.
        public bool Second;
    }

    public static class Perks
    {
        /// Riot Gear (Warden): after a block the shield takes this long to come back, and you can't be hurt for RiotGraceT.
        public const float RiotRecharge = 30f;
        public const float RiotGraceT = 0.5f;

        // The other bosses' first perks (BossPerks.cs).
        public const float SweetToothHeal = 1.3f, SweetToothRange = 1.5f;   // Sweet Tooth: health orbs heal this much more, and draw from this much further
        public const float DeathsDoorInvuln = 1.5f;                         // Death's Door: once a run, going down leaves you at 1 HP and untouchable this long
        public const float TimeDilationR = 60f, TimeDilationSlow = 0.7f;    // Time Dilation: enemy shots this close to you move at this speed
        public const float StonesetPush = 0.6f;                             // Stoneset: knockback, wind and boss shoves move you this much
        public const float HonourWindow = 1.25f, HonourMult = 1.25f, HonourTime = 2f;  // Point of Honour: a longer perfect parry window; a perfect parry: more damage for a while
        public const float TailwindSpeed = 1.1f;                            // Tailwind: move speed while you aren't firing

        // The second perks (BossPerks2.cs).
        public const float ReapingBelow = 0.15f, ReapingRefund = 0.5f;      // Reaping: a kill on an enemy this low takes this off your 1st ability's cooldown
        public const float EscapeDodge = 1.25f;                             // Escape Velocity: dodges go this much farther
        public const float LandslideR = 90f, LandslidePush = 70f;           // Landslide: a dodge shoves enemies this near this far
        public const int FlourishEvery = 3;                                 // Flourish: every 3rd hit within FlourishGap of the last
        public const float FlourishGap = 2f, FlourishMult = 1.5f;
        public const float StaticIdle = 1f, StaticReach = 160f, StaticShare = 0.5f;  // Static Charge: idle this long, the next hit arcs to 2 enemies this near for this share
        public const int StaticJumps = 2;
        public const float SecondCourseCap = 0.2f;                          // Second Course: an orb's overflow becomes overhealth up to this share of max health
        public const float AfterglowRate = 2f;                              // Afterglow: cooldowns run this much faster while a boss can't be hurt

        public const int MaxSlots = 3;

        public static readonly PerkId[] Empty = new PerkId[0];

        public static readonly PerkDef[] All =
        {
            new PerkDef
            {
                Id = PerkId.RiotGear, Boss = EnemyType.Warden, Name = "Riot Gear", Built = true,
                Line = "Blocks a hit every 30 s",
                Tip = "You start every run with a shield that blocks the next hit that would hurt you. A block gives half a second of invulnerability, then the shield takes 30 seconds to come back.",
                UnlockText = "Win the Warden Hunt",
                Unlock = p => p.HuntWins(EnemyType.Warden) > 0,
            },
            new PerkDef
            {
                Id = PerkId.Contraband, Boss = EnemyType.Warden, Name = "Contraband", Built = true, Second = true,
                Line = "Free chest each cycle",
                Tip = "A treasure chest turns up on the first wave after each boss, and your item from any chest is rare or better. Teammates still get their own item from the same chest.",
                UnlockText = "Win the Warden Hunt on Hard or Nightmare",
                Unlock = p => p.HuntWinsHard(EnemyType.Warden) > 0,
            },
            First(PerkId.SweetTooth, EnemyType.HiveQueen, "Sweet Tooth", "Orbs heal 30% more",
                "Health orbs heal you 30% more, and drift to you from half again as far away."),
            First(PerkId.DeathsDoor, EnemyType.ReaperOfDusk, "Death's Door", "Cheat death once a run",
                "Once a run, a hit that would put you down leaves you at 1 health instead, and you can't be hurt for 1.5 seconds."),
            First(PerkId.TimeDilation, EnemyType.Singularity, "Time Dilation", "Shots near you slow 30%",
                "Enemy shots within 60 px of you move 30% slower, so there's a moment more to slip between them."),
            First(PerkId.Stoneset, EnemyType.Colossus, "Stoneset", "Pushed 40% less",
                "Knockback, wind and a boss's shove move you 40% less."),
            First(PerkId.PointOfHonour, EnemyType.Duelist, "Point of Honour", "Perfect parry: +25% damage",
                "Your perfect parry window is 25% longer, and a perfect parry gives you 25% more damage for 2 seconds."),
            First(PerkId.SoulJar, EnemyType.Lich, "Soul Jar", "Start with a revive token",
                "You start every run with a revive token: when you go down, you get back up by yourself, as with one bought from the Medic."),
            First(PerkId.Tailwind, EnemyType.StormHerald, "Tailwind", "+10% speed when not firing",
                "You move 10% faster while you aren't firing."),
            First(PerkId.HeartyAppetite, EnemyType.Devourer, "Hearty Appetite", "One more card each level",
                "Every level-up offer shows one more card (up to five)."),
            First(PerkId.FirstLight, EnemyType.Eclipse, "First Light", "First pick rare or better",
                "Your first level-up offer of a run is all rare or better cards, like a challenge prize."),
            Second(PerkId.HiveSwarm, EnemyType.HiveQueen, "Hive Swarm", "A Hive Drone flies with you",
                "A Hive Drone circles you all run, as the Hive Queen's legendary gives: it blocks shots, flies out to sting, and heals you a little coming home. With Hive Drones you get one more."),
            Second(PerkId.Reaping, EnemyType.ReaperOfDusk, "Reaping", "Finishing blows cool your 1st",
                "Killing an enemy that was below 15% health takes 0.5 seconds off your 1st ability's cooldown."),
            Second(PerkId.EscapeVelocity, EnemyType.Singularity, "Escape Velocity", "Dodges go 25% farther",
                "Your dodge carries you 25% farther in the same time."),
            Second(PerkId.Landslide, EnemyType.Colossus, "Landslide", "Your dodge shoves enemies",
                "Dodging shoves the regular enemies within 90 px of where you started 70 px away (bosses stand firm)."),
            Second(PerkId.Flourish, EnemyType.Duelist, "Flourish", "Every 3rd hit +50%",
                "Every third hit you land, each within 2 seconds of the last, does 50% more damage."),
            Second(PerkId.SoulTithe, EnemyType.Lich, "Soul Tithe", "+1 reroll per boss",
                "Each boss the party beats gives you one more reroll."),
            Second(PerkId.StaticCharge, EnemyType.StormHerald, "Static Charge", "Rest, then your hit arcs",
                "After a second without firing, your next hit arcs to the 2 nearest enemies within 160 px for half its damage."),
            Second(PerkId.SecondCourse, EnemyType.Devourer, "Second Course", "Orb overflow becomes a shield",
                "A health orb's heal past your max health becomes overhealth, up to 20% of your max, and orbs come to you at full health while there's room."),
            Second(PerkId.Afterglow, EnemyType.Eclipse, "Afterglow", "Cooldowns x2 in boss breaks",
                "While a boss can't be hurt (changing phase and the like), your abilities cool down twice as fast."),
        };

        /// A boss's second perk: unlocked by winning its Boss Hunt on Hard or Nightmare.
        static PerkDef Second(PerkId id, EnemyType boss, string name, string line, string tip)
        {
            var d = First(id, boss, name, line, tip);
            d.UnlockText += " on Hard or Nightmare";
            d.Unlock = p => p.HuntWinsHard(boss) > 0;
            d.Second = true;
            return d;
        }

        /// A boss's first perk: unlocked by winning its Boss Hunt.
        static PerkDef First(PerkId id, EnemyType boss, string name, string line, string tip)
        {
            string who = boss == EnemyType.ReaperOfDusk ? "Twin Reapers" : Defs.Get(boss).Name;
            if (who.StartsWith("The ")) who = who.Substring(4);
            return new PerkDef { Id = id, Boss = boss, Name = name, Built = true, Line = line, Tip = tip,
                UnlockText = "Win the " + who + " Hunt", Unlock = p => p.HuntWins(boss) > 0 };
        }

        public static PerkDef Get(PerkId id) => Array.Find(All, d => d.Id == id);

        public static PerkDef Get(string name)
        {
            PerkId id;
            return Enum.TryParse(name, out id) && id != PerkId.None ? Get(id) : null;
        }

        /// Is the perk unlocked for this profile (and playable)?
        public static bool Unlocked(Profile p, PerkId id)
        {
            var d = Get(id);
            return d != null && p != null && d.Built && (p.DevAllUnlocked || d.Unlock(p));
        }

        /// How many perks this profile may bring: one to start, a second after a first full-run win, a third after winning five different hunts.
        public static int Slots(Profile p)
        {
            if (p == null) return 1;
            if (p.DevAllUnlocked) return MaxSlots;
            int n = 1;
            if (p.RunsWon > 0) n++;
            if (p.HuntsWonCount >= 5) n++;
            return Math.Min(MaxSlots, n);
        }

        /// The equipped perks, in slot order.
        public static List<PerkId> Equipped(Profile p)
        {
            var list = new List<PerkId>();
            if (p == null) return list;
            foreach (var n in p.PerkNames)
            {
                var d = Get(n);
                if (d != null) list.Add(d.Id);
            }
            return list;
        }

        /// What this profile takes into a lobby: its equipped perks, as the host would accept them.
        public static PerkId[] Brought(Profile p)
        {
            var bytes = new List<byte>();
            foreach (var id in Equipped(p))
                bytes.Add((byte)id);
            return Sanitize(bytes);
        }

        public static bool IsEquipped(Profile p, PerkId id) => p != null && p.PerkNames.Contains(id.ToString());

        /// What the host accepts from a player's lobby message: real, playable perks, no repeats, one per boss, at most MaxSlots.
        /// (Whether the player has unlocked them is theirs to say, like their rank: a perk is never more than one slot's worth of power.)
        public static PerkId[] Sanitize(IEnumerable<byte> ids)
        {
            var list = new List<PerkId>();
            var bosses = new HashSet<EnemyType>();
            foreach (var b in ids)
            {
                var d = b < (byte)PerkId.None ? Get((PerkId)b) : null;
                if (d == null || !d.Built || list.Contains(d.Id) || bosses.Contains(d.Boss) || list.Count >= MaxSlots)
                    continue;
                list.Add(d.Id);
                bosses.Add(d.Boss);
            }
            return list.ToArray();
        }

        /// Perks by name (a saved run's), skipping any that no longer exist or aren't playable.
        public static PerkId[] FromNames(IEnumerable<string> names)
        {
            var ids = new List<byte>();
            foreach (var n in names)
            {
                var d = Get(n);
                if (d != null)
                    ids.Add((byte)d.Id);
            }
            return Sanitize(ids);
        }

        /// Equips a perk you've unlocked. A second perk from the same boss takes the first one's slot. False: it isn't yours, or every slot is full.
        public static bool Equip(Profile p, PerkId id)
        {
            if (!Unlocked(p, id))
                return false;
            string name = id.ToString();
            if (p.PerkNames.Contains(name))
                return true;
            var boss = Get(id).Boss;
            for (int i = 0; i < p.PerkNames.Count; i++)
            {
                var other = Get(p.PerkNames[i]);
                if (other != null && other.Boss == boss)
                {
                    p.PerkNames[i] = name;
                    return true;
                }
            }
            if (p.PerkNames.Count >= Slots(p))
                return false;
            p.PerkNames.Add(name);
            return true;
        }

        public static bool Unequip(Profile p, PerkId id) => p != null && p.PerkNames.Remove(id.ToString());

        /// Drops anything that isn't a real, unlocked perk any more, repeats, a second perk from one boss, and what no longer fits the slots.
        public static void Clean(Profile p)
        {
            var keep = new List<string>();
            var bosses = new HashSet<EnemyType>();
            int slots = Slots(p);
            foreach (var n in p.PerkNames)
            {
                var d = Get(n);
                if (d == null || !Unlocked(p, d.Id) || keep.Contains(n) || bosses.Contains(d.Boss) || keep.Count >= slots)
                    continue;
                keep.Add(n);
                bosses.Add(d.Boss);
            }
            p.PerkNames.Clear();
            p.PerkNames.AddRange(keep);
        }
    }
}
