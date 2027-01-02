using System.Collections.Generic;

namespace Arena
{
    /// Starburst (AbilityId.Starburst, a card's; "Nova" in the code): you spin and throw a ring of heavy shots all round you. One `FxKind.Nova`
    /// carries the starburst (Pos = the caster, Pos2 = (their id, shots fired), Radius = the aim the ring starts from, Dur = NovaFxTime).
    /// Mastered: twice the shots. Look: Game/SentryNovaLook.cs; sounds: Game/SentryNovaSoundBank.cs.
    public partial class Game
    {
        /// Its entry (SoldierAbilities, Soldier.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef StarburstDef() => new AbilityDef
        {
            Id = AbilityId.Starburst, Instant = true,
            Name = "Starburst", Cooldown = 9f, Desc = "Spin, throwing heavy stars all round you.",
            Capstone = "Fires 48 shots instead of 24.",
            Bot = b => b.Danger || b.HaveTarget && b.TargetD < 230f,
        };

        const int NovaShots = 24, NovaShotsMastered = 48;
        const float NovaDamage = 22f;  // a shot
        public const float NovaFxTime = 1.1f, NovaShotSpeed = 480f, NovaWind = 0.1f, NovaSpin = 0.6f;
        public static readonly Rgba NovaColor = new Rgba(0.95f, 0.8f, 1f);

        void CastNova(Player p, Stats s, bool cap)
        {
            int shots = cap ? NovaShotsMastered : NovaShots;
            novaRuns.Add(new NovaRun { Owner = p.Id, Shots = shots, Aim = p.Aim, Dmg = NovaDamage * castPower });
            BroadcastFx(FxKind.Nova, p.Pos, new V2(p.Id, shots), NovaColor, p.Aim, NovaFxTime, Sfx.None);
        }

        class NovaRun
        {
            public int Owner, Shots, Fired;
            public float Aim, Age, Dmg;
        }
        readonly List<NovaRun> novaRuns = new List<NovaRun>();

        /// When a spin's shot `i` of `n` leaves, and which way: off one hand and then the other, two turns in all, the second turn's between the first's.
        public static float NovaShotAt(int i, int n) => NovaWind + NovaSpin * i / n;
        public static float NovaShotWay(int i, int n) => 2f * MathX.Tau * i / n + ((i & 1) == 0 ? 0f : MathX.Pi) + (2 * i < n ? 0f : MathX.Tau / n);

        /// Host, every tick: a spin lets its shots go, from wherever you are by then.
        void TickNovas(float dt)
        {
            for (int k = novaRuns.Count - 1; k >= 0; k--)
            {
                var r = novaRuns[k];
                r.Age += dt;
                Player p;
                if (!Players.TryGetValue(r.Owner, out p) || p.Downed)
                {
                    novaRuns.RemoveAt(k);
                    continue;
                }
                string was = CreditTo("ability:" + Upgrades.Ability(AbilityId.Starburst).Name);  // (the session recording)
                for (; r.Fired < r.Shots && NovaShotAt(r.Fired, r.Shots) <= r.Age; r.Fired++)
                {
                    V2 dir = V2.FromAngle(r.Aim + NovaShotWay(r.Fired, r.Shots));
                    SpawnBullet(Defs.NovaShot, p.Pos + dir * p.Def.BodyR, dir * NovaShotSpeed, 0f, 1.2f, r.Dmg * p.Stats.DmgMult, p.Id);
                }
                dmgSrc = was;
                if (r.Fired >= r.Shots)
                    novaRuns.RemoveAt(k);
            }
        }
    }
}
