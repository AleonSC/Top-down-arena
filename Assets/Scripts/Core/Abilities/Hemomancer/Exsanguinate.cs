using System;
using System.Collections.Generic;

namespace Arena
{
    /// Exsanguinate (Tank Hemomancer, Choice 2), the Gallows (Docs/ExsanguinateRework.md).
    /// Pay 10% of your max health: limbs of blood burst out of your back (ExsOut) and seize every enemy within DrainRadius. They heave everyone up by
    /// the ankles (ExsHeave to ExsUp) and hang them over your head, where they go as you go; wring them out on you (ExsDrain): 20 from each into you
    /// (Deep Veins: more, and farther); then slam them down round you (ExsDrop to ExsLand), evenly spread, each on about the side it came from.
    /// They are stunned (`Enemy.GraspT`) from the cast until ExsDown s after the slam, and count as in the air while they're up (Launch.cs): out of reach of
    /// pits and floors, +25% from every player's hits, the drain itself not included. What can't be lifted (Heavy, bosses, whatever never moves, or somebody
    /// else has hold of: Skewerable) stays where it is and is drained all the same. If you go down, all are let go.
    /// Mastered: what it drains is slowed 50% for 2 s.
    ///
    /// Host: the hold lives on the enemy (`ReelBy`, `ReelT`, `ReelFrom`, ...), ticked by TickReels from TickHemomancers. Every screen works out the same way
    /// where each one hangs (ExsAt) from FxKind.Exsanguinate (Game/ExsanguinateLook.cs):
    ///   cast: Pos = the caster, Pos2 = (-1, caster's id), Radius = the reach, Dur = ExsShow;
    ///   limb, one per enemy seized: Pos = where it stood, Pos2 = (its id, caster's id), Radius = its place round you (ExsPlace), 0 if it can't be lifted, Dur = ExsShow.
    public partial class Game
    {
        /// Its entry (HemomancerAbilities, Hemomancer.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef ExsanguinateDef() => new AbilityDef
        {
            Id = AbilityId.Exsanguinate, Kit = Kit.Hemomancer, Role = Role.Tank, Choice = 2,
            Name = "Exsanguinate", Cooldown = 8f, HealthCost = 0.1f, Desc = "String up every nearby enemy over your head, wring them out into you, then slam them down round you.",
            Capstone = "Also slows the enemies it drains by 50% for 2 s.",
            Bot = b => b.HaveTarget && b.TargetD < 220f && b.Me.Hp > b.Me.MaxHp * 0.35f,
        };

        /// Its upgrade card (HemomancerCards, Hemomancer.cs).
        static UpgradeDef ExsanguinateCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Exsanguinate, MaxStacks = 2, Name = "Deep Veins", Desc = "Exsanguinate reaches 30% farther and drains 50% more",
            Apply = s => { s.DrainRadiusMult += 0.3f; s.DrainMult += 0.5f; } };

        const float DrainRadius = 220f, DrainAmount = 20f;
        // Seconds from the cast: the limbs burst out, heave, have everyone up, wring them out, drop them, slam them down; and the last of the blood is gone.
        public const float ExsOut = 0.3f, ExsHeave = 0.48f, ExsUp = 0.78f, ExsDrain = 0.9f, ExsDrop = 1.2f, ExsLand = 1.29f, ExsShow = 2f;
        public const float ExsDown = 0.45f;  // s they lie there stunned after the slam
        public const float ExsHigh = 112f;   // px off the floor they hang, by the ankles
        const float ExsHangNear = 80f, ExsHangPast = 42f;  // px from you they hang: at least, and past where they come down
        const float ReelHold = 0.25f;  // the stun each tick tops up while it's held

        /// An enemy's place round the caster, in one number: how far off it comes down (whole px), and which way (the rest: a share of a turn).
        static float ExsPlace(float far, float angle)
        {
            float turn = angle / MathX.Tau;
            return (float)Math.Ceiling(far) + Math.Min(0.998f, turn - (float)Math.Floor(turn));
        }

        /// Which way a place (ExsPlace) is from the caster.
        public static V2 ExsWay(float place) => V2.FromAngle((place - (float)Math.Floor(place)) * MathX.Tau);

        /// Where an enemy of radius `r` seized at `from` is, `t` s from the cast, its caster at `you`; `z`: how high.
        public V2 ExsAt(V2 you, V2 from, float r, float place, float t, out float z)
        {
            z = 0f;
            if (t <= ExsHeave)
                return from;
            V2 way = ExsWay(place);
            float far = (float)Math.Floor(place);
            V2 hang = ClampToArena(you + way * Math.Max(ExsHangNear, far + ExsHangPast), r);
            if (t < ExsDrop)
            {
                float u = Math.Min(1f, (t - ExsHeave) / (ExsUp - ExsHeave));
                z = ExsHigh * (1f - (1f - u) * (1f - u)) + 34f * (float)Math.Sin(Math.PI * u);
                return V2.Lerp(from, hang, u * u * (3f - 2f * u));
            }
            float fall = Math.Min(1f, (t - ExsDrop) / (ExsLand - ExsDrop));
            z = ExsHigh * (1f - fall * fall);
            V2 down = ClampToArena(you + way * far, r);
            return V2.Lerp(hang, LayoutOn ? PushOutOfSolids(down, r * 0.8f) : down, fall);
        }

        readonly List<Enemy> exsUp = new List<Enemy>();  // (scratch)
        readonly List<Player> exsSlams = new List<Player>(), exsWrings = new List<Player>();

        void CastExsanguinate(Player p, bool cap, Rgba blood)
        {
            var s = p.Stats;
            float r = DrainRadius * s.DrainRadiusMult, drain = DrainAmount * s.DrainMult;
            exsUp.Clear();
            foreach (var e in Enemies.Values)
            {
                if (!Targetable(e) || e.ReelBy != 0 || e.Pos.DistanceTo(p.Pos) > r + e.Radius)
                    continue;
                bool lifts = Skewerable(e);
                e.ReelBy = p.Id;
                e.ReelT = 0f;
                e.ReelFrom = e.Pos;
                e.ReelHeal = drain;
                e.ReelDmg = drain * s.DmgMult;
                e.ReelCap = cap;
                e.ReelDrained = false;
                e.ReelPlace = 0f;
                if (!Heavy(e))
                    e.GraspT = Math.Max(e.GraspT, ReelHold);
                if (lifts)
                    exsUp.Add(e);
                else
                    BroadcastFx(FxKind.Exsanguinate, e.Pos, new V2(e.Id, p.Id), blood, 0f, ExsShow, Sfx.None);
            }
            ExsPlaces(p);
            foreach (var e in exsUp)
                BroadcastFx(FxKind.Exsanguinate, e.Pos, new V2(e.Id, p.Id), blood, e.ReelPlace, ExsShow, Sfx.None);
            BroadcastFx(FxKind.Exsanguinate, p.Pos, new V2(-1f, p.Id), blood, r, ExsShow, Sfx.ExsanguinateLash);  // the limbs burst out
        }

        /// Everyone it lifts gets a place round `p`: evenly spread, as near as can be to the side each is on, touching `p` unless they're too many for that.
        void ExsPlaces(Player p)
        {
            int n = exsUp.Count;
            if (n == 0)
                return;
            Func<Enemy, float> side = e => e.Pos.DistanceTo(p.Pos) < 1f ? p.Aim : (e.Pos - p.Pos).Angle;
            float first = side(exsUp[0]), round = 0f, off = 0f;
            exsUp.Sort((a, b) =>
            {
                int by = MathX.WrapPi(side(a) - first).CompareTo(MathX.WrapPi(side(b) - first));
                return by != 0 ? by : a.Id.CompareTo(b.Id);
            });
            float from = side(exsUp[0]);
            for (int i = 0; i < n; i++)
            {
                round += 2f * exsUp[i].Radius + 4f;
                off += MathX.WrapPi(side(exsUp[i]) - from - i * MathX.Tau / n) / n;
            }
            for (int i = 0; i < n; i++)
                exsUp[i].ReelPlace = ExsPlace(Math.Max(exsUp[i].Radius + p.Def.BodyR + 5f, round / MathX.Tau), from + off + i * MathX.Tau / n);
        }

        /// Host, every tick: carry whoever is held, drain them as they're wrung out, and slam them down.
        void TickReels(float dt)
        {
            exsWrings.Clear();
            exsSlams.Clear();
            foreach (var e in Enemies.Values)
            {
                if (e.ReelBy == 0)
                    continue;
                Player p;
                bool lifts = e.ReelPlace > 0f, there = Players.TryGetValue(e.ReelBy, out p) && !p.Downed;
                if (e.Hp <= 0f || !there)
                {
                    if (e.Hp > 0f && lifts)
                        ExsDropped(e);
                    e.ReelBy = 0;  // it died up there, or you went down: the limb lets go
                    continue;
                }
                e.ReelT += dt;
                if (!Heavy(e))
                    e.GraspT = Math.Max(e.GraspT, ReelHold);
                if (e.ReelT >= ExsDrain && !e.ReelDrained)
                {
                    e.ReelDrained = true;
                    e.AirT = 0f;  // (the drain itself has no +25%)
                    HurtEnemy(e, e.ReelDmg, p.Id);
                    Heal(p, e.ReelHeal, p);
                    if (e.ReelCap && !e.Def.IsBoss)
                        Slow(e, 2f, 0.5f);
                    if (!exsWrings.Contains(p))
                        exsWrings.Add(p);
                }
                if (e.Hp <= 0f)
                {
                    e.ReelBy = 0;
                    continue;
                }
                if (lifts)
                {
                    float z;
                    e.Pos = ExsAt(p.Pos, e.ReelFrom, e.Radius, e.ReelPlace, e.ReelT, out z);
                    LeechHolds(e, z);  // (LeechTendrils.cs)
                }
                if (e.ReelT < ExsLand)
                    continue;
                e.ReelBy = 0;
                if (lifts)
                    e.GraspT = Math.Max(e.GraspT, ExsDown);
                RockBack(e, AwayFrom(p.Pos, e.Pos, V2.Zero) * RockHaul);  // (only the ones too heavy to lift: the limb tears loose)
                if (!exsSlams.Contains(p))
                    exsSlams.Add(p);
            }
            foreach (var p in exsWrings)
                BroadcastSound(Sfx.ExsanguinateDrain);
            foreach (var p in exsSlams)
                BroadcastSound(Sfx.ExsanguinateSlam);
        }

        /// Let go half way: it falls from where it is.
        void ExsDropped(Enemy e)
        {
            if (!Airborne(e))
                return;
            float z;
            ExsAt(e.Pos, e.ReelFrom, e.Radius, e.ReelPlace, e.ReelT, out z);
            e.AirT = e.AirMax = 0.2f;
            e.AirFrom = z;
            if (LayoutOn)
                e.Pos = PushOutOfSolids(e.Pos, e.Radius * 0.8f);
        }
    }
}
