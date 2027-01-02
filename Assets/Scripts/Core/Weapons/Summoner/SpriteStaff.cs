using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Sprite Staff (Healer Summoner). Fire: a firefly that seeds the enemy it hits and hops on to more (FireflyHops); a seeded enemy that dies
    /// frees a healing sprite. Alt, Bloom: every enemy you seeded pops at once for BloomDamage and frees its sprite. The Sprites' own numbers: SpriteMinion below.
    public partial class Game
    {
        /// Its entry (SummonerWeapons, Summoner.cs): its numbers, its place in the lobby and its text.
        static WeaponDef SpriteStaffDef() => new WeaponDef
        {
            Damage = 7f, FireInterval = 0.5f, Speed = 540f, Life = 1.25f, CompanionCount = 2,
            Id = WeaponId.SpriteStaff, Kit = Kit.Summoner, Role = Role.Healer, Choice = 0, Sound = Sfx.SpriteShot, Companion = MinionKind.Sprite,
            BotAlt = SpriteStaffBotAlt,
            Range = (g, p, w, x) => p.Def.BodyR + w.Speed * w.Life * (1f + w.Grow * x) * p.Stats.ShotSpeedMult * FlutterGain,
            Name = "Sprite Staff",
            Desc = "Primary Fire: A sprite flutters to an enemy like a butterfly, seeds it and hops on; sprites heal whoever is hurt.\n\nAlternative Fire: Bloom, every seeded enemy pops at once, each freeing a healing sprite.",
            ExtraDesc = "+1 Sprite",
        };

        /// Its upgrade card (SummonerCards, Summoner.cs).
        static UpgradeDef SpriteStaffCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.SpriteStaff }, MaxStacks = 2, Name = "Wildfire Seeds", Desc = "The Sprite Staff's firefly hops to 1 more enemy, and its sprites heal 20% more",
            Apply = s => { s.FireflyHopBonus += 1; s.StaffSpriteHealMult += 0.2f; } };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef SpriteMinion() => new MinionDef { Name = "Sprite", Radius = 6f, Sides = 4, Color = new Rgba(0.5f, 1f, 0.6f), Move = MinionMove.FollowHurt, Speed = 220f,
            Attack = MinionAttack.Heal, HealRate = 5f, Range = 60f };

        public const int FireflyHops = 2;  // a firefly hops this many times: three enemies seeded from one shot
        public const float FireflyReach = 300f, FireflySpeed = 860f;
        public const float SeedTime = 4f, SpriteFreed = 6f;
        public const int FreedCap = 4;
        public const float FlutterSeek = 260f;     // a sprite picks the nearest enemy this close ahead of it (within FlutterCone of its course)
        public const float FlutterCone = 1.3f;
        public const float FlutterTurn = 7f;       // how fast its course swings round to its enemy (radians a second)
        public const float FlutterSwing = 0.85f;   // its weave either side of its course (radians), easing off as it closes in
        public const float FlutterGain = 0.92f;    // the weave covers this much of a straight flight's ground (the aim line, WeaponDef.Range)
        public const float BloomCd = 6f, BloomDamage = 12f, BloomFxT = 0.8f;
        public static readonly Rgba BloomColor = new Rgba(0.62f, 1f, 0.45f);

        /// Fire: a firefly, which seeds the enemy it hits, then hops on to the nearest enemy that isn't seeded (FireflyHop).
        void FireSpriteStaff(Player p, float aim, V2 dir, V2 muzzle, float dmg)
        {
            var w = p.Weapon;
            var fly = SpawnBullet(Defs.FireflyShot, muzzle, dir * w.Speed, 0f, w.Life, w.Damage * dmg, p.Id);
            fly.Hops = FireflyHops + p.Stats.FireflyHopBonus;  // (Wildfire Seeds: one more)
            fly.Course = aim;  // it flutters along your aim until an enemy is near (SteerFirefly)
        }

        /// A seed (or firefly) hit something: it sticks in the enemy, which a kill then turns into a freed sprite.
        void SeedHit(Bullet b, Enemy e)
        {
            Player p;
            if (b.Kind != Defs.SeedShot && b.Kind != Defs.FireflyShot || !Players.TryGetValue(b.Owner, out p))
                return;
            if (p.Weapon.Id == WeaponId.SpriteStaff)
            {
                e.SeededBy = p.Id;
                e.SeededT = SeedTime;
            }
        }

        /// A firefly landed: it carries on to the nearest enemy that isn't seeded yet (hops left in b.Hops), so one shot can
        /// seed three. Nothing to hop to (everything near is seeded, or dead): it ends there.
        void FireflyHop(Bullet b)
        {
            Player owner;
            if (!Players.TryGetValue(b.Owner, out owner))
                return;
            Enemy next = null;
            float bestD = FireflyReach * FireflyReach;
            foreach (var e in AllFoes(by: b.Owner))
            {
                if (e.Id == b.LastHit || !Targetable(e) || e.Def.Xp == 0 || e.SeededT > 0f && e.SeededBy == b.Owner)
                    continue;
                float d = e.Pos.DistanceSq(b.Pos);
                if (d < bestD)
                {
                    next = e;
                    bestD = d;
                }
            }
            if (next == null)
                return;
            V2 to = next.Pos - b.Pos;
            float dist = to.Length;
            if (dist < 1f)
                return;
            // SpawnBullet applies Velocity Rounds and Homing Rounds' cost again, so hand it the base speed and the uncosted damage.
            var hop = SpawnBullet(Defs.FireflyShot, b.Pos, to / dist * (FireflySpeed / owner.Stats.ShotSpeedMult), 0f, dist / FireflySpeed * 1.4f + 0.25f, b.Dmg / Math.Max(0.01f, HomingCost(owner)), b.Owner);
            hop.LastHit = b.LastHit;
            hop.Hops = b.Hops - 1;
            hop.HomeOn = next.Id;
            hop.Course = to.Angle;
        }

        /// Host, every tick: a Sprite Staff sprite flies like a butterfly. Its course turns toward its enemy (the nearest one
        /// ahead, picked as it goes), and its heading swings either side of that course in an uneven weave while its speed
        /// pulses with each wingbeat; close in, the weave dies down so it lands. b.Pulled: the host sends its course.
        void SteerFirefly(Bullet b, float dt)
        {
            if (!IsHost)
                return;
            b.Pulled = true;
            if (b.SbAge == 0f)
                b.FlySpeed = b.Vel.Length;  // (with Velocity Rounds in)
            b.SbAge += dt;
            Enemy e;
            if (b.HomeOn == 0 || !TryFoe(b.HomeOn, out e) || !Targetable(e))
            {
                e = null;
                float bestD = FlutterSeek * FlutterSeek;
                foreach (var f in AllFoes(by: b.Owner))
                {
                    if (f.Id == b.LastHit || !Targetable(f) || f.Def.Xp == 0)
                        continue;
                    V2 to = f.Pos - b.Pos;
                    float d = to.LengthSq;
                    if (d < bestD && Math.Abs(MathX.WrapPi(to.Angle - b.Course)) < FlutterCone)
                    {
                        e = f;
                        bestD = d;
                    }
                }
                b.HomeOn = e != null ? e.Id : 0;
            }
            float close = 1f;
            if (e != null)
            {
                V2 to = e.Pos - b.Pos;
                float turn = FlutterTurn * dt, diff = MathX.WrapPi(to.Angle - b.Course);
                b.Course += Math.Max(-turn, Math.Min(turn, diff));
                close = MathX.Clamp01((to.Length - e.Radius) / 90f);  // the weave fades over the last 90 px
            }
            float ph = b.Id * 1.7f, age = b.SbAge;
            float swing = FlutterSwing * close * (float)(Math.Sin(age * 9f + ph) + 0.4 * Math.Sin(age * 23f + ph * 2.3f)) / 1.4f;
            float beat = 0.8f + 0.35f * (float)Math.Abs(Math.Sin(age * 14f + ph));  // a burst on each wingbeat
            b.Vel = V2.FromAngle(b.Course + swing) * (b.FlySpeed * beat);
        }

        /// A seeded enemy died: a sprite springs from it, healing whoever is hurt for a while.
        void SeededKill(Enemy e)
        {
            Player p;
            if (e.SeededT <= 0f || !Players.TryGetValue(e.SeededBy, out p) || p.Downed)
                return;
            int freed = 0;
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.Sprite && !m.Companion)
                    freed++;
            if (freed < FreedCap)
                SpawnMinion(MinionKind.Sprite, p, e.Pos, SpriteFreed);
        }

        void HostBloom(Player p)
        {
            if (hostClock < p.BloomReadyAt)
                return;
            p.BloomReadyAt = hostClock + BloomCd;
            var seeded = new List<Enemy>();
            foreach (var e in Enemies.Values)
                if (e.SeededT > 0f && e.SeededBy == p.Id && e.Hp > 0f)
                    seeded.Add(e);
            float dmg = BloomDamage * p.Stats.DmgMult;
            foreach (var e in seeded)
            {
                SeededKill(e);  // a sprite springs out, as a kill would free (up to FreedCap out)
                e.SeededT = 0f;  // (used up first, so a pop that kills doesn't free a second sprite)
                BroadcastFx(FxKind.SeedBloom, e.Pos, p.Pos, BloomColor, e.Radius, BloomFxT, Sfx.None);
                WeaponHurt(e, dmg, p.Id);
            }
            BroadcastFx(FxKind.SeedBloom, p.Pos, p.Pos, BloomColor, -1f, BloomFxT * 0.6f, Sfx.SpriteRise);  // the call: a ring of pollen off the staff
        }

        /// Bloom once a few enemies near are likely seeded and a teammate (or you) could use the sprites.
        static bool SpriteStaffBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            return g.Tap(g.bloomLocalCd <= 0f && v.Near >= 3 && v.Lowest != null && v.Lowest.Hp < v.Lowest.MaxHp * 0.85f, 1f);
        }
    }
}
