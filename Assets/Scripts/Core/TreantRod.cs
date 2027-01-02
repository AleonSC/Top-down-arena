using System;
using System.Collections.Generic;

namespace Arena
{
    /// A move of the Treant Rod's: your Fire chain, then the Treant's own.
    public enum TreantMove : byte { None, RootLash, BrambleSweep, TreantsFist, TearLoose, PunchRight, PunchLeft, Plant }

    /// When each move does what, in seconds from its start: read by the rules below and by the look (Game/TreantRodLook.cs).
    public static class TreantMotion
    {
        public const float LashHit = 0.2f, LashNext = 0.5f, LashDur = 0.8f;
        public const float SweepFrom = 0.19f, SweepTo = 0.43f, SweepA0 = 1.25f, SweepA1 = -1.05f, SweepNext = 0.5f, SweepDur = 0.9f;
        public const float FistDrive = 0.42f, FistHit = 0.6f, FistNext = 0.9f, FistDur = 1.45f;
        public const float TearHit = 0.36f, TearDur = 0.9f, PunchHit = 0.2f, PunchDur = 0.5f;
        public const float LeapFrom = 0.16f, PlantHit = 0.5f, PlantDur = 1.1f;

        public static float Dur(TreantMove m)
        {
            switch (m)
            {
                case TreantMove.RootLash: return LashDur;
                case TreantMove.BrambleSweep: return SweepDur;
                case TreantMove.TreantsFist: return FistDur;
                case TreantMove.TearLoose: return TearDur;
                case TreantMove.Plant: return PlantDur;
                default: return PunchDur;
            }
        }

        /// How long its effect is drawn: past the move itself where it leaves the floor torn or roots standing.
        public static float FxDur(TreantMove m) => m == TreantMove.TearLoose ? 2.7f : m == TreantMove.Plant ? 2.35f : m == TreantMove.TreantsFist ? 1.85f : Dur(m);

        /// Where the sweeping root is at t, off your aim: from your right round to your left.
        public static float SweepAt(float t)
        {
            float u = MathX.Clamp01((t - SweepFrom) / (SweepTo - SweepFrom));
            return SweepA0 + (SweepA1 - SweepA0) * u * u * (3f - 2f * u);
        }
    }

    /// The Treant Rod (Healer Summoner; Docs/TreantRodRework.md; the look is Game/TreantRodLook.cs).
    ///   - Fire, a chain of three (the step in Player.Combo, as the Twin Blades'): Root Lash (a box down your aim), Bramble Sweep (the root dragged across everything
    ///     in front, shoving along its way), Treant's Fist (the Treant punches into the floor and its fist comes up at your cursor: launches). The first two mend the
    ///     allies they touch. TreantChainWindow without a press and the chain starts over.
    ///   - Alt, Uproot (WeaponAlt.Uproot): the Treant changes stance, each change a move. Planted, it tears itself loose and walks (Minion.Wind 1, sent with
    ///     every minion): it goes for the nearest enemy and punches, right then left; its body still blocks bullets, but the healing root and its seeds are gone.
    ///     Walking, it leaps to your cursor and plants itself: a ring that hurts and roots enemies and mends allies. UprootCd between changes.
    public partial class Game
    {
        /// Its entry (SummonerWeapons, Summoner.cs): its numbers, its place in the lobby and its text.
        static WeaponDef TreantRodDef() => new WeaponDef
        {
            Damage = 15f, FireInterval = 0.55f, Reach = 250f, CompanionCount = 1, BotRange = 210f,
            Id = WeaponId.TreantRod, Kit = Kit.Summoner, Role = Role.Healer, Choice = 1, Sound = Sfx.SwingRoot, Companion = MinionKind.Treant,
            BotAlt = TreantRodBotAlt,
            Range = TreantRodRange,
            Name = "Treant Rod",
            Desc = "Primary Fire: A chain of three: a root lash, a wide sweep, then your Treant's fist comes up at your cursor. Your Treant blocks bullets and heals along its root.\n\nAlternative Fire: Uproot, your Treant tears loose and fights on foot. Again: it leaps to your cursor and plants itself, rooting enemies and healing allies.",
            ExtraDesc = "Your Treant grows 30% bigger: blocks more, hits harder and reaches farther",
            AreaDesc = "the lash and the fist are 25% wider",
        };

        /// Its upgrade card (SummonerCards, Summoner.cs).
        static UpgradeDef TreantRodCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.TreantRod }, MaxStacks = 2, Name = "Deep Roots", Desc = "The Treant Rod's root reaches 20% farther, and its healing is 30% stronger",
            Apply = s => { s.RootReachMult += 0.2f; s.RootHealMult += 0.3f; } };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef TreantMinion() => new MinionDef { Name = "Treant", Radius = 20f, Sides = 6, Color = new Rgba(0.35f, 0.7f, 0.3f), Move = MinionMove.FollowOwner, Speed = 160f,
            Attack = MinionAttack.Slam, Interval = 1.2f, Damage = 15f, Range = 50f, BlockRadius = 28f, BlockCapacity = 260f };

        public const float VineMax = 360f, VineRegroup = 160f, VineWidth = 14f, VineHeal = 8f, VineDps = 6f, VineSlow = 0.5f;
        public const float SeedDamage = 3f, SeedInterval = 0.4f, SeedRange = 320f, SeedSpeed = 520f;
        public const float RootHalfWidth = 22f, RootHeal = 10f;  // the Treant Rod's root (TreantRod.cs)

        public const float TreantChainWindow = 0.7f, SweepReach = 176f, SweepShove = 34f, TreantFistRadius = 74f, TreantFistReach = 250f, TreantFistNear = 50f, TreantFistShove = 36f, TreantFistLaunch = 0.6f, TreantFistStun = 0.3f;
        public const int TreantSweepSteps = 8;
        /// Each step against the weapon's Damage (15): 15, 16, 40.
        public static readonly float[] TreantMult = { 1f, 16f / 15f, 40f / 15f };
        public const float UprootCd = 4f, PlantReach = 350f, PlantRadius = 110f, PlantDamage = 30f, PlantRootT = 1.5f, PlantHeal = 20f, PlantHealReach = 200f;
        public const float TearRadius = 60f, TearDamage = 12f, TearShove = 40f;
        public const float TreantPunchDamage = 22f, TreantPunchReach = 46f, TreantPunchRadius = 34f, TreantPunchShove = 40f, TreantPunchRest = 1f, TreantHunt = 320f;
        public static readonly Rgba TreantColor = new Rgba(0.35f, 0.77f, 0.42f);

        /// Out of the ground and on its feet.
        public static bool TreantWalks(Minion m) => m.Kind == MinionKind.Treant && m.Wind > 0f;
        public static int TreantStepId(int owner, TreantMove m) => owner * 16 + (int)m;

        static float TreantRodRange(Game g, Player p, WeaponDef w, int extra) =>
            MeleeReach(p, TwinBladesMotion.StepOf(p.Combo) == 1 ? SweepReach * p.Stats.RootReachMult : w.Reach + w.Grow * extra);

        /// Host: one press of Fire: the next step of the chain. Extra projectiles grow the Treant instead (TickCompanions), and its fist with it.
        void FireTreantRod(Player p, float aim, float dmg, int extra)
        {
            var w = p.Weapon;
            int last = TwinBladesMotion.StepOf(p.Combo), step = last >= 1 && last < 3 && p.ComboT > 0f ? last + 1 : 1;
            p.Combo = ((((p.Combo >> 3) + 1) & 31) << 3) | step;
            float next = step == 1 ? TreantMotion.LashNext : step == 2 ? TreantMotion.SweepNext : TreantMotion.FistNext;
            p.FireCd = next / FireRate(p);
            p.ComboT = next + TreantChainWindow;
            float hit = w.Damage * dmg * HomingCost(p) * TreantMult[step - 1], mend = RootHeal * p.Stats.RootHealMult;  // (Homing Rounds cost a little damage, and widen)
            V2 dir = V2.FromAngle(aim);
            switch (step)
            {
                case 1:
                {
                    float reach = w.Reach * p.Stats.RootReachMult;  // (Deep Roots: farther, mends more)
                    var s = TreantSwing(p, aim, reach, 0f, hit, TreantMotion.LashHit, TreantMove.RootLash);
                    s.HalfWidth = RootHalfWidth * AreaMult(p);
                    s.RootHeal = mend;
                    TreantStepFx(p, TreantMove.RootLash, p.Pos, p.Pos + dir * s.Reach, s.HalfWidth, Sfx.None);  // (the rustle is the shot's own sound)
                    break;
                }
                case 2:
                {
                    float reach = SweepReach * p.Stats.RootReachMult * (1f + (AreaMult(p) - 1f) * 0.5f), gap = (TreantMotion.SweepA0 - TreantMotion.SweepA1) / (TreantSweepSteps - 1);
                    int group = ++sweepCount;  // (each enemy is hit once, as the root gets to it)
                    for (int i = 0; i < TreantSweepSteps; i++)
                    {
                        float a = TreantMotion.SweepA0 - gap * i, t = TreantMotion.SweepFrom;
                        while (t < TreantMotion.SweepTo && TreantMotion.SweepAt(t) > a)
                            t += 0.004f;
                        var s = TreantSwing(p, aim + a, reach, gap * 1.15f * 180f / MathX.Pi, hit, t, TreantMove.BrambleSweep);
                        s.Sweep = group;
                        s.Knock = SweepShove;
                        if (i == TreantSweepSteps / 2)  // the allies in front are mended once, as it passes them
                        {
                            s.RootHeal = mend;
                            s.RootHealArc = TreantMotion.SweepA0;
                        }
                    }
                    TreantStepFx(p, TreantMove.BrambleSweep, p.Pos, p.Pos + dir * MeleeReach(p, reach), 0f, Sfx.SwingBramble);
                    break;
                }
                default:
                {
                    V2 to = p.AimAt - p.Pos;
                    float far = Math.Max(TreantFistNear, Math.Min(TreantFistReach, to.Length)), r = TreantFistRadius * AreaMult(p) * (1f + 0.15f * extra);
                    V2 at = ClampToArena(p.Pos + dir * far, 10f);
                    var s = TreantSwing(p, aim, far, 0f, hit, TreantMotion.FistHit, TreantMove.TreantsFist);
                    s.Circle = r;
                    s.CircleAt = at.DistanceTo(p.Pos);
                    s.Aim = s.CircleAt > 1f ? (at - p.Pos).Angle : aim;
                    s.FromSet = true;  // it comes up where it was called, wherever you've got to
                    s.From = p.Pos;
                    s.Knock = TreantFistShove;
                    s.Launch = TreantFistLaunch;
                    s.Stun = TreantFistStun;
                    s.StarStun = true;
                    s.Heavy = true;
                    s.Silent = false;
                    s.Sound = Sfx.TreantSmash;
                    TreantStepFx(p, TreantMove.TreantsFist, p.Pos, at, r, Sfx.SwingBramble);
                    break;
                }
            }
        }

        /// One hit of a step, `at` into it.
        Swing TreantSwing(Player p, float aim, float reach, float arcDeg, float dmg, float at, TreantMove m)
        {
            var s = NewSwing(p, aim, reach, arcDeg, dmg);
            s.Delay = at;
            s.Treant = (byte)m;
            s.NoFx = s.NoCut = s.Silent = true;  // (the step's own effect draws and sounds it)
            QueueSwing(s);
            return s;
        }

        /// The whole move, drawn from its age: Radius says whose and which, the colour's alpha its size (px / 200).
        void TreantStepFx(Player p, TreantMove m, V2 from, V2 to, float size, Sfx sound) =>
            BroadcastFx(FxKind.TreantStep, from, to, TreantColor.WithAlpha(Math.Min(1f, size / 200f)), TreantStepId(p.Id, m), TreantMotion.FxDur(m), sound);

        /// Host, from LandSwing: the sweep shoves along its way (to your left) and a little out, the fist out from its middle, the lash straight on.
        static V2 TreantKnockDir(Swing s, V2 from, V2 circleAt, V2 at, V2 dir)
        {
            switch ((TreantMove)s.Treant)
            {
                case TreantMove.BrambleSweep: return (V2.FromAngle(s.Aim - MathX.Pi / 2f) * 0.9f + dir * 0.42f).Normalized();
                case TreantMove.TreantsFist: return AwayFrom(at, circleAt, dir);
                default: return dir;
            }
        }

        // --- Uproot: your own game -------------------------------------------------------------------------------------------------

        float uprootLocalCd;

        // --- Uproot: host ------------------------------------------------------------------------------------------------------------

        /// What a Treant is in the middle of.
        class TreantAct
        {
            public int Treant, Owner;
            public TreantMove Move;
            public float T;
            public V2 From, To;
            public bool Hit;
        }

        readonly List<TreantAct> treantActs = new List<TreantAct>();

        Minion TreantOf(Player p)
        {
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.Treant && m.Companion)
                    return m;
            return null;
        }

        TreantAct TreantActOf(Minion m)
        {
            foreach (var a in treantActs)
                if (a.Treant == m.Id)
                    return a;
            return null;
        }

        void HostUproot(Player p, V2 target)
        {
            var m = TreantOf(p);
            if (m == null || hostClock < p.UprootReadyAt)
                return;
            var busy = TreantActOf(m);
            if (busy != null)
                treantActs.Remove(busy);  // (a punch is dropped)
            p.UprootReadyAt = hostClock + UprootCd;
            m.Returning = false;
            if (!TreantWalks(m))
            {
                m.Wind = 1f;
                m.SeedCd = TreantMotion.TearDur;  // (its first punch)
                m.BiteN = 0;
                BeginTreant(p, m, TreantMove.TearLoose, m.Pos, Sfx.TreantTear);
            }
            else
                BeginTreant(p, m, TreantMove.Plant, ClampToArena(p.Pos + (target - p.Pos).LimitLength(PlantReach), m.Def.Radius * m.Scale), Sfx.TreantRise);
        }

        void BeginTreant(Player p, Minion m, TreantMove move, V2 to, Sfx sound)
        {
            treantActs.Add(new TreantAct { Treant = m.Id, Owner = p.Id, Move = move, From = m.Pos, To = to });
            TreantStepFx(p, move, m.Pos, to, move == TreantMove.Plant ? PlantRadius : 0f, sound);
        }

        /// Host, every tick: what each Treant is doing.
        void TickTreants(float dt)
        {
            for (int i = treantActs.Count - 1; i >= 0; i--)
            {
                var a = treantActs[i];
                Minion m;
                Player p;
                if (!Minions.TryGetValue(a.Treant, out m) || !Players.TryGetValue(a.Owner, out p))
                {
                    treantActs.RemoveAt(i);
                    continue;
                }
                a.T += dt;
                float at = a.Move == TreantMove.TearLoose ? TreantMotion.TearHit : a.Move == TreantMove.Plant ? TreantMotion.PlantHit : TreantMotion.PunchHit;
                if (a.Move == TreantMove.Plant && !a.Hit)
                    m.Pos = a.From + (a.To - a.From) * MathX.Clamp01((a.T - TreantMotion.LeapFrom) / (TreantMotion.PlantHit - TreantMotion.LeapFrom));
                if (!a.Hit && a.T >= at)
                {
                    a.Hit = true;
                    if (a.Move == TreantMove.TearLoose)
                        TreantHurts(p, m.Pos, TearRadius * m.Scale, TearDamage, TearShove, m.Pos, Sfx.None);
                    else if (a.Move == TreantMove.Plant)
                        LandPlant(p, m, a.To);
                    else
                        TreantHurts(p, m.Pos + (a.To - m.Pos).Normalized() * (TreantPunchReach * m.Scale), TreantPunchRadius * m.Scale, TreantPunchDamage * m.Scale, TreantPunchShove, m.Pos, Sfx.TreantPunch);
                }
                if (a.T >= TreantMotion.Dur(a.Move))
                    treantActs.RemoveAt(i);
            }
        }

        /// A blow of the Treant's own, wide `r` round `at`, shoving away from `from`.
        int TreantHurts(Player p, V2 at, float r, float damage, float shove, V2 from, Sfx sound)
        {
            int n = 0;
            foreach (var e in FoesInCircle(at, r, by: p.Id))
            {
                WeaponHurt(e, damage * p.Stats.DmgMult, p.Id);
                if (shove > 0f)
                    PushFoeFrom(e, from, shove);
                BroadcastFx(FxKind.Spark, e.Pos, TreantColor, e.Radius + 10f, 0.25f, Sfx.None);
                n++;
            }
            if (n > 0 && sound != Sfx.None)
                BroadcastSound(sound);
            return n;
        }

        void LandPlant(Player p, Minion m, V2 at)
        {
            m.Pos = at;
            m.Wind = 0f;
            TreantHurts(p, at, PlantRadius * m.Scale, PlantDamage * m.Scale, 0f, at, Sfx.None);
            foreach (var e in FoesInCircle(at, PlantRadius * m.Scale, by: p.Id))
            {
                Slow(e, PlantRootT, 0f);  // rooted: no walking (they still shoot; heavy enemies and bosses shrug slows off)
                if (!Heavy(e))
                    BroadcastFx(FxKind.RootSnare, e.Pos, at, TreantColor, e.Radius, PlantRootT, Sfx.None);
            }
            foreach (var q in Players.Values)
                if (q != p && !q.Downed && q.Pos.WithinReach(at, PlantHealReach + q.Def.BodyR))
                    Heal(q, PlantHeal * p.Stats.RootHealMult, p);
            BroadcastSound(Sfx.TreantSmash);
        }

        /// Who a walking Treant goes for: the nearest to it, as long as that's in reach of you.
        Enemy TreantPrey(Minion m, Player owner) => Battle ? NearestEnemy(m.Pos, e => e.Pos.CloserThan(owner.Pos, VineMax), TreantHunt, owner.Id) : null;

        static float TreantStand(Minion m, Enemy e) => e.Radius + (m.Def.Radius + 8f) * m.Scale;

        /// Where a walking Treant wants to be: up against its prey, or back by you.
        V2 WalkingTreantGoal(Minion m, Player owner)
        {
            if (m.StaggerT > 0f || TreantActOf(m) != null)
                return m.Pos;  // (dazed, or busy with a move)
            var e = TreantPrey(m, owner);
            if (e == null)
            {
                if (m.Pos.CloserThan(owner.Pos, 90f))
                    return m.Pos;
                m.Aim = (owner.Pos - m.Pos).Angle;
                return owner.Pos;
            }
            m.Aim = (e.Pos - m.Pos).Angle;
            float gap = TreantStand(m, e);
            return m.Pos.CloserThan(e.Pos, gap) ? m.Pos : e.Pos + (m.Pos - e.Pos).Normalized() * (gap * 0.95f);
        }

        /// A walking Treant's punches: right, left, and a breath.
        void TickTreantPunch(Minion m, Player owner, float rate, float dt)
        {
            m.SeedCd -= dt * rate;
            if (m.SeedCd > 0f || m.StaggerT > 0f || owner.Downed || TreantActOf(m) != null)
                return;
            var e = TreantPrey(m, owner);
            if (e == null || e.Pos.FartherThan(m.Pos, TreantStand(m, e) + 14f))
                return;
            bool left = m.BiteN++ % 2 == 1;
            m.Aim = (e.Pos - m.Pos).Angle;
            m.SeedCd = TreantMotion.PunchDur * rate + (left ? TreantPunchRest : 0f);
            BeginTreant(owner, m, left ? TreantMove.PunchLeft : TreantMove.PunchRight, e.Pos, Sfx.None);
        }

        /// Bots: loose while nobody needs its root and there's something to punch; planted again into a knot, or when a teammate is hurt.
        static bool TreantRodBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var m = g.TreantOf(v.Me);
            if (m == null || g.uprootLocalCd > 0f || v.ShootAt == null)
                return false;
            bool hurt = v.Lowest != null && v.Lowest.Hp < v.Lowest.MaxHp * 0.6f;
            if (!TreantWalks(m))
                return g.Tap(!hurt && v.ShootAt.Pos.CloserThan(m.Pos, TreantHunt) && v.ShootAt.Pos.CloserThan(v.Me.Pos, VineMax), 1f);
            if (!hurt && (v.ShootD > PlantReach || g.EnemiesNear(v.ShootAt.Pos, PlantRadius) < 2))
                return false;
            aimAt = v.ShootD > PlantReach ? v.Me.Pos + V2.FromAngle(v.Me.Aim) * 80f : v.ShootAt.Pos;
            return g.Tap(true, 1f);
        }

        /// The Treant roots where it is; once you're VineMax away it walks back toward you (to VineRegroup). Uprooted, it goes after enemies (TreantRod.cs).
        V2 TreantGoal(Minion m, Player owner)
        {
            if (owner.Weapon.Id != WeaponId.TreantRod)
                return owner.Pos + V2.FromAngle(owner.Aim) * 45f;
            if (TreantWalks(m))
                return WalkingTreantGoal(m, owner);
            float d = m.Pos.DistanceTo(owner.Pos);
            if (d > VineMax)
                m.Returning = true;
            if (m.Returning && d <= VineRegroup)
                m.Returning = false;
            return m.Returning ? owner.Pos : m.Pos;
        }

        /// Host, every tick: the vine from each Treant Rod user to their Treant heals allies crossing it and slows
        /// (and stings) enemies crossing it.
        void TickVines(float dt)
        {
            foreach (var m in Minions.Values)
            {
                Player p;
                if (m.Kind != MinionKind.Treant || !m.Companion || TreantWalks(m) || !Players.TryGetValue(m.Owner, out p) || p.Downed || p.Weapon.Id != WeaponId.TreantRod)
                    continue;
                V2 a = p.Pos, b = m.Pos;
                foreach (var q in Players.Values)
                    if (q != p && !q.Downed && q.Pos.DistanceToSegment(a, b) <= VineWidth + q.Def.BodyR)
                        Heal(q, VineHeal * dt, p);
                foreach (var e in AllFoes(by: p.Id))
                {
                    if (!Targetable(e) || e.Pos.DistanceToSegment(a, b) > VineWidth + e.Radius)
                        continue;
                    if (!e.Def.IsBoss)
                    {
                        Slow(e, 0.3f, 1f - VineSlow);
                    }
                    DotDamage(e, VineDps * p.Stats.DmgMult * dt, p.Id);
                }
            }
        }

        /// Host: a Treant Rod's Treant flicks a tiny seed (SeedDamage, every SeedInterval) at the nearest enemy within SeedRange. Seeds take
        /// your damage and fire-rate boosts and reach as far as the Treant's size allows; they get no weapon mods. A staggered Treant holds fire.
        void TickTreantSeeds(Minion m, Player owner, float rate, float dt)
        {
            m.SeedCd -= dt * rate;
            if (!m.Companion || m.StaggerT > 0f || owner.Weapon.Id != WeaponId.TreantRod || owner.Downed || !Battle || m.SeedCd > 0f)
                return;
            var e = NearestEnemy(m.Pos, SeedRange * m.Scale, by: owner.Id);
            if (e == null)
                return;
            m.SeedCd = SeedInterval;
            V2 dir = (e.Pos - m.Pos).Normalized();
            SpawnBullet(Defs.TreantSeed, m.Pos + dir * (m.Def.Radius * m.Scale), dir * SeedSpeed, 0f, SeedRange * m.Scale / SeedSpeed, SeedDamage * owner.Stats.DmgMult, m.Owner);
        }
    }

    public partial class Player
    {
        public float UprootReadyAt;  // host clock: when the Treant can change stance again (TreantRod.cs)
    }
}
