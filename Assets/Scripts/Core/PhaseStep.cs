using System;
using System.Collections.Generic;

namespace Arena
{
    /// Phase Step: the DPS Arcanist's third 1st ability (lobby key 3; Docs/Arcanist.md). Two charges (mastered: three).
    ///   - Your own game blinks you up to PhaseRange toward your cursor (TeleportLanding: never into a wall), as Blink does;
    ///     the host makes you untouchable for PhaseInvuln s.
    ///   - A rune stays where you stood (Msg.Ability's cast-from, `StepFrom`) and blows up PhaseDelay s later (TickPhaseRunes):
    ///     PhaseDmg to every enemy within PhaseBlast and a PhaseShove px shove.
    /// Host only, no replicated state: the rune is an FxKind.PhaseRune as long as its fuse (Pos2: where you landed, for the
    /// streak between), the blast Kinetic Grasp's FxKind.GraspBurst. Look: Game/PhaseStepLook.cs.
    public partial class Game
    {
        /// Its entry (ArcanistAbilities, Arcanist.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef PhaseStepDef() => new AbilityDef
        {
            Id = AbilityId.PhaseStep, Kit = Kit.Arcanist, Role = Role.Dps, Choice = 2, ExtraCharges = 1, CapstoneCharge = true,
            Name = "Phase Step", Cooldown = 8f,
            Desc = "Blink toward your cursor, untouchable on the way. A rune left where you stood blows up a moment later.",
            Capstone = "A 3rd charge.",
            Bot = b => b.BotDanger > 2.5f,
        };

        /// Its upgrade card (ArcanistCards, Arcanist.cs).
        static UpgradeDef PhaseStepCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.PhaseStep, MaxStacks = 2, Name = "Unstable Rune", Desc = "Phase Step's rune blows up 40% harder and 25% wider",
            Apply = s => { s.PhaseRuneMult += 0.4f; s.PhaseRuneWide += 0.25f; } };

        public const float PhaseRange = 220f, PhaseInvuln = 0.3f, PhaseDelay = 0.6f, PhaseBlast = 70f, PhaseDmg = 35f, PhaseShove = 40f;

        public static readonly Rgba PhaseViolet = new Rgba(0.72f, 0.55f, 1f);

        class PhaseRuneRun { public V2 At; public float T, Dmg, Blast; public int Owner; }
        readonly List<PhaseRuneRun> phaseRunes = new List<PhaseRuneRun>();
        readonly List<Enemy> phaseNear = new List<Enemy>();

        /// Your own game, as you press it: where the blink lands.
        V2 PhaseLanding(Player me, V2 aimAt) => TeleportLanding(me.Pos, me.Pos + (aimAt - me.Pos).LimitLength(PhaseRange), me.Def.BodyR);

        /// Host: the cast (you're already where you blinked to). The rune goes down where you stood.
        void CastPhaseStep(Player p, V2 landing)
        {
            V2 from = StepFrom.HasValue && StepFrom.Value.CloserThan(landing, PhaseRange + 60f) ? StepFrom.Value : p.Pos;
            p.InvulnT = Math.Max(p.InvulnT, PhaseInvuln);
            float blast = PhaseBlast * p.Stats.PhaseRuneWide;  // (Unstable Rune: wider and harder)
            phaseRunes.Add(new PhaseRuneRun { At = from, T = PhaseDelay, Owner = p.Id, Dmg = PhaseDmg * p.Stats.PhaseRuneMult, Blast = blast });
            BroadcastFx(FxKind.PhaseRune, from, landing, PhaseViolet, blast, PhaseDelay, Sfx.PhaseStepBlink);
        }

        /// Host, every tick (TickArcanist): each rune's fuse; at the end it blows up.
        void TickPhaseRunes(float dt)
        {
            for (int i = phaseRunes.Count - 1; i >= 0; i--)
            {
                var r = phaseRunes[i];
                r.T -= dt;
                if (r.T > 0f)
                    continue;
                phaseRunes.RemoveAt(i);
                BroadcastFx(FxKind.GraspBurst, r.At, PhaseViolet, r.Blast, 0.45f, Sfx.PhaseStepBurst);
                phaseNear.Clear();
                phaseNear.AddRange(Enemies.Values);  // (a hit can change the enemy list)
                foreach (var e in phaseNear)
                {
                    if (e.Hp <= 0f || IsSpawning(e) || e.PsBy != 0 || !e.Pos.WithinReach(r.At, r.Blast + e.Radius))
                        continue;
                    HurtEnemy(e, r.Dmg, r.Owner);
                    RockFrom(e, r.At, PhaseShove);
                    if (!e.Def.IsBoss)
                        ShoveFrom(e, r.At, PhaseShove);
                }
            }
        }
    }
}
