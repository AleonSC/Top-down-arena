using System;

namespace Arena
{
    /// The smart bot using the ground (Docs/BotAi.md steps 11-12): pits are danger (a fall takes it out of the fight),
    /// and a hurt bot takes cover from what it's fighting: behind a wall in the rooms (BotSees), or behind the Colossus's
    /// plates and pillars, which stop shots from both sides (Colossus.cs ColossusCoverStops). It still has to find a spot
    /// worth the walk: the cost is small, so it only wins where the danger map is otherwise even.
    public partial class Game
    {
        const float CoverHurt = 0.5f;   // below this share of its health a bot wants cover
        const float CoverCost = 0.35f;  // what being in the open costs it then

        /// A step into a pit (unless the bot floats over them); a bridge over one is ground (Bridges.cs), and so is a floor that moves
        /// while the bot rides it or steps on or off (Ferries.cs).
        float PitDanger(V2 p, float hitR)
        {
            float d = PitDangerIn(WalkPits, p, hitR);
            return d > 0f && ActiveFloors.Length > 0 && (botFerrying || RidingOn(Me.Pos) != null) && !StepHole(null, p, hitR * 0.5f) ? 0f : d;
        }

        static float PitDangerIn(Solid[] pits, V2 p, float hitR)
        {
            foreach (var s in pits)
                if (Layouts.Inside(s, p, hitR * 0.5f))
                    return 3f;
            return 0f;
        }

        /// Hurt: being in the open to the target costs a little, so it steps behind cover when there's some near.
        float CoverPlace(Player me, V2 p)
        {
            var e = botRoleTarget;
            if (e == null || me.Hp >= me.MaxHp * StyleCoverHurt || !(e.Def.IsBoss || e.Def.Heavy))
                return 0f;  // (from a boss or a heavy: in a crowd, a wall to hide behind is a corner to be caught in)
            var c = e.Type == EnemyType.Colossus ? e.Colossus : null;
            if (c != null && (c.Slabs.Count > 0 || c.Pillars.Count > 0))
                return ColCovered(c, e.Pos, p) ? 0f : CoverCost;
            if (RoomsOn && e.Pos.CloserThan(p, 700f))
                return BotSees(e.Pos, p) ? CoverCost : 0f;
            return 0f;
        }

        /// Is there a Colossus plate or pillar on the line from `from` to `p`?
        bool ColCovered(ColossusState c, V2 from, V2 p)
        {
            float d = from.DistanceTo(p);
            for (float t = 30f; t < d - 10f; t += 15f)
            {
                V2 q = from + (p - from) * (t / d);
                foreach (var s in c.Slabs)
                    if (InSlab(s, q, 4f))
                        return true;
                foreach (var pl in c.Pillars)
                    if (q.CloserThan(pl.Pos, PillarR))
                        return true;
            }
            return false;
        }

        /// Weapons whose hits shove enemies back (a shove into a pit kills a regular enemy: Pits.cs PitEnemy).
        static bool Shoves(WeaponId w) => w == WeaponId.Scattergun || w == WeaponId.AirCannon || w == WeaponId.BoStaff || w == WeaponId.SanguineOrb || w == WeaponId.LeechTendrils || w == WeaponId.SpiritFan
            || w == WeaponId.WindClash || w == WeaponId.GaleGun || w == WeaponId.Quarterstaff || w == WeaponId.IronFist || w == WeaponId.Warhammer
            || w == WeaponId.StormHammer || w == WeaponId.Greatsword;

        /// With a weapon that shoves and a pit near what it's fighting (not a boss, which hovers on), the bot would rather
        /// stand on the far side of the enemy from the pit, so its hits drive the enemy in.
        float ShovePlace(Player me, V2 p) => ShovePlaceIn(ActivePits, me, botRoleTarget, p);

        static float ShovePlaceIn(Solid[] pits, Player me, Enemy e, V2 p)
        {
            if (e == null || e.Def.IsBoss || e.Def.Heavy || !Shoves(me.Weapon.Id) || pits.Length == 0)
                return 0f;
            V2 pit = V2.Zero;
            float best = 260f;
            foreach (var s in pits)
            {
                V2 c = s.Pos;  // (a Solid is centred on Pos)
                float d = c.DistanceTo(e.Pos);
                if (d < best) { best = d; pit = c; }
            }
            if (best >= 260f)
                return 0f;
            float off = Math.Abs(MathX.WrapPi((e.Pos - p).Angle - (pit - e.Pos).Angle));
            return 0.3f * off / MathX.Pi;  // lined up behind it toward the pit costs nothing
        }

        /// Tests.
        public static float BotShovePlace(Solid[] pits, Player me, Enemy target, V2 p) => ShovePlaceIn(pits, me, target, p);
        public float BotCoverPlace(Player me, Enemy target, V2 p) { botRoleTarget = target; return CoverPlace(me, p); }
        public static float BotPitDanger(Solid[] pits, V2 p, float hitR) => PitDangerIn(pits, p, hitR);
    }
}
