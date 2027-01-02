using System;
using System.Collections.Generic;

namespace Arena
{
    /// Pill Mortar, the Healer Soldier's 3rd choice (Docs/HealerSoldierRework.md): the case slams down in front of him and opens
    /// into a mortar. It fires PillMortarPills pills, then a giant one at the cursor (PillMortarReach at most):
    ///   a `ZoneKind.PillMortar` zone: Pos where the case stands, Aim the way it last fired, Duration how long it stands (which says how many pills it
    ///     has: PillMortarPillsOf); it fires on by itself, wherever he goes;
    ///   a pill (every PillMortarEvery s from PillMortarFirst) goes to a downed player in reach, else to whoever is hurt worst (reckoning with the pills on
    ///     their way), else to the enemy nearest the cursor (PillTarget), and lands PillMortarPillFly s later;
    ///   where one lands (LandPill) players within its radius are healed or got up at PillMortarRevive, and enemies there hurt; the giant also throws
    ///     them outward (Launch).
    /// FxKind.MedPill is one in the air (Pos the mortar, Pos2 where it lands, Radius how far it reaches there, Dur its flight), MedPillLand the landing.
    /// Mastered: PillMortarPillsMastered pills. Field Surgeon: Stats.PillMortarExtraPills more, each healing Stats.PillMortarHealBonus more.
    /// Its looks: Game/Views/Models/MortarMoves.cs.
    public partial class Game
    {
        /// Its entry (SoldierAbilities, Soldier.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef PillMortarDef() => new AbilityDef
        {
            Id = AbilityId.PillMortar, Kit = Kit.Soldier, Role = Role.Healer, Choice = 2,
            Name = "Pill Mortar", Cooldown = PillMortarCooldown, Desc = "The case opens into a mortar. It fires pills that heal allies, pick up the downed or hit enemies, then a giant one at your cursor.",
            Capstone = "Fires 5 pills before the giant one.",
            Bot = b => b.AllyHurt,
        };

        /// Its upgrade card (SoldierCards, Soldier.cs).
        static UpgradeDef PillMortarCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.PillMortar, MaxStacks = 2, Name = "Field Surgeon", Desc = "Pill Mortar fires 1 more pill, and each pill heals 10 more",
            Apply = s => { s.PillMortarExtraPills += 1; s.PillMortarHealBonus += 10f; } };

        const float PillMortarCooldown = 14f, PillMortarReach = 360f;  // how far its pills go, and the giant one can be aimed
        public const int PillMortarPills = 3, PillMortarPillsMastered = 5;
        public const float PillMortarAhead = 31f, PillMortarSlam = 0.18f, PillMortarFirst = 0.54f, PillMortarEvery = 0.3f, PillMortarBigWait = 0.74f, PillMortarAfter = 0.5f;
        public const float PillMortarPillFly = 0.46f, PillMortarBigFly = 0.56f, PillMortarPillR = 90f, PillMortarBigR = 160f;
        public const float PillMortarPillHeal = 35f, PillMortarBigHeal = 60f, PillMortarRevive = 0.3f, PillMortarPillDamage = 45f, PillMortarBigDamage = 70f;
        const float PillMortarThrow = 70f, PillMortarThrowUp = 0.45f;  // the giant's: px outward, s in the air

        sealed class MedRun
        {
            public int Fired;
            public V2 Cursor;
            public float Heal;  // Field Surgeon's
            public readonly List<MedPill> Up = new List<MedPill>();
        }
        struct MedPill { public float T; public V2 At; public bool Big; public int For; }
        readonly Dictionary<int, MedRun> medRuns = new Dictionary<int, MedRun>();

        public static float PillMortarAge(Zone z) => z.Duration - z.T;
        /// When pill `i` of `n` is fired; the giant one is number `n`.
        public static float PillMortarFireAt(int i, int n) => i < n ? PillMortarFirst + PillMortarEvery * i : PillMortarFirst + PillMortarEvery * (n - 1) + PillMortarBigWait;
        static float PillMortarTime(int n) => PillMortarFireAt(n, n) + PillMortarBigFly + PillMortarAfter;
        /// How many small pills this one fires.
        public static int PillMortarPillsOf(Zone z) => 1 + (int)Math.Round((z.Duration - PillMortarTime(1)) / PillMortarEvery);

        void CastPillMortar(Player p, V2 target, bool cap)
        {
            int n = (cap ? PillMortarPillsMastered : PillMortarPills) + p.Stats.PillMortarExtraPills;
            V2 at = ClampToArena(p.Pos + V2.FromAngle(p.Aim) * PillMortarAhead, 12f);
            var z = AddZone(ZoneKind.PillMortar, p, LayoutOn ? PushOutOfSolids(at, 12f) : at, 14f, PillMortarTime(n));
            z.Aim = p.Aim;
            medRuns[z.Id] = new MedRun { Cursor = ClampToArena(p.Pos + (target - p.Pos).LimitLength(PillMortarReach), 10f), Heal = p.Stats.PillMortarHealBonus };
        }

        /// Host, every tick, for each one (TickZones).
        void TickPillMortar(Zone z, float dt)
        {
            MedRun run;
            if (!medRuns.TryGetValue(z.Id, out run))
                return;
            int n = PillMortarPillsOf(z);
            while (run.Fired <= n && PillMortarAge(z) >= PillMortarFireAt(run.Fired, n))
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
            float fly = big ? PillMortarBigFly : PillMortarPillFly;
            run.Up.Add(new MedPill { T = fly, At = at, Big = big, For = who });
            if (!at.CloserThan(z.Pos, 1f))
                z.Aim = (at - z.Pos).Angle;
            BroadcastFx(FxKind.MedPill, z.Pos, at, who > 0 || big ? z.Def.Color : new Rgba(1f, 0.3f, 0.3f), big ? PillMortarBigR : PillMortarPillR, fly, big ? Sfx.PillMortarFireBig : Sfx.PillMortarFire);
        }

        /// Where the next pill goes, and the player it's for (0: nobody's).
        V2 PillTarget(Zone z, MedRun run, out int who)
        {
            Player best = null;
            float worst = 0.95f;
            foreach (var q in Players.Values)
            {
                if (Jailed(q) || !q.Pos.WithinReach(z.Pos, PillMortarReach))
                    continue;
                int coming = 0;
                foreach (var pill in run.Up)
                    if (pill.For == q.Id)
                        coming++;
                if (q.Downed && coming > 0)
                    continue;
                float left = q.Downed ? -1f : (q.Hp + coming * (PillMortarPillHeal + run.Heal) * z.HealMult) / Math.Max(1f, q.HealCap);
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
                if (Targetable(e) && e.Pos.WithinReach(z.Pos, PillMortarReach) && (foe == null || e.Pos.DistanceSq(run.Cursor) < foe.Pos.DistanceSq(run.Cursor)))
                    foe = e;
            return foe != null ? foe.Pos : run.Cursor;
        }

        void LandPill(Zone z, MedRun run, MedPill pill)
        {
            var owner = PlayerOrNull(z.Owner);
            float r = pill.Big ? PillMortarBigR : PillMortarPillR, heal = ((pill.Big ? PillMortarBigHeal : PillMortarPillHeal) + run.Heal) * z.HealMult;
            BroadcastFx(FxKind.MedPillLand, pill.At, z.Def.Color, r, 1f, pill.Big ? Sfx.PillMortarBurst : Sfx.PillMortarPop);
            foreach (var q in Players.Values)
            {
                if (Jailed(q) || q.Pos.FartherThan(pill.At, r + q.Def.HitR))
                    continue;
                if (q.Downed)
                    RevivePlayer(q, PillMortarRevive, owner);
                else
                    Heal(q, heal, owner);
            }
            foreach (var e in AllFoes(by: z.Owner))
            {
                if (!Targetable(e) || e.Pos.FartherThan(pill.At, r + e.Radius))
                    continue;
                HurtEnemy(e, (pill.Big ? PillMortarBigDamage : PillMortarPillDamage) * z.DmgMult, z.Owner);
                if (!pill.Big)
                    continue;
                PushFoeFrom(e, pill.At, PillMortarThrow);
                Launch(e, PillMortarThrowUp);
            }
        }
    }
}
