using System;
using System.Collections.Generic;

namespace Arena
{
    /// Which regular enemy types a wave brings for the first time, and a one-line note on what to do about each, for the
    /// new-enemy chips under the between-waves box (Game/NewEnemyChips.cs, Docs/EnemyReadability.md section 4).
    public partial class Game
    {
        /// The melee rushers' unlock waves (their own list in BuildWave; the shooters and non-shooters are in WavePool).
        static readonly (EnemyType Type, int From)[] MeleeUnlocks =
        {
            (EnemyType.Swarmer, 1), (EnemyType.Brute, 3), (EnemyType.Lunger, 5),
        };

        /// The regular types the next fight brings, from the state between waves (the same rules as BuildWave, without its
        /// rolls): `all` the types it draws from (the boss factions' first), `fresh` the ones it brings for the first time
        /// (a lesson's star, a member's debut, a lesson's new members, a faction member the approach reaches now, or a
        /// regular type the pool or the rushers gain). Both empty when the boss is next. The new-enemy chips and the Next
        /// wave panel read it on every screen (Game/NewEnemyChips.cs, Game/WaveClearedUi.cs).
        public void NextFightTypes(List<EnemyType> all, List<EnemyType> fresh)
        {
            if (BossNext)
            {
                all.Clear();
                fresh.Clear();
                return;
            }
            FightTypes(NextTrackWave, LongLegs ? ShownWave + 1 : 0, all, fresh);
        }

        /// The same for track wave n, fought as shown wave `shown` (0: not a Campaign's legs).
        public void FightTypes(int n, int shown, List<EnemyType> all, List<EnemyType> fresh)
        {
            all.Clear();
            fresh.Clear();
            if (Quick)
                shown = n;  // (its first ten waves are lessons too: LessonAt)
            int at = shown >= 1 ? (shown - 1) % 10 + 1 : n - Bosses.LastBossWave(n - 1);  // (the wave of the boss's approach: PickDebuts)
            int step = ApproachStepAt(n);
            float themed = 0f;
            if (CampaignOn)
            {
                if (step > 0)
                    foreach (var sl in Approaches.Campaign(n, shown))
                    {
                        themed = 1f;
                        if (sl.Current)
                            FactionTypes(sl.Faction, n, step, at, shown, all, fresh);
                        else
                            foreach (var m in sl.Faction.Members)
                                if (shown <= 0 || sl.Pool > 0f || m.Fade >= at)  // (the last boss's faction fading out: BuildApproach)
                                    Add(all, m.Type);
                    }
            }
            else
            {
                themed = ApproachShare(n);
                if (themed > 0f)
                {
                    var f = ModeRules.BossBuildup ? FactionFor(ApproachBossAt(n)) : Approaches.For(ApproachBossAt(n));
                    if (f != null)
                        FactionTypes(f, n, step, at, shown, all, fresh);
                }
            }
            if (themed >= 1f && n < RecipeFrom)
                return;  // (a fully themed wave before the recipe: the factions' enemies only)
            foreach (var t in WavePool(n))
                Add(all, t);
            foreach (var m in MeleeUnlocks)
                if (m.From <= n && (n >= RecipeFrom || MeleeShare(n) > 0f))
                    Add(all, m.Type);
            if (CampaignOn)
                return;  // (a Campaign's regular mix only fills in late, by the rolls: never called new)
            var before = n > 1 ? WavePool(n - 1) : new List<EnemyType>();
            foreach (var t in WavePool(n))
                if (!before.Contains(t))
                    Add(fresh, t);
            foreach (var m in MeleeUnlocks)
                if (m.From == n)
                    Add(fresh, m.Type);
        }

        /// A boss faction's part of a wave: its lesson in a Campaign (the star, the members it adds), else the members the
        /// approach reaches (new: the ones it reaches this step), and the debuts either way.
        void FactionTypes(FactionDef f, int n, int step, int at, int shown, List<EnemyType> all, List<EnemyType> fresh)
        {
            foreach (var m in f.Members)
                if (m.Debut != 0 && m.Debut == at)
                {
                    Add(fresh, m.Type);
                    Add(all, m.Type);
                }
            var l = LessonAt(f, shown);
            if (l == null)
            {
                foreach (var m in f.Members)
                    if (m.From <= step)
                    {
                        Add(all, m.Type);
                        if (m.From == step)
                            Add(fresh, m.Type);
                    }
                foreach (var q in f.Squads)
                    if (q.From <= step)
                        SquadTypes(q, all);
                var finale = FinaleNow(f, n);
                if (finale != null)
                {
                    SquadTypes(finale, all);
                    foreach (var m in f.Members)
                        if (m.From > step && Array.IndexOf(finale.Members, m.Type) >= 0)
                            Add(fresh, m.Type);  // (an early set piece brings a member before its step: the Lich's Grave Callers in Quick Play's wave 5)
                }
                return;
            }
            if (l.Star.HasValue)
            {
                Add(fresh, l.Star.Value);
                Add(all, l.Star.Value);
            }
            bool firstLesson = (shown - 1) % 10 == 0;  // (a cycle's first lesson: its members are the faction's first; later ones add each newcomer as the star)
            foreach (var m in l.Members ?? f.Members)
            {
                Add(all, m.Type);
                if (firstLesson && l.Members != null)
                    Add(fresh, m.Type);
            }
            var squads = f.SquadsOf(LessonIndex(f, shown));
            foreach (var q in squads)
                SquadTypes(q, all);
            if (l.Also != null)
                foreach (var q in f.Squads)
                    if (q.Name == l.Also)
                        SquadTypes(q, all);
            var piece = LessonFinale(f, l, n);
            if (piece != null)
            {
                SquadTypes(piece, all);
                foreach (var t in piece.Members)
                    if (!f.TaughtBy(LessonIndex(f, shown), t))
                        Add(fresh, t);  // (Quick Play's wave 5 set piece, before the lesson on its enemies)
            }
        }

        static void SquadTypes(SquadDef q, List<EnemyType> all)
        {
            foreach (var t in q.Members)
                Add(all, t);
        }

        static void Add(List<EnemyType> list, EnemyType t)
        {
            if (!list.Contains(t))
                list.Add(t);
        }

        /// One line on what the enemy does and how to answer it; "" for a type without one. Short enough for two lines of a chip.
        public static string EnemyNote(EnemyType t)
        {
            switch (t)
            {
                case EnemyType.Worker: return "Small and quick, and faster in a crowd. Don't get surrounded.";
                case EnemyType.Soldier: return "Armoured while it charges: wait out the rush, then hit it.";
                case EnemyType.CombShield: return "Wax-cell shield stops most shots. Break its cells, or flank it.";
                case EnemyType.HoneyLobber: return "Lobs honey at the red ring. Leave the spot; the puddle slows you.";
                case EnemyType.Stinger: return "Charges a venom lance, then fires one dart that stuns. Strafe across the line.";
                case EnemyType.Needler: return "Locks on, then fires needles straight at you. Keep moving, rush it as it reloads.";
                case EnemyType.Bumble: return "A huge, slow rusher with a heavy landing. Back off and keep firing.";
                case EnemyType.Hornet: return "Circles, shows a red lane, then darts along it. Leave the lane.";
                case EnemyType.Debris: return "Spirals in at you, hard to line up. Lead your shots into the curve.";
                case EnemyType.VoidAcolyte: return "Three orbs that bend in to meet on you. Step forward or back, not sideways.";
                case EnemyType.DustDevil: return "Weaves in and shoves you when it touches. Keep a wall off your back.";
                case EnemyType.SquallGunner: return "Its shots curve back onto you on its wind. Dodge against the curve.";
                case EnemyType.Stormcaller: return "Calls a strike under you: step out of the ring before it lands.";
                case EnemyType.Grounder: return "Its shield grounds your shots and claps them back. Flank it, or find the gap.";
                case EnemyType.Pylon: return "A pair plants either side of you; the arc flickers, then fires. Step off the line.";
                case EnemyType.Thunderhead: return "Drops a row of strikes ahead of it. Sidestep the row, don't run along it.";
                case EnemyType.BallLightning: return "Two arc to each other, then each pops. Kill them far away, never walk between.";
                case EnemyType.Lineman: return "Marks a player. The marked one walks away from the team before it jumps.";
                case EnemyType.Pulsar: return "Two beams flicker, then sweep a quarter turn. Walk the way they turn.";
                case EnemyType.Ember: return "Weaves in, leaving sparks hanging behind it. Don't cut through its trail.";
                case EnemyType.CoronaPriest: return "Its halo flares, then a ring with one gap beside you. Step into the gap.";
                case EnemyType.Heliograph: return "A line flickers, then burns. Step off the line, not back along it.";
                case EnemyType.Moonward: return "Its moon swallows your shots. Fire when the moon swings round the back.";
                case EnemyType.Gnomon: return "Its lantern swells, then flashes. Step into the slab's shadow.";
                case EnemyType.DuskLobber: return "Lobs a pool of dark that drains you. Stay in the light.";
                case EnemyType.Sickle: return "Its crescent loops through you and comes back. Dodge it twice.";
                case EnemyType.Nova: return "Lights a 3 s fuse, then goes nova. Burst it while it's lit, or back off.";
                case EnemyType.Graviton: return "Lobs a small well by you that drags you in. Get clear, or shoot the well.";
                case EnemyType.Orbiter: return "Circles you, then slings a flaring orb straight at you. Sidestep the flare.";
                case EnemyType.Collapsar: return "Implodes when killed: a pull, then a ring of shots. Kill it at range.";
                case EnemyType.Lens: return "Its lens bends shots round its face. Get to its side; it turns slowly.";
                case EnemyType.WhiteDwarf: return "Flashes, then shoves you and turns your shots round. Hold fire on the flash.";
                case EnemyType.Rubble: return "Rolls at you in weaving pairs. Don't get surrounded.";
                case EnemyType.Quarryman: return "Walks straight at you, its lamp lighting the way. Sidestep it.";
                case EnemyType.Fencer: return "Shows a short red line, then hops down it. Step off the line.";
                case EnemyType.BladeDancer: return "Lunges down its line and leaves blades that fire sideways. Never stand beside the line.";
                case EnemyType.Parrier: return "Parries your shots back from the front. Get behind it.";
                case EnemyType.Second: return "Glints, then throws a fan of five daggers. Slip between them.";
                case EnemyType.Marshal: return "Draws a gold circle round you. Fight in the middle, not on the edge.";
                case EnemyType.Harlequin: return "Dashes an X of blades through you. Stand in a gap of the X.";
                case EnemyType.Mummer: return "Splits into three. Only the real one's shots are solid.";
                case EnemyType.Gallant: return "Salutes, then lunges. Parry as it arrives to leave it open.";
                case EnemyType.Stomper: return "Lifts a foot, then stomps out a push ring. Step into the green gap.";
                case EnemyType.Gnawling: return "Mouths on legs, weaving at you in pairs. Don't get surrounded.";
                case EnemyType.Butcher: return "Raises its cleaver, then chops in front. Step back out of the half-circle.";
                case EnemyType.Gulper: return "Swells, then breathes you in. Step out of the cone sideways.";
                case EnemyType.CarcassBearer: return "Break its meat and it drops a morsel. Squash it before a Gnawling eats it.";
                case EnemyType.BileSpitter: return "Lobs bile where you're heading. Change direction out of the green ring.";
                case EnemyType.Gutworm: return "Dives, chases you underground, then erupts. Get out of the mark.";
                case EnemyType.HookThrower: return "Throws a meat hook down its line. Sidestep it, or shoot the chain.";
                case EnemyType.MawPriest: return "Its maw feeds on your shots. Circle round and hit its back.";
                case EnemyType.SlabBearer: return "Its slab stops shots and bashes you back. Flank it, or break the slab.";
                case EnemyType.RockHurler: return "Lobs a boulder where you're heading. Change direction out of the ring.";
                case EnemyType.Driller: return "Drills along a lane; the crack it leaves erupts. Cross the line, don't follow it.";
                case EnemyType.Geomancer: return "Sends a crack racing at you. It glows, then erupts: step off the line.";
                case EnemyType.GraveCaller: return "Cracks graves open round you; Shamblers climb out. Step out, then kill it.";
                case EnemyType.CinderPriest: return "Fires a magma bolt that leaves lava where it stops. Strafe, or parry it.";
                case EnemyType.Grunt: return "Shoots a three-shot fan. Weave between the shots.";
                case EnemyType.Swarmer: return "Runs at you in packs and bites. Don't get surrounded.";
                case EnemyType.Wisp: return "Soul flames that drift at you in threes. Thin them early.";
                case EnemyType.Acolyte: return "Raises a sickle over a pale cone. Step back out of it.";
                case EnemyType.BoundWraith: return "A pair joined by a tether that hurts. Kill both, or one comes back.";
                case EnemyType.Lamplighter: return "Gold lines show its volley: three lines, then a cross. Step off them.";
                case EnemyType.Mourner: return "Weeps a twin spiral, then rests. Push in while it rests.";
                case EnemyType.Sniper: return "One fast aimed shot. Watch its aim line, then move.";
                case EnemyType.SecurityGuard: return "Locks on, then fires tracers straight at you. Keep moving, rush it as it reloads.";
                case EnemyType.Rioter: return "Weaves at you in pairs, throwing punches. Don't get surrounded.";
                case EnemyType.Guard: return "Two swings, then a smash: step aside and hit it while its stick is stuck.";
                case EnemyType.RiotShield: return "Its shield stops shots and bashes you back. Go round it, or break it.";
                case EnemyType.GasGrenadier: return "Lobs tear gas at the ring. Walk out before it lands; the cloud hurts.";
                case EnemyType.Turnkey: return "Runs from you planting traps and cell doors. Chase it down while it works.";
                case EnemyType.TaserGuard: return "Charges, then fires a white bolt that stuns. Strafe or parry it.";
                case EnemyType.Brute: case EnemyType.Thug: case EnemyType.Gravedigger: return "A slow, heavy rusher. Back off and keep firing.";
                case EnemyType.Spinner: return "Sprays spirals in bursts. Wait out each burst.";
                case EnemyType.Lunger: case EnemyType.Shiv: return "Winds up, then leaps in a line. Sidestep it.";
                case EnemyType.ScytheWraith: return "Marks a long line, then reaps along it. Leave the line sideways.";
                case EnemyType.Mortar: return "Lobs bombs at where you stand. Move off the ring.";
                case EnemyType.Shielder: return "Five-shot fan behind a shield. Go round it: it turns slowly.";
                case EnemyType.Shade: return "Blinks near you and fires a ring. Watch the ring on the floor.";
            }
            return "";
        }
    }
}
