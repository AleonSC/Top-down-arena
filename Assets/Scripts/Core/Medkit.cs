using System;
using System.Collections.Generic;

namespace Arena
{
    /// Deployable Medkit, the Healer Soldier's 3rd choice ("Pill Mortar", Docs/HealerSoldierRework.md): the case slams down in front of him and opens
    /// into a mortar. It fires MedkitPills pills, then a giant one at the cursor (MedkitReach at most):
    ///   a `ZoneKind.Medkit` zone: Pos where the case stands, Aim the way it last fired, Duration how long it stands (which says how many pills it
    ///     has: MedkitPillsOf); it fires on by itself, wherever he goes;
    ///   a pill (every MedkitEvery s from MedkitFirst) goes to a downed player in reach, else to whoever is hurt worst (reckoning with the pills on
    ///     their way), else to the enemy nearest the cursor (PillTarget), and lands MedkitPillFly s later;
    ///   where one lands (LandPill) players within its radius are healed or got up at MedkitRevive, and enemies there hurt; the giant also throws
    ///     them outward (Launch).
    /// FxKind.MedPill is one in the air (Pos the mortar, Pos2 where it lands, Radius how far it reaches there, Dur its flight), MedPillLand the landing.
    /// Mastered: MedkitPillsMastered pills. Field Surgeon: Stats.MedkitExtraPills more, each healing Stats.MedkitHealBonus more.
    /// Its looks: Game/Views/Models/MortarMoves.cs.
    public partial class Game
    {
        /// Its entry (SoldierAbilities, Soldier.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef MedkitDef() => new AbilityDef
        {
            Id = AbilityId.Medkit, Kit = Kit.Soldier, Role = Role.Healer, Choice = 2,
            Name = "Deployable Medkit", Cooldown = MedkitCooldown, Desc = "The case opens into a mortar. It fires pills that heal allies, pick up the downed or hit enemies, then a giant one at your cursor.",
            Capstone = "Fires 5 pills before the giant one.",
            Bot = b => b.AllyHurt,
        };

        /// Its upgrade card (SoldierCards, Soldier.cs).
        static UpgradeDef MedkitCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Medkit, MaxStacks = 2, Name = "Field Surgeon", Desc = "Medkit fires 1 more pill, and each pill heals 10 more",
            Apply = s => { s.MedkitExtraPills += 1; s.MedkitHealBonus += 10f; } };

        const float MedkitCooldown = 14f, MedkitReach = 360f;  // how far its pills go, and the giant one can be aimed
        public const int MedkitPills = 3, MedkitPillsMastered = 5;
        public const float MedkitAhead = 31f, MedkitSlam = 0.18f, MedkitFirst = 0.54f, MedkitEvery = 0.3f, MedkitBigWait = 0.74f, MedkitAfter = 0.5f;
        public const float MedkitPillFly = 0.46f, MedkitBigFly = 0.56f, MedkitPillR = 90f, MedkitBigR = 160f;
        public const float MedkitPillHeal = 35f, MedkitBigHeal = 60f, MedkitRevive = 0.3f, MedkitPillDamage = 45f, MedkitBigDamage = 70f;
        const float MedkitThrow = 70f, MedkitThrowUp = 0.45f;  // the giant's: px outward, s in the air

        sealed class MedRun
        {
            public int Fired;
            public V2 Cursor;
            public float Heal;  // Field Surgeon's
            public readonly List<MedPill> Up = new List<MedPill>();
        }
        struct MedPill { public float T; public V2 At; public bool Big; public int For; }
        readonly Dictionary<int, MedRun> medRuns = new Dictionary<int, MedRun>();

        public static float MedkitAge(Zone z) => z.Duration - z.T;
        /// When pill `i` of `n` is fired; the giant one is number `n`.
        public static float MedkitFireAt(int i, int n) => i < n ? MedkitFirst + MedkitEvery * i : MedkitFirst + MedkitEvery * (n - 1) + MedkitBigWait;
        static float MedkitTime(int n) => MedkitFireAt(n, n) + MedkitBigFly + MedkitAfter;
        /// How many small pills this one fires.
        public static int MedkitPillsOf(Zone z) => 1 + (int)Math.Round((z.Duration - MedkitTime(1)) / MedkitEvery);

        void CastMedkit(Player p, V2 target, bool cap)
        {
            int n = (cap ? MedkitPillsMastered : MedkitPills) + p.Stats.MedkitExtraPills;
            V2 at = ClampToArena(p.Pos + V2.FromAngle(p.Aim) * MedkitAhead, 12f);
            var z = AddZone(ZoneKind.Medkit, p, LayoutOn ? PushOutOfSolids(at, 12f) : at, 14f, MedkitTime(n));
            z.Aim = p.Aim;
            medRuns[z.Id] = new MedRun { Cursor = ClampToArena(p.Pos + (target - p.Pos).LimitLength(MedkitReach), 10f), Heal = p.Stats.MedkitHealBonus };
        }

        /// Host, every tick, for each one (TickZones).
        void TickMedkit(Zone z, float dt)
        {
            MedRun run;
            if (!medRuns.TryGetValue(z.Id, out run))
                return;
            int n = MedkitPillsOf(z);
            while (run.Fired <= n && MedkitAge(z) >= MedkitFireAt(run.Fired, n))
                FirePill(z, run, run.Fired++ == n);
            for (int i = run.Up.Count - 1; i >= 0; i--)
            {
                var pill = run.Up[i];
                pill.T -= dt;
                run.Up[i] = pill;
                if (pill.T > 0f)
                    continue;
                run.Up.RemoveAt(i);
                LandPill(z, run, pill);
            }
            if (z.T <= dt * 1.5f)
                medRuns.Remove(z.Id);
        }

        void FirePill(Zone z, MedRun run, bool big)
        {
            int who = 0;
            V2 at = big ? run.Cursor : PillTarget(z, run, out who);
            float fly = big ? MedkitBigFly : MedkitPillFly;
            run.Up.Add(new MedPill { T = fly, At = at, Big = big, For = who });
            if (!at.CloserThan(z.Pos, 1f))
                z.Aim = (at - z.Pos).Angle;
            BroadcastFx(FxKind.MedPill, z.Pos, at, who > 0 || big ? z.Def.Color : new Rgba(1f, 0.3f, 0.3f), big ? MedkitBigR : MedkitPillR, fly, big ? Sfx.MedkitFireBig : Sfx.MedkitFire);
        }

        /// Where the next pill goes, and the player it's for (0: nobody's).
        V2 PillTarget(Zone z, MedRun run, out int who)
        {
            Player best = null;
            float worst = 0.95f;
            foreach (var q in Players.Values)
            {
                if (Jailed(q) || !q.Pos.WithinReach(z.Pos, MedkitReach))
                    continue;
                int coming = 0;
                foreach (var pill in run.Up)
                    if (pill.For == q.Id)
                        coming++;
                if (q.Downed && coming > 0)
                    continue;
                float left = q.Downed ? -1f : (q.Hp + coming * (MedkitPillHeal + run.Heal) * z.HealMult) / Math.Max(1f, q.HealCap);
                if (left < worst)
                {
                    worst = left;
                    best = q;
                }
            }
            who = best != null ? best.Id : 0;
            if (best != null)
                return best.Pos;
            Enemy foe = null;
            foreach (var e in AllFoes(by: z.Owner))
                if (Targetable(e) && e.Pos.WithinReach(z.Pos, MedkitReach) && (foe == null || e.Pos.DistanceSq(run.Cursor) < foe.Pos.DistanceSq(run.Cursor)))
                    foe = e;
            return foe != null ? foe.Pos : run.Cursor;
        }

        void LandPill(Zone z, MedRun run, MedPill pill)
        {
            var owner = PlayerOrNull(z.Owner);
            float r = pill.Big ? MedkitBigR : MedkitPillR, heal = ((pill.Big ? MedkitBigHeal : MedkitPillHeal) + run.Heal) * z.HealMult;
            BroadcastFx(FxKind.MedPillLand, pill.At, z.Def.Color, r, 1f, pill.Big ? Sfx.MedkitBurst : Sfx.MedkitPop);
            foreach (var q in Players.Values)
            {
                if (Jailed(q) || q.Pos.FartherThan(pill.At, r + q.Def.HitR))
                    continue;
                if (q.Downed)
                    RevivePlayer(q, MedkitRevive, owner);
                else
                    Heal(q, heal, owner);
            }
            foreach (var e in AllFoes(by: z.Owner))
            {
                if (!Targetable(e) || e.Pos.FartherThan(pill.At, r + e.Radius))
                    continue;
                HurtEnemy(e, (pill.Big ? MedkitBigDamage : MedkitPillDamage) * z.DmgMult, z.Owner);
                if (!pill.Big)
                    continue;
                PushFoeFrom(e, pill.At, MedkitThrow);
                Launch(e, MedkitThrowUp);
            }
        }
    }
}
