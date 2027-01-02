using System;
using System.Collections.Generic;

namespace Arena
{
    /// Mend Pulse, the Healer Soldier's 1st choice ("Heart Monitor", Docs/HealerSoldierRework.md): two thumps on the chest, a fist in the floor, and a
    /// heartbeat line runs once round him.
    ///   a `ZoneKind.MendPulse` zone: Pos where the fist lands (it stays there; he walks on), Aim where the line starts, Radius its reach;
    ///   the line sets off PulseFist s in and goes round in PulseSweep s (PulseHead); everyone within reach gets a beat as it passes them
    ///     (FxKind.PulseBeat): PulseBeatHeal for an ally, PulseBeatDamage and a little pop up (Launch) for an enemy. He gets his own as the fist lands;
    ///   PulseShut s after it is home it goes off all at once (FxKind.PulseClose): downed players inside get up at PulseRevive, allies get
    ///     PulseCloseHeal, enemies PulseCloseDamage.
    /// Mastered: the close also erases enemy bullets inside. Greater Mending: Stats.PulseHealMult and PulseRangeMult.
    /// The line itself is drawn by each screen from the zone (Game/Views/Models/HeartMoves.cs).
    public partial class Game
    {
        /// Its entry (SoldierAbilities, Soldier.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef MendPulseDef() => new AbilityDef
        {
            Id = AbilityId.MendPulse, Kit = Kit.Soldier, Role = Role.Healer, Choice = 0,
            Name = "Mend Pulse", Cooldown = 10f, Desc = "A heartbeat line runs round you: each beat heals an ally or hits an enemy. When it closes, it heals everyone inside and revives the downed.",
            Capstone = "As it closes, it also erases enemy bullets inside.",
            Bot = b => b.AllyHurt,
        };

        /// Its upgrade card (SoldierCards, Soldier.cs).
        static UpgradeDef MendPulseCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.MendPulse, MaxStacks = 2, Name = "Greater Mending", Desc = "Mend Pulse heals 60% more and reaches 25% farther",
            Apply = s => { s.PulseHealMult += 0.6f; s.PulseRangeMult += 0.25f; } };

        public const float PulseRange = 220f;  // how far the line reaches round him
        public const float PulseFist = 0.46f, PulseSweep = 1.2f, PulseShut = 0.14f, PulseAfter = 0.1f;
        public const float PulseBeatHeal = 15f, PulseCloseHeal = 45f, PulseRevive = 0.5f;
        public const float PulseBeatDamage = 25f, PulseCloseDamage = 40f;
        const float PulsePop = 0.35f, PulseSlack = 0.3f;  // s in the air; radians behind the line's head that still count (someone running at it)

        /// Host: one Mend Pulse's round: whom it has beaten, and how far round it was.
        sealed class PulseRun
        {
            public readonly HashSet<int> Foes = new HashSet<int>(), Friends = new HashSet<int>();
            public float Was;
            public bool Fist, Shut, Erases;
        }
        readonly Dictionary<int, PulseRun> pulseRuns = new Dictionary<int, PulseRun>();

        /// Seconds since it was cast.
        public static float PulseAge(Zone z) => z.Duration - z.T;

        /// How far round the line is, 0 to 1.
        public static float PulseHead(Zone z) => Math.Min(1f, Math.Max(0f, (PulseAge(z) - PulseFist) / PulseSweep));

        /// How far round the loop `at` lies from where the line starts, 0 to 1.
        public static float PulseRound(Zone z, V2 at) => MathX.Fmod((at - z.Pos).Angle - z.Aim + MathX.Tau * 2f, MathX.Tau) / MathX.Tau;

        void CastMendPulse(Player p, bool cap)
        {
            var z = AddZone(ZoneKind.MendPulse, p, p.Pos, PulseRange * p.Stats.PulseRangeMult, PulseFist + PulseSweep + PulseShut + PulseAfter);
            z.Aim = p.Aim;
            z.HealMult *= p.Stats.PulseHealMult;
            pulseRuns[z.Id] = new PulseRun { Erases = cap };
        }

        /// Host, every tick, for each one (TickZones).
        void TickMendPulse(Zone z)
        {
            PulseRun run;
            if (!pulseRuns.TryGetValue(z.Id, out run))
                return;
            var owner = PlayerOrNull(z.Owner);
            float age = PulseAge(z), head = PulseHead(z), from = run.Was - PulseSlack / MathX.Tau;
            if (!run.Fist && age >= PulseFist)
            {
                run.Fist = true;
                BroadcastFx(FxKind.PulseFist, z.Pos, z.Def.Color, z.Radius, 0.9f, Sfx.MendPulseWave);
                if (owner != null && !owner.Downed)
                    PulseHealed(z, owner, owner, PulseBeatHeal);
            }
            if (head > 0f && run.Was < 1f)
            {
                foreach (var q in Players.Values)
                    if (q != owner && !q.Downed && q.Pos.CloserThan(z.Pos, z.Radius) && Between(PulseRound(z, q.Pos), from, head) && run.Friends.Add(q.Id))
                        PulseHealed(z, q, owner, PulseBeatHeal);
                foreach (var e in AllFoes(by: z.Owner))
                {
                    if (!Targetable(e) || e.Pos.FartherThan(z.Pos, z.Radius + e.Radius) || !Between(PulseRound(z, e.Pos), from, head) || !run.Foes.Add(e.Id))
                        continue;
                    BroadcastFx(FxKind.PulseBeat, e.Pos, new V2(-1f, 0f), z.Def.Color, e.Radius, 0.9f, Sfx.MendPulseBeat);
                    HurtEnemy(e, PulseBeatDamage * z.DmgMult, z.Owner);
                    Launch(e, PulsePop);
                }
                run.Was = head;
            }
            if (!run.Shut && age >= PulseFist + PulseSweep + PulseShut)
                ShutPulse(z, run, owner);
        }

        static bool Between(float s, float from, float to) => s >= from && s <= to;

        /// Ids in Pos2.X: who got it (an enemy's beat: -1).
        void PulseHealed(Zone z, Player q, Player by, float amount)
        {
            Heal(q, amount * z.HealMult, by);
            BroadcastFx(FxKind.PulseBeat, q.Pos, new V2(q.Id, 0f), z.Def.Color, q.Def.BodyR, 0.9f, Sfx.MendPulseBeat);
        }

        /// The line is home: all of it at once.
        void ShutPulse(Zone z, PulseRun run, Player owner)
        {
            run.Shut = true;
            BroadcastFx(FxKind.PulseClose, z.Pos, z.Def.Color, z.Radius, 0.9f, Sfx.MendPulseClose);
            foreach (var q in Players.Values)
            {
                if (!q.Pos.CloserThan(z.Pos, z.Radius) || Jailed(q))
                    continue;
                if (q.Downed)
                    RevivePlayer(q, PulseRevive, owner);
                else
                    Heal(q, PulseCloseHeal * z.HealMult, owner);
            }
            foreach (var e in AllFoes(by: z.Owner))
                if (Targetable(e) && !e.Pos.FartherThan(z.Pos, z.Radius + e.Radius))
                    HurtEnemy(e, PulseCloseDamage * z.DmgMult, z.Owner);
            if (run.Erases)
                EraseEnemyBullets(z.Pos, z.Radius);
            pulseRuns.Remove(z.Id);
        }
    }
}
