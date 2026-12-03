using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Warden's legendaries: the Stun Gun (a 2nd, 3rd or 4th ability that swaps your weapon for a six-shot stun
    /// gun, its cooldown starting once the shots are spent) and Warden's Guard (guards that follow you and fight,
    /// coming back a while after they fall).
    public partial class Game
    {
        public const int StunGunShots = 6, StunGunMasteredShots = 9;
        public const float StunBoltSpeed = 900f, StunBoltLife = 0.7f;  // it reaches 630 px
        const float StunGunInterval = 0.3f, StunBoltDamage = 15f, StunGunStun = 1.5f, StunBossSlow = 0.5f;
        public const float GuardRespawn = 15f;
        const float GuardLeash = 240f, GuardHurtEvery = 1f, GuardBaseHp = 150f, GuardHpPerWave = 15f;

        // --- Stun Gun ---------------------------------------------------------------------

        /// The Stun Gun, from the Warden's legendary card (2nd, 3rd or 4th only). (Upgrades.Abilities gathers it.)
        internal static readonly AbilityDef[] WardenAbilities =
        {
            new AbilityDef
            {
                Id = AbilityId.StunGun,
                Name = "Stun Gun", Icon = "stungun", Cooldown = 14f,
                Desc = "Your next shots are stun bolts.",
                Capstone = "Nine shots instead of six.",
                Bot = b => b.HaveTarget && b.TargetD < 560f,
            },
        };

        /// Cast: the weapon goes away and the stun gun comes out, loaded.
        void DrawStunGun(Player p, bool mastered)
        {
            p.StunShots = mastered ? StunGunMasteredShots : StunGunShots;
            p.FireCd = Math.Min(p.FireCd, 0.1f);
            p.BowRelease = 0f;
            BroadcastFx(FxKind.Ring, p.Pos, Defs.BulletColor(Defs.StunBolt), 40f, 0.3f, Sfx.StunGunDraw);
        }

        /// While the gun is out its slot's cooldown waits (TickSlots); it starts with the last shot.
        static bool StunHeld(Player p, AbilitySlot s) => s.Id == AbilityId.StunGun && p.StunShots > 0;

        /// Host, from TickPlayers while the gun is out: a bolt per trigger pull, at its own pace.
        void TickStunGun(Player p)
        {
            p.BowRelease = 0f;  // a bow draw let go meanwhile doesn't fire later
            if (!p.Firing || p.ParryActive || p.FireCd > 0f || State == MatchState.GameOver)
                return;
            p.FireCd = StunGunInterval / FireRate(p);
            V2 dir = V2.FromAngle(p.Aim);
            firingWeapon = true;  // it's your gun for now: weapon mods and legendaries ride its bolts
            shotSfx = Sfx.StunGunBolt;
            SpawnBullet(Defs.StunBolt, p.Pos + dir * p.Def.BodyR, dir * StunBoltSpeed, 0f, StunBoltLife, StunBoltDamage * p.Stats.DmgMult, p.Id);
            shotSfx = null;
            firingWeapon = false;
            p.StunShots--;
            if (p.StunShots == 0)
                p.FireCd = Math.Max(p.FireCd, 0.25f);  // a beat before the weapon is back in hand
        }

        /// A stun bolt landing (OnBulletHit): regular enemies are stunned, bosses slowed.
        void StunBoltHit(Bullet b, Enemy e)
        {
            if (b.Kind != Defs.StunBolt)
                return;
            if (e.Def.IsBoss)
            {
                Slow(e, StunGunStun, 1f - StunBossSlow);
            }
            else
            {
                Hold(e, StunGunStun);
            }
        }

        /// How far the stun gun reaches (WeaponRange, while it's out).
        float StunGunRange(Player p) => p.Def.BodyR + StunBoltSpeed * StunBoltLife * p.Stats.ShotSpeedMult;

        // --- Warden's Guard ---------------------------------------------------------------

        /// Host, from TickMinions: keep each player's guards up, one stack each; a fallen one comes back after
        /// GuardRespawn seconds.
        void TickGuards(Player p, float dt)
        {
            int want = p.Stats.Guards, have = 0;
            Minion surplus = null;
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.WardenGuard)
                {
                    have++;
                    surplus = m;
                }
            if (have > want && surplus != null)
                Minions.Remove(surplus.Id);  // a dev tool took the upgrade away
            if (have >= want)
                return;
            p.GuardCd -= dt;
            if (p.GuardCd > 0f)
                return;
            var g = SpawnMinion(MinionKind.WardenGuard, p, p.Pos + RandDir() * 40f, -1f, true);
            g.MaxHp = g.Hp = GuardBaseHp + GuardHpPerWave * Wave;
            g.Ang = MathX.Tau * have / Math.Max(1, want);  // where it stands beside you
            p.GuardCd = 0.5f;  // the next one (several stacks) steps in shortly after
            BroadcastFx(FxKind.Ring, g.Pos, g.Def.Color, 30f, 0.3f, Sfx.Summon);
        }

        /// A guard's movement: it goes for enemies near you (never far from you), else walks at your side.
        Enemy MoveGuard(Minion m, Player owner, float speed, float dt)
        {
            Enemy target = null;
            target = NearestInLeash(m.Pos, owner.Pos, GuardLeash, by: owner.Id);
            V2 goal = target != null ? target.Pos : BesideOwner(owner, 45f, m.Ang);
            V2 to = goal - m.Pos;
            float stop = target != null ? target.Radius + m.Def.Radius : 4f;
            if (to.Length > stop)
                m.Pos += to.Normalized() * Math.Min(speed * dt, to.Length - stop);
            if (to.Length > 1f)
                m.Aim = to.Angle;
            return target;
        }

        /// Minions with health that enemies can hurt: Warden's Guards and Force Pact thralls (ForcePact.cs).
        static bool HasHealth(Minion m) => m.Kind == MinionKind.WardenGuard || m.Kind == MinionKind.Thrall || IsBot(m.Kind) || m.Kind == MinionKind.Octopus || m.Kind == MinionKind.Spider && m.Companion || m.Kind == MinionKind.SkeletonGuard;  // (the Calling spider, Callings.cs; and the Engineer's robots, EngineerBots.cs, and Octopus Familiar's octopus, OctopusFamiliar.cs)

        /// Damage to a guard (or a thrall); at zero it falls, and a guard's owner has the next one on the way.
        void HurtGuard(Minion m, float dmg)
        {
            if (m.Hp <= 0f || !Minions.ContainsKey(m.Id))
                return;
            m.Hp -= dmg;
            if (m.Hp > 0f)
                return;
            if (m.Kind == MinionKind.Octopus)
            {
                OctoGone(m);  // broken: it bursts into ink (OctopusFamiliar.cs)
                return;
            }
            Minions.Remove(m.Id);
            Player owner;
            if (m.Kind == MinionKind.SkeletonGuard)
            {
                BoneFallen(m);  // a Bone Guard skeleton or the Colossus falls apart (BoneGuard.cs)
                return;
            }
            if (m.Kind == MinionKind.WardenGuard && Players.TryGetValue(m.Owner, out owner))
                owner.GuardCd = GuardRespawn;
            else if (m.Kind == MinionKind.Spider && Players.TryGetValue(m.Owner, out owner))
                SpiderFallen(m, owner);  // Callings.cs
            else if (IsBot(m.Kind))
            {
                BotFallen(m);  // EngineerBots.cs
                return;
            }
            else if (m.Kind == MinionKind.Thrall && Players.TryGetValue(m.Owner, out owner))
            {
                ThrallFallen(m, owner);  // ForcePact.cs
                return;
            }
            BroadcastFx(FxKind.Boom, m.Pos, m.Def.Color, 30f, 0.35f, Sfx.Hit);
        }

        /// Collide: an enemy bullet that hits a guard stops there and hurts it. Bosses' red aimed shots fly past.
        bool GuardStopsBullet(Bullet b)
        {
            if (Defs.Unblockable(b.Kind))
                return false;
            foreach (var m in Minions.Values)
                if (HasHealth(m) && b.Pos.CloserThan(m.Pos, MinionRadius(m) + b.Radius))  // its body, from any side
                {
                    HurtGuard(m, b.Dmg);
                    return true;
                }
            return false;
        }

        readonly List<Minion> guardsHit = new List<Minion>();

        /// Enemy contact (TickEnemies): enemies touching a guard hurt it, at most every GuardHurtEvery seconds each.
        void GuardContact(Enemy e, float contact)
        {
            guardsHit.Clear();
            foreach (var m in Minions.Values)
                if (HasHealth(m) && m.HurtT <= 0f && m.Pos.CloserThan(e.Pos, e.Radius + MinionRadius(m) + 4f))  // it stands right up against what it fights
                    guardsHit.Add(m);
            foreach (var m in guardsHit)
            {
                m.HurtT = GuardHurtEvery;
                HurtGuard(m, contact);
            }
        }

        // --- Searchlight ------------------------------------------------------------------

        public const float SearchRadius = 110f, SearchWideRadius = 140f, SearchSpeed = 1100f;
        const float SearchMark = 0.25f, SearchBigMark = 0.4f, SearchLock = 2f, SearchStun = 1f, SearchRest = 3f, SearchBossSlow = 0.4f;

        /// How wide a player's light is: 110 px, 140 px from the second stack.
        public static float SearchlightRadius(Player p) => p.Stats.Searchlight >= 2 ? SearchWideRadius : SearchRadius;

        static float SearchlightMark(Player p) => p.Stats.Searchlight >= 3 ? SearchBigMark : SearchMark;

        /// Is this enemy in that player's light? (Its middle has to be inside, with a little of its body.)
        static bool Lit(Player p, V2 pos, float radius) => p.Stats.Searchlight > 0 && !p.Downed && pos.CloserThan(p.LightPos, SearchlightRadius(p) + radius * 0.5f);

        /// HurtEnemy: an enemy in anyone's light takes more damage from every player (the strongest light counts).
        float LitMult(Enemy e)
        {
            float best = 0f;
            foreach (var p in Players.Values)
                if (Lit(p, e.Pos, e.Radius))
                    best = Math.Max(best, SearchlightMark(p));
            return 1f + best;
        }

        /// Host: each light chases its owner's cursor; an enemy held in a light for SearchLock seconds is stunned
        /// (bosses slowed), then can't be locked again for SearchRest seconds.
        void TickSearchlights(float dt)
        {
            bool any = false;
            foreach (var p in Players.Values)
                if (p.Stats.Searchlight > 0)
                {
                    any = true;
                    p.LightPos += (p.AimAt - p.LightPos).LimitLength(SearchSpeed * dt);
                }
            if (!any)
                return;
            foreach (var e in Enemies.Values)
            {
                if (!Targetable(e))
                    continue;
                if (e.LitT < 0f)
                {
                    e.LitT = Math.Min(0f, e.LitT + dt);  // resting after a lock
                    continue;
                }
                bool lit = false;
                foreach (var p in Players.Values)
                    lit |= Lit(p, e.Pos, e.Radius);
                e.LitT = lit ? e.LitT + dt : Math.Max(0f, e.LitT - dt * 2f);
                if (e.LitT < SearchLock)
                    continue;
                e.LitT = -SearchRest;
                if (e.Def.IsBoss)
                {
                    Slow(e, SearchStun, 1f - SearchBossSlow);
                }
                else
                {
                    Hold(e, SearchStun);
                }
                BroadcastFx(FxKind.Ring, e.Pos, new Rgba(1f, 0.95f, 0.78f), e.Radius + 26f, 0.4f, Sfx.SpellZap);
            }
        }

        /// Every screen: where to draw each light. Your own chases your cursor here just as the host's copy does (so it
        /// doesn't wait on snapshots); others chase where the host has them.
        public void StepLightDisplay(float dt)
        {
            foreach (var p in Players.Values)
            {
                if (p.Stats.Searchlight <= 0)
                    continue;
                V2 goal = p.Id == MyId ? p.AimAt : p.LightPos;
                if (p.LightDisp.IsZero)
                    p.LightDisp = goal;
                p.LightDisp += (goal - p.LightDisp).LimitLength(SearchSpeed * dt);
            }
        }
    }
}
