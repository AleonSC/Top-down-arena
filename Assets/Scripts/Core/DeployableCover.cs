using System;
using System.Collections.Generic;

namespace Arena
{
    /// Deployable Cover, the Tank Soldier's 4th choice (`AbilityId.DeployableCover`, `AbilityDef.Fourth`: the lobby's 4th ability key; "Rampart",
    /// Docs/CoverRework.md). Two charges. The cast: fist to the floor, and a curved row of CoverPlates steel plates bursts up CoverAhead px ahead of
    /// you, from the middle out (`CoverWhen`), each hitting whoever stands there or between it and where it came from and throwing them out past it.
    /// Pressed again within CoverReach of a row with marches left (`CoverToMarch`), that row sinks and bursts up CoverStep px further on, CoverMarches
    /// times in all, for nothing.
    ///   The row is one `ZoneKind.Cover` zone: Pos its middle, Aim the way it faces, Bones each plate's health (255 whole, 0 gone), BoltsLeft the
    ///     marches it has left, Marched its own age when it last set off (all replicated); BoneHp and BoneMax the host's numbers.
    ///   Each plate by itself: `CoverStands` says whether plate i is up and where. Enemy bullets that touch one stop there and wear it (CoverStops, from
    ///     the enemy-bullet loop in Combat.cs); enemies can't walk through it (KeepOffCovers), and a boss or
    ///     a Heavy that comes up against one rings it and rocks back, once a touch (CoverTouched);
    ///     a charge, a lunge or a dash ends at one as it does at a wall (CoverStopsCharge, asked by each: Warden.cs, Colossus.cs, Duelist.cs, Devourer.cs,
    ///     Reapers.cs); your team's shots and bodies pass.
    ///   A plate that would come up in a wall, a crate or a pit, or behind a wall, doesn't (`CoverFits`): the row is shorter, and a march drops the
    ///     plates it takes into one. With no room for any, the key does nothing and nothing is spent.
    ///   At most CoverMax rows a player: one more folds away the oldest; all of them fold when the fight ends.
    /// Mastered: CoverHpMastered a plate and CoverCdMastered of the cooldown. Its Rare card Reinforced Plating adds Stats.CoverHpMult and CoverExtra (one
    /// more row). Effects: FxKind.CoverRise (a row setting off), CoverToss (somebody thrown), CoverHit (a shot, or somebody heavy, ringing off a plate), CoverBreak (one bursting apart), CoverFold
    /// (plates sinking away). The look: Game/Views/Models/RampartMoves.cs, Game/DeployableCoverLook.cs.
    public partial class Game
    {
        /// Its entry (SoldierAbilities, Soldier.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef DeployableCoverDef() => new AbilityDef
        {
            Id = AbilityId.DeployableCover, Kit = Kit.Soldier, Role = Role.Tank, Choice = AbilityDef.Fourth, ExtraCharges = 1,  // the lobby's 4th choice (DeployableCover.cs)
            Name = "Deployable Cover", Cooldown = CoverCooldown, Desc = "Punch the floor: a row of steel plates bursts up, throws enemies and stops their bullets. Press again to march it on, twice.",
            Capstone = "Each plate takes 180 damage, and each charge comes back 25% sooner.",
            Bot = b => b.Danger || b.NearEnemies >= 3,
        };

        /// Its upgrade card (SoldierCards, Soldier.cs).
        static UpgradeDef DeployableCoverCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.DeployableCover, MaxStacks = 2, Name = "Reinforced Plating", Desc = "Deployable Cover's plates take 40% more damage, and one more row can stand at once",
            Apply = s => { s.CoverHpMult += 0.4f; s.CoverExtra += 1; } };

        public const float CoverCooldown = 12f, CoverCdMastered = 0.75f;
        public const float CoverHp = 120f, CoverHpMastered = 180f;   // a plate's
        public const int CoverPlates = 7, CoverMarches = 2, CoverMax = 2;
        public const float CoverAhead = 92f, CoverStep = 84f;        // the row's middle from you, and how far a march takes it
        public const float CoverGap = 44f, CoverBend = 0.0016f;      // plate to plate, and how the row curves back round you
        public const float CoverHalf = 22f, CoverThick = 5f;         // half a plate's width, and half its thickness
        public const float CoverWind = 0.15f, CoverLag = 0.05f;      // s from the press to the middle plate, and from one plate to the next out
        public const float CoverSolid = 0.06f, CoverSink = 0.05f;    // s after it bursts up that it stops things; a marching plate sinks this long before
        public const float CoverAgain = 0.45f;                       // s between presses (one sooner waits)
        public const float CoverReach = 200f;                        // you march a row whose nearest plate is this near
        public const float CoverDamage = 40f, CoverAir = 0.62f, CoverThrow = 78f;  // thrown to this far past the plate
        public const float CoverHitAhead = 46f;                      // it catches whoever is this far ahead of it, and CoverStep behind
        public const float CoverBump = 40f;                          // the push a boss or a Heavy walking into a plate rocks back from (RockBack.cs)
        public const float CoverCrash = 90f;                         // ... and one charging into it
        public const float CoverLife = 3600f, CoverRiseFx = 1.3f, CoverTossFx = 0.5f;  // (an hour: as good as for good, and still fine enough to time a march by)
        const float CoverSlack = 0.15f;                              // the host takes a press this much sooner (it may have bunched up on the way)

        // --- The row ---------------------------------------------------------------------------------------------------------

        /// Seconds since this row was cast.
        public static float CoverAge(Zone z) => z.Duration - z.T;

        /// How long after the row sets off plate i comes up: the middle one first.
        public static float CoverWhen(int i) => CoverWind + CoverLag * Math.Abs(i - CoverPlates / 2);

        /// How long ago (s) plate i came up where the row is now; below 0: it hasn't yet.
        public static float CoverUpFor(Zone z, int i) => CoverAge(z) - z.Marched - CoverWhen(i);

        /// Has the row marched yet (so its plates leave somewhere)?
        public static bool CoverMoved(Zone z) => z.BoltsLeft < CoverMarches;

        /// Where the row's middle was before its last march.
        public static V2 CoverWas(Zone z) => z.Pos - V2.FromAngle(z.Aim) * CoverStep;

        /// Plate i's place in a row with its middle `at` facing `aim`, and the way the plate itself faces.
        public static V2 CoverPlate(V2 at, float aim, int i, out float face)
        {
            float y = (i - CoverPlates / 2) * CoverGap;
            V2 f = V2.FromAngle(aim);
            face = aim + 2f * CoverBend * y;
            return at - f * (CoverBend * y * y) + CoverAcross(f) * y;
        }

        /// Plate i's health left, 0-1 (0: broken, or never came up).
        public static float CoverFrac(Zone z, int i) => z.Bones == null || i >= z.Bones.Length ? 0f : z.Bones[i] / 255f;

        /// Is plate i up and stopping things, and where? (In the middle of a march: still where it was, or nowhere.)
        public static bool CoverStands(Zone z, int i, out V2 at, out float face)
        {
            float up = CoverUpFor(z, i);
            bool old = up < -CoverSink;
            at = CoverPlate(old ? CoverWas(z) : z.Pos, z.Aim, i, out face);
            return z.T > 0f && CoverFrac(z, i) > 0f && (old ? CoverMoved(z) : up >= CoverSolid);
        }

        /// Along a plate that faces `f`: toward greater angles.
        static V2 CoverAcross(V2 f) => new V2(-f.Y, f.X);

        /// A world point in the frame of a plate at `at` facing `face`: x out along it, y across.
        static V2 CoverLocal(V2 at, float face, V2 pos)
        {
            V2 d = pos - at, f = V2.FromAngle(face);
            return new V2(d.Dot(f), d.Dot(CoverAcross(f)));
        }

        /// Does a circle touch a plate at `at` facing `face`?
        public static bool CoverTouches(V2 at, float face, V2 pos, float radius)
        {
            if (pos.FartherThan(at, CoverHalf + CoverThick + radius))
                return false;
            V2 l = CoverLocal(at, face, pos);
            float dx = Math.Max(0f, Math.Abs(l.X) - CoverThick), dy = Math.Max(0f, Math.Abs(l.Y) - CoverHalf);
            return dx * dx + dy * dy <= radius * radius;
        }

        /// This player's rows, oldest first.
        public List<Zone> CoversOf(int owner)
        {
            var list = new List<Zone>();
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.Cover && z.Owner == owner && z.T > 0f)
                    list.Add(z);
            list.Sort((a, b) => a.Id.CompareTo(b.Id));
            return list;
        }

        /// How many rows this player can have standing: CoverMax, plus one per Reinforced Plating.
        public static int CoverCap(Player p) => CoverMax + p.Stats.CoverExtra;

        // --- Where there's room ----------------------------------------------------------------------------------------------

        /// Can a plate come up at `at` facing `face`, its crack running there from `from`? Not off the floor, in a wall, a crate or a pit, or behind a wall.
        bool CoverFits(V2 from, V2 at, float face)
        {
            V2 side = CoverAcross(V2.FromAngle(face));
            for (int k = -1; k <= 1; k++)
            {
                V2 q = at + side * (k * (CoverHalf - 4f));
                if (ClampToArena(q, CoverThick).FartherThan(q, 0.5f) || NearSolid(q, CoverThick) || PitAt(q) >= 0 || LowWallAt(q, CoverThick) >= 0)
                    return false;
                foreach (var pr in Props.Values)
                    if (Solid(pr) && pr.Hp > 0f && PropCovers(pr, q, CoverThick))
                        return false;
            }
            return !WallBetween(ActiveLayout, ShiftWallsNow, from, at);
        }

        /// The plates (a bit each) a cast from `from` facing `aim` has room for.
        public int CoverRoom(V2 from, float aim)
        {
            int room = 0;
            V2 mid = from + V2.FromAngle(aim) * CoverAhead;
            for (int i = 0; i < CoverPlates; i++)
            {
                V2 at = CoverPlate(mid, aim, i, out float face);
                if (CoverFits(from, at, face))
                    room |= 1 << i;
            }
            return room;
        }

        /// ...and those of this row that its next march has room for.
        public int CoverNextRoom(Zone z)
        {
            int room = 0;
            V2 next = z.Pos + V2.FromAngle(z.Aim) * CoverStep;
            for (int i = 0; i < CoverPlates; i++)
            {
                if (CoverFrac(z, i) <= 0f)
                    continue;
                V2 from = CoverPlate(z.Pos, z.Aim, i, out _), at = CoverPlate(next, z.Aim, i, out float face);
                if (CoverFits(from, at, face))
                    room |= 1 << i;
            }
            return room;
        }

        /// The row the key would march on: the nearest of yours in reach that has a march left and somewhere to go (null: none, so the key casts a new one).
        public Zone CoverToMarch(Player p)
        {
            Zone best = null;
            float near = CoverReach;
            foreach (var z in Zones.Values)
            {
                if (z.Kind != ZoneKind.Cover || z.Owner != p.Id || z.T <= 0f || z.BoltsLeft <= 0)
                    continue;
                for (int i = 0; i < CoverPlates; i++)
                {
                    float d = CoverFrac(z, i) <= 0f ? near : CoverPlate(z.Pos, z.Aim, i, out _).DistanceTo(p.Pos);
                    if (d < near && (best == z || CoverNextRoom(z) != 0))
                    {
                        near = d;
                        best = z;
                    }
                }
            }
            return best;
        }

        // --- Your own machine ------------------------------------------------------------------------------------------------

        float coverWait;  // s until the key is heard again
        bool coverNext;   // pressed meanwhile

        void ResetCoverLocal()
        {
            coverWait = 0f; coverNext = false;
        }

        /// The key, for a slot with Deployable Cover: a press too soon after the last waits its turn.
        void LocalCoverKey(Player me, int slot, ref bool pressed, float dt)
        {
            if (me.Slots[slot].Id != AbilityId.DeployableCover)
                return;
            coverWait = Math.Max(0f, coverWait - dt);
            coverNext = (coverNext || pressed) && !me.Downed;
            pressed = coverNext && coverWait <= 0f;
            if (pressed)
                coverNext = false;
        }

        /// It goes: a march says so by a cast-from on its target, the row's own middle; a cast's target is where the new row's middle comes up.
        V2 LocalCover(Player me, ref V2 castFrom)
        {
            coverWait = CoverAgain;
            var z = CoverToMarch(me);
            if (z != null)
                return castFrom = z.Pos;
            return me.Pos + V2.FromAngle(me.Aim) * CoverAhead;
        }

        // --- Host ------------------------------------------------------------------------------------------------------------

        /// Pressed for a march (host): the row goes on; one that's gone meanwhile costs nothing. False: not that, so an ordinary cast.
        bool CoverPressed(Player p, int slot, V2 target)
        {
            if (p.Slots[slot].Id != AbilityId.DeployableCover || !StepFrom.HasValue || StepFrom.Value.FartherThan(target, 0.01f))
                return false;
            foreach (var z in CoversOf(p.Id))
                if (z.BoltsLeft > 0 && z.Pos.CloserThan(target, 1f) && CoverAge(z) - z.Marched >= CoverAgain - CoverSlack)
                {
                    p.Run.AbilitiesUsed++;
                    MarchCover(z);
                    break;
                }
            return true;
        }

        /// The cast: a new row ahead of `p`, toward `target`.
        void CastCover(Player p, V2 target, bool cap)
        {
            float aim = target.CloserThan(p.Pos, 1f) ? p.Aim : (target - p.Pos).Angle;
            int room = CoverRoom(p.Pos, aim);
            if (room == 0)
                return;
            var mine = CoversOf(p.Id);
            for (int i = 0; i <= mine.Count - CoverCap(p); i++)
                FoldCover(mine[i]);
            var z = AddZone(ZoneKind.Cover, p, p.Pos + V2.FromAngle(aim) * CoverAhead, CoverPlates * CoverGap * 0.5f, CoverLife);
            z.Aim = aim;
            z.BlockHp = 0f;  // (its plates stop shots one by one: CoverStops)
            z.BoltsLeft = CoverMarches;
            z.BoneMax = (cap ? CoverHpMastered : CoverHp) * p.Stats.CoverHpMult;
            z.BoneHp = new float[CoverPlates];
            z.Bones = new byte[CoverPlates];
            for (int i = 0; i < CoverPlates; i++)
                if ((room & 1 << i) != 0)
                    SetCoverHp(z, i, z.BoneMax);
            CoverSetsOff(z);
        }

        /// The row sinks and comes up again a step further on, less the plates there's no room for.
        void MarchCover(Zone z)
        {
            int room = CoverNextRoom(z);
            if (room == 0)
                return;
            SinkPlates(z, ~room);
            z.Pos += V2.FromAngle(z.Aim) * CoverStep;
            z.BoltsLeft--;
            z.Marched = CoverAge(z);
            CoverSetsOff(z);
        }

        void CoverSetsOff(Zone z)
        {
            int march = CoverMarches - z.BoltsLeft;
            z.Side = 0;  // (the plates that have come up)
            z.Slammed = new HashSet<int>();
            int up = 0;
            for (int i = 0; i < CoverPlates; i++)
                up |= z.Bones[i] > 0 ? 1 << i : 0;
            BroadcastFx(FxKind.CoverRise, z.Pos, z.Pos + V2.FromAngle(z.Aim), z.Def.Color, (z.Owner * 4 + march) * 128 + up, CoverRiseFx, march == 0 ? Sfx.CoverDeploy : Sfx.CoverMarch);
        }

        /// A FxKind.CoverRise's: whose row, its marches so far, and the plates that come up (a bit each).
        public static int CoverRiseOwner(Effect fx) => (int)fx.Radius >> 9;
        public static int CoverRiseMarch(Effect fx) => (int)fx.Radius >> 7 & 3;
        public static int CoverRisePlates(Effect fx) => (int)fx.Radius & 127;

        static void SetCoverHp(Zone z, int i, float hp)
        {
            z.BoneHp[i] = Math.Max(0f, hp);
            z.Bones[i] = (byte)(hp <= 0f ? 0 : Math.Max(1, (int)Math.Round(255f * Math.Min(1f, hp / z.BoneMax))));
        }

        /// The plates in `which` (a bit each) sink away for good (FxKind.CoverFold: Pos and Pos2 the row's, Radius which).
        void SinkPlates(Zone z, int which)
        {
            int gone = 0;
            for (int i = 0; i < CoverPlates; i++)
                if ((which & 1 << i) != 0 && z.Bones[i] > 0)
                {
                    gone |= 1 << i;
                    SetCoverHp(z, i, 0f);
                }
            if (gone != 0)
                BroadcastFx(FxKind.CoverFold, z.Pos, z.Pos + V2.FromAngle(z.Aim), z.Def.Color, gone, 0.45f, Sfx.None);  // (its sound plays on each screen)
            CoverEmpty(z);
        }

        /// With no plate left the row is gone, at the end of this tick.
        static void CoverEmpty(Zone z)
        {
            if (!Array.Exists(z.Bones, b => b > 0))
                z.T = 0f;
        }

        void FoldCover(Zone z)
        {
            if (z.T > 0f)
                SinkPlates(z, ~0);
        }

        /// Host, as the wave is cleared: every row folds away.
        void FoldAllCovers()
        {
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.Cover)
                    FoldCover(z);
        }

        /// Host, every tick, for each row (TickZones): its plates coming up; it folds away when the fight ends.
        void TickCover(Zone z)
        {
            if (!Battle)
            {
                FoldCover(z);
                return;
            }
            for (int i = 0; i < CoverPlates; i++)
                if ((z.Side & 1 << i) == 0 && z.Bones[i] > 0 && CoverUpFor(z, i) >= 0f)
                {
                    z.Side |= 1 << i;
                    CoverBurst(z, i);
                }
        }

        /// Plate i comes up: whoever is there is hit and thrown out past it (each once a row), and another row's plate there makes way.
        void CoverBurst(Zone z, int i)
        {
            V2 at = CoverPlate(z.Pos, z.Aim, i, out float face), dir = V2.FromAngle(face);
            foreach (var o in Zones.Values)
                if (o != z && o.Kind == ZoneKind.Cover)
                    for (int k = 0; k < CoverPlates; k++)
                        if (CoverStands(o, k, out V2 there, out _) && there.CloserThan(at, CoverHalf))
                            SinkPlates(o, 1 << k);
            string was = CreditTo("shot");  // (an ability's damage: RunBreakdown.cs)
            foreach (var e in AllFoes(by: z.Owner))
            {
                V2 l = CoverLocal(at, face, e.Pos);
                if (z.Slammed.Contains(e.Id) || Math.Abs(l.Y) > CoverHalf + e.Radius || l.X > CoverHitAhead + e.Radius || l.X < -CoverStep - e.Radius)
                    continue;
                z.Slammed.Add(e.Id);
                HurtEnemy(e, CoverDamage * z.DmgMult, z.Owner);
                BroadcastFx(FxKind.CoverToss, e.Pos, new V2(z.Owner, 0f), z.Def.Color, face, CoverTossFx, Sfx.None);
                RockBack(e, dir * Math.Max(12f, CoverThrow - l.X));  // (only the ones too heavy to throw)
                e.CoverTouchAt = e.T;  // (that was its touch)
                if (e.Hp <= 0f || StaysDown(e))
                    continue;
                Launch(e, CoverAir, again: true);
                KnockEnemy(e, dir * Math.Max(12f, CoverThrow - l.X));
            }
            dmgSrc = was;
        }

        /// Host, from the enemy-bullet loop in Combat.cs: does a plate stop this shot? It wears the plate by what it would have hit for.
        bool CoverStops(Bullet b)
        {
            foreach (var z in Zones.Values)
            {
                if (z.Kind != ZoneKind.Cover || b.Pos.FartherThan(z.Pos, z.Radius + CoverStep + CoverHalf + b.Radius))
                    continue;
                for (int i = 0; i < CoverPlates; i++)
                {
                    if (!CoverStands(z, i, out V2 at, out float face) || !CoverTouches(at, face, b.Pos, b.Radius))
                        continue;
                    SetCoverHp(z, i, z.BoneHp[i] - b.Dmg * EnemyDamageScale(Math.Max(1, Wave)));
                    BroadcastFx(FxKind.CoverHit, b.Pos, new V2(z.Id, i), z.Def.Color, b.Radius, 0.3f, Sfx.None);
                    if (z.Bones[i] == 0)
                    {
                        BroadcastFx(FxKind.CoverBreak, at, at + V2.FromAngle(face), z.Def.Color, z.Id * 8 + i, 1.2f, Sfx.None);  // (its crash plays on each screen)
                        CoverEmpty(z);
                    }
                    return true;
                }
            }
            return false;
        }

        /// Host, every tick: enemies can't walk through the plates (one thrown over them flies on).
        void KeepOffCovers()
        {
            foreach (var z in Zones.Values)
            {
                if (z.Kind != ZoneKind.Cover)
                    continue;
                for (int i = 0; i < CoverPlates; i++)
                {
                    if (!CoverStands(z, i, out V2 at, out float face))
                        continue;
                    foreach (var e in Enemies.Values)
                        if (!Airborne(e) && Targetable(e) && CoverTouches(at, face, e.Pos, e.Radius))
                        {
                            if (Heavy(e) && !OffTheFloor(e) && NewTouch(e, ref e.CoverTouchAt))
                                CoverTouched(z, e, CoverBump);
                            PushOffPlate(e, at, face);
                        }
                }
            }
        }

        /// Somebody too heavy to throw has walked into the row: the plate nearest them rings, and they rock back off it (from a push of `bump`).
        void CoverTouched(Zone z, Enemy e, float bump)
        {
            int on = -1;
            float near = float.MaxValue;
            V2 hit = z.Pos;
            for (int i = 0; i < CoverPlates; i++)
            {
                if (!CoverStands(z, i, out V2 at, out float face))
                    continue;
                V2 by = at + CoverAcross(V2.FromAngle(face)) * Math.Max(-CoverHalf, Math.Min(CoverHalf, CoverLocal(at, face, e.Pos).Y));  // (where on it is nearest)
                float d = by.DistanceTo(e.Pos);
                if (d < near)
                {
                    near = d; on = i; hit = by;
                }
            }
            if (on < 0)
                return;
            BroadcastFx(FxKind.CoverHit, hit, new V2(z.Id, on), z.Def.Color, 14f, 0.3f, Sfx.Clang);
            RockFrom(e, hit, bump);
        }

        /// Host, for a charge, a lunge or a dash about to take `e` to `next`: do a row's plates stop it on the way? Then `e` is brought up against them,
        /// the plate rings, and the charge is over, as at a wall. (KeepOffCovers only eases a boss off a plate: a charge would be through it first.)
        bool CoverStopsCharge(Enemy e, V2 next)
        {
            foreach (var z in Zones.Values)
            {
                if (z.Kind != ZoneKind.Cover || OffTheFloor(e) || !CoverBars(z, e.Pos, next, e.Radius))
                    continue;
                float clear = 0f, hit = 1f;
                for (int k = 0; k < 6; k++)  // (how far it gets, to a pixel)
                {
                    float mid = (clear + hit) * 0.5f;
                    if (CoverBars(z, e.Pos, V2.Lerp(e.Pos, next, mid), e.Radius))
                        hit = mid;
                    else
                        clear = mid;
                }
                e.Pos = ClampToArena(V2.Lerp(e.Pos, next, clear), e.Radius);
                e.CoverTouchAt = e.T;
                CoverTouched(z, e, CoverCrash);
                return true;
            }
            return false;
        }

        /// Would going from `from` to `to` run a body this big into one of the row's plates? (Not one it's leaving, or sliding along.)
        static bool CoverBars(Zone z, V2 from, V2 to, float radius)
        {
            for (int i = 0; i < CoverPlates; i++)
            {
                if (!CoverStands(z, i, out V2 at, out float face) || !CoverTouches(at, face, to, radius))
                    continue;
                V2 l = CoverLocal(at, face, from), f = V2.FromAngle(face);
                V2 near = at + f * Math.Max(-CoverThick, Math.Min(CoverThick, l.X)) + CoverAcross(f) * Math.Max(-CoverHalf, Math.Min(CoverHalf, l.Y));
                if ((near - from).Dot(to - from) > 0f)
                    return true;
            }
            return false;
        }

        /// The nearest spot clear of the plate; a heavy or a boss it came up under is eased there.
        void PushOffPlate(Enemy e, V2 at, float face)
        {
            V2 l = CoverLocal(at, face, e.Pos);
            float r = e.Radius, cx = Math.Max(-CoverThick, Math.Min(CoverThick, l.X)), cy = Math.Max(-CoverHalf, Math.Min(CoverHalf, l.Y));
            V2 off = new V2(l.X - cx, l.Y - cy);
            l = off.LengthSq > 0.0001f ? new V2(cx, cy) + off.Normalized() * (r + 0.5f) : new V2((l.X < 0f ? -1f : 1f) * (CoverThick + r + 0.5f), l.Y);
            V2 f = V2.FromAngle(face), to = at + f * l.X + CoverAcross(f) * l.Y;
            e.Pos = ClampToArena(StaysDown(e) ? e.Pos + (to - e.Pos).LimitLength(5f) : to, e.Radius);
            e.KnockLeft = V2.Zero;
        }
    }
}
