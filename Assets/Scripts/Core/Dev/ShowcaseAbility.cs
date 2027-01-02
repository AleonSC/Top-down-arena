using System;
using System.Collections.Generic;

namespace Arena
{
    /// How the lobby's loadout preview (Showcase.cs) plays an ability or an ultimate: one line in Table for each that a bare press
    /// from where the weapon stands would not show. Those you fight as or with (Blood Golem, a Literal Tank...) pull Fire and walk
    /// among the dummies, those that change your weapon fire it, those with more presses get them, those with a short reach stand
    /// close, those that help teammates have some. To preview a new ability that needs any of this, add a line to Table and nothing
    /// else; the suite `showcaseabilities` fails on one whose demo neither hurts a dummy nor heals anyone.
    public static class ShowcaseAbility
    {
        /// A point in the arena for this tick, `since` s after the cast; null: as usual.
        public delegate V2? Spot(Game g, Player me, float since);
        /// Anything else the demo does this tick, on top of the rest of its line.
        public delegate void Act(Game g, Player me, float since, float dt, ref PlayerInput input);

        public class Demo
        {
            public float Near;               // how far off the dummies stand (0: as for the weapon)
            public float See;                // the view reaches at least this far ahead
            public float Every;              // s between casts (0: Showcase's own)
            public bool Allies;              // stand-in teammates, for one whose bot rule doesn't ask for them (Showcase.TargetsAlly)
            public Func<Player, bool> On;    // while this is true its own attack is used: Fire held, or clicked every Click s
            public float Click;
            public bool Weapon;              // your weapon fires, from WeaponFrom s after the cast
            public float WeaponFrom;
            public float[] Again;            // presses of the key again, s after the cast
            public Spot Cast;                // where the cursor is at the cast (null: the dummies, or a teammate for one that targets them)
            public Spot Aim;                 // ...and after it
            public Spot Walk;                // where you walk to (null: the usual stroll)
            public bool Seeks;               // ...also while On isn't true yet (it walks up to what it takes or climbs into); others stroll home once it's over
            public Act Do;
        }

        static readonly Demo plain = new Demo();

        /// This ability's line, or a blank one.
        public static Demo Of(AbilityId id)
        {
            Demo d;
            return Table.TryGetValue(id, out d) ? d : plain;
        }

        public static bool Has(AbilityId id) => Table.ContainsKey(id);

        // --- Where to walk and aim -----------------------------------------------------------------------------------

        static V2 Ahead(float d) => Showcase.Home + new V2(0f, -d);

        /// The dummy whose turn it is: the middle one, the left, the middle, the right, `secs` each.
        static int Turn(float since, float secs)
        {
            int k = (int)(Math.Max(0f, since) / secs) % 4;
            return k == 1 ? 0 : k == 3 ? 2 : 1;
        }

        /// The cursor on the dummy whose turn it is.
        static Spot Face(float secs) => (g, me, since) => g.ShowcaseDummySpot(Turn(since, secs));

        /// Walk up to the dummy whose turn it is and stop `gap` px short of it (after `from` s).
        static Spot Hunt(float secs, float gap, float from = 0f) => (g, me, since) =>
        {
            if (since < from)
                return null;
            V2 at = g.ShowcaseDummySpot(Turn(since, secs));
            return at + (Showcase.Home - at).Normalized() * gap;
        };

        /// Run rings round a point `ahead` px in front of where you start.
        static Spot Ring(float ahead, float r, float turnSecs, float until = 999f) => (g, me, since) =>
            since > until ? (V2?)null : Ahead(ahead) + V2.FromAngle(MathX.Pi / 2f + since * MathX.Tau / turnSecs) * r;

        /// Walk to the nearest of the places `find` gives, as long as there are any.
        static Spot Fetch(Func<Game, Player, IEnumerable<V2>> find, float from = 0f) => (g, me, since) =>
        {
            V2? best = null;
            if (since >= from)
                foreach (var at in find(g, me))
                    if (best == null || at.DistanceSq(me.Pos) < best.Value.DistanceSq(me.Pos))
                        best = at;
            return best;
        };

        static IEnumerable<V2> OrbsOf(Game g, Player me)
        {
            foreach (var o in g.Orbs.Values)
                if (o.Vest ? me.Armor <= 0f : CanDrink(me, o))
                    yield return o.Pos;
        }

        static bool CanDrink(Player me, Orb o) => (o.Owner == 0 || o.Owner == me.Id) && me.Hp < me.MaxHp;

        static IEnumerable<V2> ZonesOf(Game g, ZoneKind kind)
        {
            foreach (var z in g.Zones.Values)
                if (z.Kind == kind)
                    yield return z.Pos;
        }

        static Spot At(float ahead) => (g, me, since) => Ahead(ahead);

        // --- The abilities -------------------------------------------------------------------------------------------

        static readonly Dictionary<AbilityId, Demo> Table = new Dictionary<AbilityId, Demo>
        {
            // You fight as it, or with what it hands you: its own Fire, among the dummies.
            { AbilityId.BloodGolem, new Demo { Near = 170f, See = 330f, On = Game.GolStanding, Aim = Face(1.5f), Walk = Hunt(1.5f, 78f, Game.GolGather),
                Do = (Game g, Player me, float since, float dt, ref PlayerInput i) => i.WeaponAction = Game.GolStanding(me) && ShowcaseAlt.Tap(since, dt, 4.5f, 4f) } },  // ...and Hurl Clot
            { AbilityId.StoneColossus, new Demo { Near = 180f, See = 330f, On = Game.ColOn, Aim = Face(2.4f), Walk = Hunt(2.4f, 70f, Game.ColRise) } },
            { AbilityId.RockGloves, new Demo { Near = 150f, See = 210f, On = Game.GlvOn, Aim = Face(1.2f), Walk = Hunt(1.2f, 95f, Game.GlvGather) } },
            { AbilityId.SpiritAvatar, new Demo { Near = 170f, See = 230f, On = Game.SpOn, Aim = Face(1.6f), Walk = Hunt(3.2f, 100f, Game.SpRise) } },
            { AbilityId.Excalibur, new Demo { Near = 170f, See = 230f, On = Game.ExcOn, Walk = Hunt(3f, 110f, Game.ExcDraw) } },
            { AbilityId.ForbiddenPath, new Demo { Near = 220f, On = Game.FpOn, Aim = Face(1.5f) } },
            { AbilityId.SacrificialRitual, new Demo { Near = 170f, On = Game.SacOn, Aim = Face(1.1f), Walk = Hunt(1.1f, 45f, Game.SacRite) } },
            { AbilityId.BloodRavager, new Demo { Near = 130f, See = 220f, On = Game.RavagerOn, Click = 0.3f, Aim = Face(1f), Walk = Ring(110f, 75f, 3.2f) } },
            { AbilityId.LivingBolt, new Demo { Near = 190f, On = Game.BoltOn, Aim = Face(0.8f) } },
            { AbilityId.AstralProjection, new Demo { Near = 240f, On = Game.ApOn, Aim = Face(1.2f),
                Do = (Game g, Player me, float since, float dt, ref PlayerInput i) => i.Parry = Game.ApOn(me) && ShowcaseAlt.Hold(since, 4f, 3.5f, 0.2f) } },  // ...and over to the other teammate
            { AbilityId.Possess, new Demo { On = Game.PsOn, Aim = Face(1f), Allies = true, Every = 4.5f } },
            { AbilityId.LiteralTank, new Demo { Near = 260f, On = Game.TankOn, Aim = Face(1.8f), Walk = (g, me, since) => since > 8f && since < 12f ? Ahead(260f) : (V2?)null } },  // it shells them, then drives over them
            { AbilityId.RocketDrop, new Demo { Near = 290f, On = Game.RocketOn, Seeks = true, Cast = At(70f), Aim = Face(1.2f),
                Walk = (g, me, since) => Game.RocketOn(me) || since > Game.RocketWait ? (V2?)null : Ahead(70f) } },  // (step up to the pod for the launcher)
            { AbilityId.HazardFoam, new Demo { Near = 220f, On = Game.FoamOn,
                Aim = (g, me, since) => Ahead(130f) + new V2((float)Math.Sin(since * 1.1f) * 120f, 0f) } },  // a wall of it, side to side
            { AbilityId.TrojanHorse, new Demo { Near = 300f, On = Game.Riding, Seeks = true, Aim = Face(1.4f), Walk = Fetch((g, me) => ZonesOf(g, ZoneKind.TrojanHorse)),
                Do = (Game g, Player me, float since, float dt, ref PlayerInput i) => { if (!Game.Riding(me) && since > 1.5f) g.HorseInteract(); } } },
            { AbilityId.Ballista, new Demo { Near = 260f } },

            // It makes your weapon (or what it hits) better: the weapon shows it.
            { AbilityId.BloodBoil, new Demo { Weapon = true } },
            { AbilityId.OniMask, new Demo { Weapon = true } },
            { AbilityId.BloodDebt, new Demo { Weapon = true, Every = 10f } },
            { AbilityId.WarStandard, new Demo { Weapon = true } },
            { AbilityId.MyDomain, new Demo { Weapon = true, WeaponFrom = 0.5f } },
            { AbilityId.SigilOfRuin, new Demo { Weapon = true, Every = 6.5f } },
            { AbilityId.Vanish, new Demo { Weapon = true, WeaponFrom = 1.2f, Every = 5f } },
            { AbilityId.Adrenaline, new Demo { Weapon = true } },
            { AbilityId.Gauntlet, new Demo { Near = 170f, Weapon = true, WeaponFrom = 0.9f, Every = 5f, Walk = (g, me, since) => since > 0.5f && since < 3f ? Hunt(99f, 45f)(g, me, since) : null } },
            { AbilityId.Bastion, new Demo { Near = 230f, Weapon = true } },
            { AbilityId.SupplyDrop, new Demo { Near = 200f, Allies = true, Cast = At(110f), Weapon = true, WeaponFrom = 2f } },

            // More presses.
            { AbilityId.Bulldoze, new Demo { Near = 90f, See = 200f, Every = 5f, Again = new[] { 0.5f, 1.1f } } },  // the clothesline back through them, then the dropkick
            { AbilityId.VeinTithe, new Demo { Near = 200f, Again = new[] { 5f } } },  // crush the heart
            { AbilityId.PhaseStep, new Demo { Near = 62f, See = 230f, Cast = At(220f), Aim = At(220f) } },  // out from among them, over the rune

            // Short reach: the dummies come closer.
            { AbilityId.BladeFan, new Demo { Near = 66f, See = 180f, Every = 5.5f } },
            { AbilityId.SenbonSeekers, new Demo { Near = 170f } },
            { AbilityId.Flood, new Demo { Near = 62f, See = 190f, Every = 5f } },
            { AbilityId.BloodFreeze, new Demo { Near = 180f, Every = 6.5f } },
            { AbilityId.ThornBloom, new Demo { Near = 170f } },
            { AbilityId.ArterialSpray, new Demo { Near = 150f } },
            { AbilityId.FlashFire, new Demo { Near = 180f } },
            { AbilityId.WaterWard, new Demo { Near = 68f, See = 150f } },
            { AbilityId.DecoyDummy, new Demo { Near = 180f, Every = 6f } },
            { AbilityId.BloodGarden, new Demo { Near = 150f, Allies = true, Walk = Fetch(OrbsOf) } },
            { AbilityId.Heartbeat, new Demo { Near = 220f, Walk = Fetch(OrbsOf) } },
            { AbilityId.StaticBubble, new Demo { Near = 90f, See = 190f, Allies = true } },
            { AbilityId.OctopusFamiliar, new Demo { Near = 100f, See = 170f, Cast = (g, me, since) => me.Pos } },  // (it guards you, in among them)

            // Cover: far enough that the shots it stops are seen coming.
            { AbilityId.ShieldWall, new Demo { Near = 220f } },
            { AbilityId.LastStand, new Demo { Near = 220f } },
            { AbilityId.VectorWall, new Demo { Near = 240f, Cast = At(110f) } },
            { AbilityId.ShadowClone, new Demo { Near = 220f } },
            { AbilityId.BloodShell, new Demo { Near = 220f } },
            { AbilityId.CeremonialArmor, new Demo { Near = 95f, See = 170f } },
            { AbilityId.IceArmor, new Demo { Near = 150f, See = 190f, Every = 8f } },
            { AbilityId.SmokeBomb, new Demo { Near = 220f, Allies = true } },
            { AbilityId.AegisStandard, new Demo { Near = 220f, Allies = true } },
            { AbilityId.DragPylon, new Demo { Near = 180f } },

            // You have to move.
            { AbilityId.CaltropRun, new Demo { Near = 130f, See = 200f, Every = 5f, Walk = Ring(125f, 62f, 2f, Game.CaltropRunTime) } },
            { AbilityId.HealingDash, new Demo { Every = 5f,
                Walk = (g, me, since) => since > Game.HealDashTime ? (V2?)null : Showcase.Home + new V2((float)Math.Sin(since * 2.6f) * 150f, 30f) } },  // past both teammates
            { AbilityId.GustGate, new Demo { Every = 6f, Cast = At(95f), Walk = (g, me, since) => Ahead((int)(since / 1.3f) % 2 == 0 ? 190f : 0f) } },
            { AbilityId.ArmorDrop, new Demo { Near = 200f, Cast = At(120f), Walk = Fetch(OrbsOf) } },
            { AbilityId.ChaliceOfLife, new Demo { Walk = Fetch((g, me) => g.ShowcaseChalices(me), 1.5f) } },
            { AbilityId.TacticalVest, new Demo { Near = 220f, Every = 6f, Walk = Fetch((g, me) => g.ShowcaseGadgets(me)),
                Do = (Game g, Player me, float since, float dt, ref PlayerInput i) =>
                {
                    if (since < 0.8f)
                        return;
                    if (me.Gadget == GadgetId.None)
                        g.PickUpGadget();
                    else if (ShowcaseAlt.Tap(since, dt, 0.6f, 0.3f))
                        g.UseGadget(g.ShowcaseDummySpot(Turn(since, 0.6f)));
                } } },

            // It helps teammates: give it some.
            { AbilityId.HeartOfTheSwarm, new Demo { Near = 220f, Allies = true, Cast = At(130f), Aim = At(130f) } },
            { AbilityId.TortoiseOracle, new Demo { Near = 220f, Allies = true, Cast = At(100f), Weapon = true, WeaponFrom = 0.8f } },
            { AbilityId.HoneyRaid, new Demo { Near = 220f, Allies = true, Cast = At(110f) } },
            { AbilityId.SleepyCat, new Demo { Near = 220f, Allies = true, Aim = Face(1.3f) } },
            { AbilityId.EyeOfCalm, new Demo { Near = 180f, Allies = true } },
            { AbilityId.ConduitWeb, new Demo { Near = 220f, Allies = true } },
            { AbilityId.PressurePointPress, new Demo { Near = 220f, Allies = true } },
            { AbilityId.SanctumSigil, new Demo { Near = 170f, Allies = true } },
            { AbilityId.MedPylon, new Demo { Allies = true, Cast = At(60f) } },
            { AbilityId.SafeRoom, new Demo { Near = 260f, Allies = true, Cast = At(0f) } },
            { AbilityId.FieldHospital, new Demo { Near = 260f, Allies = true, Cast = At(0f) } },
            { AbilityId.MendingWeb, new Demo { Near = 200f, Allies = true, Every = 5f, 
                Cast = (g, me, since) => me.Run.AbilitiesUsed % 2 == 0 ? g.ShowcaseAllyPos(0) : g.ShowcaseDummySpot(1) } },
        };
    }
}
