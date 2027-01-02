using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Riot Repeater, the Tank Soldier's third gun (Docs/RiotRepeaterRework.md).
    ///   - Fire, Lever Action: one fat rubber ball at a time (Defs.RubberBall). It bounces off whoever it hits to the nearest enemy within RicochetReach it
    ///     hasn't hit yet, RubberBounces of them (Crowd Control and Ricochet: one more a stack), for RubberBounceShare of the first hit each. Every hit
    ///     suppresses (SuppressHit). An extra projectile: one more ball right behind the first, then a longer pause (FirePlayer).
    ///   - Alt, Beanbag (Msg.WeaponDash, WeaponAlt.Beanbag): a fat shell loaded by hand for BagLoad s (no other shot meanwhile), then a bag (Defs.Beanbag) along
    ///     your aim at that moment: BagDamage to the one it hits, which flies BagFar px bowling over whoever it runs into (BagBowl each), and you slide
    ///     BagBack px the other way (your own game: LocalBagKick). One it kills flies on and dies where it comes down (AmmoKick.Dead, OutOfAmmo.cs). Heavies, bosses and
    ///     what never moves take the damage and stay where they are. Cooldown BagCd from the press; a stun, going down or another weapon stops the loading.
    /// Replicated: Player.BagT (s left of the move, 0 not in it). Drawn in Game/Views/Models/RiotMoves.cs.
    public partial class Game
    {
        /// Its entry (SoldierWeapons, Soldier.cs): its numbers, its place in the lobby and its text.
        static WeaponDef RiotRepeaterDef() => new WeaponDef
        {
            Damage = 36f, FireInterval = 0.6f, Speed = 640f, Life = 0.75f,
            Id = WeaponId.RiotRepeater, Kit = Kit.Soldier, Role = Role.Tank, Choice = 2, Sound = Sfx.RiotBall,
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireRiot(p, aim, muzzle, dmg),
            BotAlt = RiotRepeaterBotAlt,
            Name = "Riot Repeater",
            Desc = "Primary Fire: Rubber balls that bounce to two more enemies. Whoever they hit shoots slower.\n\nAlternative Fire: Load a beanbag that sends an enemy flying into the others.",
            ExtraDesc = "+1 rubber ball right behind the first, then a longer pause",
        };

        /// Its upgrade card (SoldierCards, Soldier.cs).
        static UpgradeDef RiotRepeaterCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.RiotRepeater }, MaxStacks = 2, Name = "Crowd Control", Desc = "Riot Repeater suppression builds 50% faster, and its rubber balls bounce to 1 more enemy",
            Apply = s => { s.SuppressMult += 0.5f; s.RubberBounceBonus += 1; } };

        /// Riot Repeater: each rubber ball that hits slows how fast the enemy shoots by SuppressPerHit, up to SuppressMax (half
        /// that on bosses); it fades by SuppressFade a second. Shown from SuppressShown.
        public const float SuppressPerHit = 0.25f, SuppressMax = 0.5f, SuppressFade = 0.25f, SuppressShown = 0.15f;

        public const int RubberBounces = 2;
        public const float RubberBounceShare = 22f / 36f, RubberStray = 0.02f;
        public const float BagCd = 8f, BagLoad = 0.6f, BagRest = 0.45f, BagTime = BagLoad + BagRest;
        public const float BagDamage = 110f, BagBowl = 30f, BagSpeed = 760f, BagLife = 0.45f;
        public const float BagFar = 200f, BagFlight = 0.45f, BagAir = 0.55f, BagStun = 0.6f, BagBack = 40f, BagBackTime = 0.16f;

        /// The Riot Repeater's Fire: one rubber ball.
        void FireRiot(Player p, float aim, V2 muzzle, float dmg)
        {
            var w = p.Weapon;
            var b = SpawnBullet(Defs.RubberBall, muzzle, V2.FromAngle(aim + Rand(-RubberStray, RubberStray)) * w.Speed, 0f, w.Life, w.Damage * dmg, p.Id);
            b.Suppressive = true;
            b.Struck = new HashSet<int>();
            b.Bounces += RubberBounces + p.Stats.RubberBounceBonus;
        }

        /// A rubber ball off the enemy it has just hit, on to the next one (SpawnRicochets, Combat.cs).
        void RubberBounce(Bullet rb)
        {
            Enemy next = null;
            float best = RicochetReach * RicochetReach;
            foreach (var e in Enemies.Values)
            {
                if (rb.Struck.Contains(e.Id) || !Targetable(e) || e.Def.Xp == 0)
                    continue;
                float d = e.Pos.DistanceSq(rb.Pos);
                if (d < best)
                {
                    next = e;
                    best = d;
                }
            }
            if (next == null)
                return;
            shotSfx = Sfx.RiotBounce;
            var nb = SpawnSecondary(rb.Kind, rb.Pos, AwayFrom(next.Pos, rb.Pos, rb.Vel.Normalized()) * Math.Max(400f, rb.Vel.Length), 0.8f, rb.Dmg * (rb.Struck.Count == 1 ? RubberBounceShare : 1f), rb.Owner, rb.Homing);
            shotSfx = null;
            nb.LastHit = rb.LastHit;
            nb.Pierce = 0;
            nb.Bounces = rb.Bounces - 1;
            nb.Struck = rb.Struck;
            nb.Suppressive = rb.Suppressive;
            nb.WeaponDmg = rb.WeaponDmg;
        }

        // --- Beanbag ---

        float bagLocalCd;  // your own game: until Alt fires again (the host checks its own; a ring under your feet)
        public float BagLocalCd => bagLocalCd;

        /// Host: a player pressed Alt with the Riot Repeater.
        void HostBeanbag(Player p)
        {
            if (p.Weapon.Id != WeaponId.RiotRepeater || p.Downed || p.StunT > 0f || p.BagCd > 0f || State == MatchState.GameOver)
                return;
            p.BagCd = BagCd;
            p.BagT = BagTime;
            p.EchoLeft = 0;
            p.FireCd = Math.Max(p.FireCd, BagTime);
            BroadcastSound(Sfx.RiotBagLoad);
        }

        /// Host, every tick: the shell going in, and the bag out. (A parry holds the shot back till it's over.)
        void TickBeanbags(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.BagCd = Math.Max(0f, p.BagCd - dt);
                if (p.BagT <= 0f)
                    continue;
                if (p.Weapon.Id != WeaponId.RiotRepeater || p.Downed || p.StunT > 0f || State == MatchState.GameOver)
                {
                    p.BagT = 0f;
                    continue;
                }
                float was = p.BagT;
                p.BagT = Math.Max(0f, p.BagT - dt);
                if (was <= BagRest || p.BagT > BagRest)
                    continue;
                if (p.ParryActive)
                    p.BagT = BagRest + 0.001f;
                else
                    ShootBeanbag(p);
            }
        }

        void ShootBeanbag(Player p)
        {
            V2 dir = V2.FromAngle(p.Aim);
            string src = CreditTo("weapon");
            shotSfx = Sfx.RiotBag;
            SpawnBullet(Defs.Beanbag, p.Pos + dir * p.Def.BodyR, dir * BagSpeed, 0f, BagLife, BagDamage * p.Stats.DmgMult, p.Id);
            shotSfx = null;
            dmgSrc = src;
        }

        /// A beanbag hit `e` (OnBulletHit): off it goes.
        void BeanbagHit(Bullet b, Enemy e)
        {
            Player p;
            if (b.Kind != Defs.Beanbag || !Players.TryGetValue(b.Owner, out p))
                return;
            V2 dir = b.Vel.Normalized();
            AmmoHitCue(p, e, dir, AmmoFxBag, 0f);
            BroadcastSound(Sfx.RiotBagHit);
            Daze(e);
            bool dead = e.Hp <= 0f && e.Stand == null;
            if (dead)
                e.Hp = 1f;  // (it dies where it comes down)
            if (Skewerable(e))
                ThrowEnemy(p, e, dir, BagFar, BagFlight, BagAir, BagStun, BagBowl * p.Stats.DmgMult, dead);
            else if (dead)
                e.Hp = 0f;
            else
                RockBack(e, dir * BagFar);  // (only the ones too heavy to fly)
        }

        // --- Your own game: the shot shoves you back ---

        float bagSeen;

        /// Is the Beanbag's kick moving you? No dash streak for that (SoldierLooks.cs).
        public bool BagThrown => DashT > 0f && dashSpeed == BagBack / BagBackTime && Me != null && Me.Weapon.Id == WeaponId.RiotRepeater;

        /// Every tick (LocalWeaponAlt, Ninja.cs).
        void LocalBagKick(Player me)
        {
            float was = bagSeen;
            bagSeen = me.BagT;
            if (was <= BagRest || me.BagT > BagRest || me.BagT <= 0f || me.Weapon.Id != WeaponId.RiotRepeater || me.Downed || me.StunT > 0f || DashT > 0f || me.Parrying)
                return;
            V2 back = V2.FromAngle(me.Aim + MathX.Pi), to = ClampToArena(me.Pos + back * BagBack, me.Def.BodyR);
            if (VoidAt(to) >= 0)
                return;  // (not over an edge)
            DashDir = back;
            dashSpeed = BagBack / BagBackTime;
            DashT = to.DistanceTo(me.Pos) / dashSpeed;
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): whoever is close enough to be sure of, or the boss.
        static bool RiotRepeaterBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            return !late && v.ShootAt != null && v.InReach && v.ShootD < BagSpeed * BagLife * 0.75f && g.Tap(g.BagLocalCd <= 0f, 2f);
        }

        void SuppressHit(Bullet b, Enemy e)
        {
            if (b.Struck != null)
                b.Struck.Add(e.Id);  // (it doesn't bounce back to it: RubberBounce)
            if (b.Suppressive)
                e.Suppress = Math.Min(e.Def.IsBoss ? SuppressMax * 0.5f : SuppressMax, e.Suppress + SuppressPerHit * (Players.ContainsKey(b.Owner) ? Players[b.Owner].Stats.SuppressMult : 1f));  // (Crowd Control: faster)
        }
    }

    public partial class Player
    {
        public float BagT;   // Riot Repeater: s left of the Beanbag, 0 not in one (replicated; RiotRepeater.cs)
        public float BagCd;  // host: until the next
    }
}
