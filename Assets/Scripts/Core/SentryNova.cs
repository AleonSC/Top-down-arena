using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Nova and Turret abilities' casts (Game/SentryNovaLook.cs draws them):
    ///   Nova    a ring of 24 heavy shots (48 mastered) round you; one `FxKind.Nova` carries the starburst (Pos = the caster,
    ///           Pos2 = (their id, shots fired), Radius = the aim the ring starts from, Dur = NovaFxTime)
    ///   Turret  a Sentry that drops in beside you (one each side mastered), stands up, trots at your heel and shoots for TurretTime; `FxKind.Sentry` carries its
    ///           drop and landing (Pos2 = (0, aim), 2 for a mastered second one, Radius = owner id, Dur = SentryDropFx) and its
    ///           power-down when the time runs out (Pos2 = (1, aim), Dur = SentryFoldFx, from TickMinions).
    ///           The model, its unfolding (the minion's first SentryDeploy seconds), tracking and recoil are drawn from the
    ///           replicated Minion (T, Duration, Aim) and the turret's own shots.
    /// Their sounds are played by each game when the effect arrives (Game/SentryNovaSoundBank.cs), not as Sfx: the Sfx enum
    /// is a byte and nearly full.
    public partial class Game
    {
        const float TurretTime = 10f;  // how long the Turret ability's Sentry stays
        public const float NovaFxTime = 1.1f, NovaShotSpeed = 480f, NovaWind = 0.1f, NovaSpin = 0.6f;
        public const float SentryDeploy = 0.5f, SentryLand = 0.16f, SentryDropFx = 0.75f, SentryFoldFx = 0.7f;
        public static readonly Rgba NovaColor = new Rgba(0.95f, 0.8f, 1f), SentryColor = new Rgba(0.6f, 0.95f, 1f);

        void CastNova(Player p, Stats s, bool cap)
        {
            int shots = cap ? 48 : 24;
            novaRuns.Add(new NovaRun { Owner = p.Id, Shots = shots, Aim = p.Aim, Dmg = 22f * castPower });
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

        void CastTurret(Player p, bool cap)
        {
            if (cap)
            {
                DropSentry(p, true);
                DropSentry(p, false);
            }
            else
                DropSentry(p, true);
        }

        void DropSentry(Player p, bool loud)
        {
            V2 at = ClampToArena(SentryPlace(p, loud ? 1 : 2), 13f);
            var m = SpawnMinion(MinionKind.Turret, p, at, TurretTime);
            m.Aim = p.Aim;
            m.Cd = SentryDeploy;  // (not before it's on its legs)
            m.Stacks = loud ? 1 : 2;  // (replicated: it walks, and on which side of you)
            BroadcastFx(FxKind.Sentry, at, new V2(loud ? 0f : 2f, p.Aim), SentryColor, p.Id, SentryDropFx, Sfx.None);  // (2: the mastered second one, which lands silently)
        }

        public const float SentryHeel = 60f, SentrySlack = 16f, SentryRun = 420f;  // px beside you, px it lets you wander, px a second flat out

        /// At your heel, on its side of you.
        static V2 SentryPlace(Player p, int side) => p.Pos + V2.FromAngle(p.Aim + (side == 1 ? 1f : -1f) * MathX.Pi * 0.6f) * SentryHeel;

        /// Host, each tick for the card's turret once it has stood up: at your heel, its guns on whoever is near. (Brood Mother's stand where they are.)
        void SentryFollows(Minion m, Player owner, float dt)
        {
            if (m.Stacks == 0 || m.Duration - m.T < SentryDeploy)
                return;
            V2 to = SentryPlace(owner, m.Stacks) - m.Pos;
            float d = to.Length;
            if (d > SentrySlack)
                m.Pos += to / d * Math.Min(d - SentrySlack, Math.Min(SentryRun, 90f + 5f * d) * dt);
        }

        /// A turret's time ran out (TickMinions): it powers down and folds away.
        void SentryFolds(Minion m)
        {
            BroadcastFx(FxKind.Sentry, m.Pos, new V2(1f, m.Aim), SentryColor, m.Owner, SentryFoldFx, Sfx.None);
        }
    }
}
