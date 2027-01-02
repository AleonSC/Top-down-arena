using System;

namespace Arena
{
    /// The Turret ability (AbilityId.Turret, a card's; MapTurret.cs is the one you buy and place on the map): a Sentry drops in beside you (one each side mastered), stands
    /// up, trots at your heel and shoots for TurretTime. `FxKind.Sentry` carries its drop and landing (Pos2 = (0, aim), 2 for a mastered second one,
    /// Radius = owner id, Dur = SentryDropFx) and its power-down when the time runs out (Pos2 = (1, aim), Dur = SentryFoldFx, from TickMinions).
    /// The model, its unfolding (the minion's first SentryDeploy seconds), tracking and recoil are drawn from the replicated Minion (T, Duration,
    /// Aim) and the turret's own shots (Game/SentryNovaLook.cs). Its sounds are played by each game when the effect arrives
    /// (Game/SentryNovaSoundBank.cs), not as Sfx: the Sfx enum is a byte and nearly full.
    public partial class Game
    {
        /// Its entry (SoldierAbilities, Soldier.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef TurretDef() => new AbilityDef
        {
            Id = AbilityId.Turret,
            Name = "Turret", Cooldown = 20f, Desc = "A turret on four legs keeps at your side and shoots for a while.",
            Capstone = "Two turrets, one each side.",
        };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef TurretMinion() => new MinionDef { Name = "Turret", Radius = 13f, Sides = 6, Color = new Rgba(0.6f, 0.95f, 1f), Move = MinionMove.Static,
            Attack = MinionAttack.Shoot, Interval = 0.25f, Damage = 9f, Range = 520f };

        const float TurretTime = 10f;  // how long the Turret ability's Sentry stays
        public const float SentryDeploy = 0.5f, SentryLand = 0.16f, SentryDropFx = 0.75f, SentryFoldFx = 0.7f;
        public static readonly Rgba SentryColor = new Rgba(0.6f, 0.95f, 1f);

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
