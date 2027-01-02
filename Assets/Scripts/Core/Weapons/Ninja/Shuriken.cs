using System;
using System.Collections.Generic;

namespace Arena
{
    /// The DPS Ninja's Shuriken, Fire: Skipping Stars (Docs/ShurikenRework.md, the owner's pick "skip"; the Alt is GreatStar.cs).
    ///   - One heavy star a throw (Defs.SkipStar): the first enemy takes the weapon's damage, then it skips SkipStarSkips times to the nearest enemy
    ///     within SkipStarReach, one it hasn't hit before one it has, SkipStarShare of the damage a skip. With nobody in reach it flips off into the air.
    ///   - Every third throw in a row (SkipStarRest without one starts over) is two stars out of a leap (Defs.SkipStarTwin), SkipTwinSkips skips each, that fly
    ///     home afterwards. Skips they have left over are cuts on the way home, so a lone enemy is cut going and coming.
    ///   - An extra projectile is SkipExtraSkips more skips and SkipExtra harder; Barbed Stars is one more skip and harder skips.
    ///   - Host only: the chain (StarSkips) lives here and the host steers the bullet (Pulled: Msg.Steer keeps every copy on course), as with the Dragon
    ///     Fang. Each hit is FxKind.StarHit, each star caught FxKind.StarCatch (Game/Views/Models/StarMoves.cs draws them).
    public partial class Game
    {
        /// Its entry (NinjaWeapons, Ninja.cs): its numbers, its place in the lobby and its text.
        static WeaponDef ShurikenDef() => new WeaponDef
        {
            Damage = 24f, FireInterval = 0.35f, Speed = 780f, Life = 0.7f,
            Id = WeaponId.Shuriken, Kit = Kit.Ninja, Role = Role.Dps, Choice = 0, Sound = Sfx.ShurikenThrow,
            Name = "Shuriken",
            Desc = "Primary Fire: A heavy star that skips from enemy to enemy. Every third throw is two that fly back to you.\n\nAlternative Fire: Switch to a huge star: draw a route and ride it there and back, cutting and throwing enemies aside.",
            ExtraDesc = "every star skips twice more and hits 25% harder",
        };

        /// Its upgrade card (NinjaCards, Ninja.cs).
        static UpgradeDef ShurikenCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Shuriken }, MaxStacks = 2, Name = "Barbed Stars", Desc = "Every star skips once more, and its skips hit 40% harder",
            Apply = s => { s.StarSkips++; s.StarSkipMult += 0.4f; } };

        public const int SkipStarSkips = 3, SkipTwinSkips = 5, SkipExtraSkips = 2;
        public const float SkipStarReach = 220f, SkipStarShare = 0.5f, SkipExtra = 0.25f, SkipStarRest = 1.2f;
        public const float SkipTwinSpread = 0.16f, SkipTwinPast = 0.09f;  // rad between the two; s a star flies on past its last enemy before it turns home
        public const float SkipStarPush = 9f, SkipStarSeek = 0.9f, SkipStarFxTime = 0.7f;
        /// FxKind.StarHit's Pos2.Y: a star's first hit, a skip, its last (it flips off into the air); the ride's, on the way out and home.
        public const int StarHitFirst = 0, StarHitSkip = 1, StarHitLast = 2, StarHitRide = 3, StarHitRideHome = 4;
        /// FxKind.StarCatch's Pos2.Y: a skipping star, the Great Star.
        public const int StarCatchSmall = 0, StarCatchBig = 1;

        class StarSkips
        {
            public int Owner, Left, Target;
            public bool Twin, Home, Skipped;
            public float Share, Past;  // a skip's share of the throw's damage; s until it turns home
            public readonly HashSet<int> Hit = new HashSet<int>();
        }

        readonly Dictionary<int, StarSkips> starSkips = new Dictionary<int, StarSkips>();  // host: bullet id -> its chain
        readonly List<int> skipGone = new List<int>();

        public static bool IsSkipStar(byte kind) => kind == Defs.SkipStar || kind == Defs.SkipStarTwin;

        /// Host: how often one of this player's stars skips after its first hit.
        public static int StarSkipsOf(Player p, bool twin, int extra) => (twin ? SkipTwinSkips : SkipStarSkips) + SkipExtraSkips * extra + p.Stats.StarSkips;

        /// The Shuriken's Fire (FireNinjaWeapon).
        void ThrowSkipStars(Player p, float aim, V2 muzzle, float dmg, int extra)
        {
            if (p.StarIdle > 0.05f)  // (not Barrage's others, out with the first)
                p.StarStep = (byte)(p.StarIdle > SkipStarRest ? 0 : (p.StarStep + 1) % 3);
            p.StarIdle = 0f;
            bool twin = p.StarStep == 2;
            var w = p.Weapon;
            for (int i = 0; i < (twin ? 2 : 1); i++)
            {
                float a = twin ? aim + (i - 0.5f) * SkipTwinSpread : aim;
                var b = SpawnBullet(twin ? Defs.SkipStarTwin : Defs.SkipStar, muzzle, V2.FromAngle(a) * w.Speed, 0f, w.Life, w.Damage * dmg * (1f + SkipExtra * extra), p.Id);
                b.Pierce = 99;  // (its chain says when it's done)
                b.Pulled = true;  // (the host steers it: SendSteer)
                starSkips[b.Id] = new StarSkips { Owner = p.Id, Twin = twin, Left = StarSkipsOf(p, twin, extra), Share = SkipStarShare * p.Stats.StarSkipMult };
            }
        }

        /// The next enemy for a star at `from`: the nearest it hasn't hit yet, else the nearest but the last one.
        Enemy SkipNext(V2 from, StarSkips f, int last)
        {
            Enemy fresh = null, again = null;
            float freshD = float.MaxValue, againD = float.MaxValue;
            foreach (var e in FoesInCircle(from, SkipStarReach, by: f.Owner))
            {
                if (e.Id == last || !Targetable(e) || e.Def.Xp == 0)
                    continue;
                float d = from.DistanceSq(e.Pos);
                if (!f.Hit.Contains(e.Id))
                {
                    if (d < freshD) { fresh = e; freshD = d; }
                }
                else if (d < againD) { again = e; againD = d; }
            }
            return fresh ?? again;
        }

        /// Host, every tick before bullets move (PrepareNinjaBullets): each star that has hit flies at its next enemy, or home into the hand.
        void TickSkipStars(float dt)
        {
            if (!IsHost)
                return;
            foreach (var p in Players.Values)
                p.StarIdle += dt;
            if (starSkips.Count == 0)
                return;
            skipGone.Clear();
            foreach (var kv in starSkips)
            {
                var f = kv.Value;
                Bullet b;
                Player p;
                if (!Bullets.TryGetValue(kv.Key, out b))
                {
                    skipGone.Add(kv.Key);
                    continue;
                }
                b.PrevHit = 0;  // (it may go back to the one before)
                b.Within = null;
                if (f.Hit.Count == 0)
                    continue;  // (the first flight goes straight)
                float speed = Math.Max(b.Vel.Length, 1f);
                if (f.Home)
                {
                    b.Life = SkipStarSeek;
                    if ((f.Past -= dt) > 0f)
                        continue;
                    b.LastHit = -1;  // (the last one too: SkipsOver says who has had its cut)
                    if (!Players.TryGetValue(f.Owner, out p) || p.Downed)
                    {
                        b.Life = 0f;
                        continue;
                    }
                    V2 home = p.Pos - b.Pos;
                    if (home.Length < p.Def.BodyR + b.Radius + speed * dt)
                    {
                        BroadcastFx(FxKind.StarCatch, p.Pos, new V2(p.Id, StarCatchSmall), Defs.BulletColor(b.Kind), home.Angle + MathX.Pi, SkipStarFxTime, Sfx.ShurikenCatch);
                        KillBullet(b.Id);
                        skipGone.Add(kv.Key);
                        continue;
                    }
                    b.Vel = home.Normalized() * speed;
                    continue;
                }
                Enemy e;
                if (f.Target != 0 && (!TryFoe(f.Target, out e) || !Targetable(e)))
                {
                    var next = SkipNext(b.Pos, f, b.LastHit);  // it died or went away: the next one in reach of here
                    f.Target = next != null ? next.Id : 0;
                    if (next == null)
                    {
                        SkipsDone(b, f);
                        continue;
                    }
                }
                if (TryFoe(f.Target, out e) && !(e.Pos - b.Pos).IsZero)
                    b.Vel = (e.Pos - b.Pos).Normalized() * speed;
            }
            foreach (int id in skipGone)
                starSkips.Remove(id);
        }

        /// Nobody left to skip to: one of the two flies on a little and turns home, the single one is gone.
        void SkipsDone(Bullet b, StarSkips f)
        {
            f.Target = 0;
            if (!f.Twin)
            {
                b.Life = 0f;  // (gone at the next move)
                return;
            }
            f.Home = true;
            f.Past = SkipTwinPast;
            f.Hit.Clear();
            f.Hit.Add(0);  // (it has hit: no longer on its first flight)
            b.Life = SkipStarSeek;
        }

        /// Host, from PlayerShotHits: this star passes over that enemy: it's on its way to another, or home with no cuts left.
        bool SkipsOver(Bullet b, Enemy e)
        {
            StarSkips f;
            return IsSkipStar(b.Kind) && starSkips.TryGetValue(b.Id, out f) && (f.Home ? f.Past > 0f || f.Left <= 0 || f.Hit.Contains(e.Id) : f.Target != e.Id && f.Hit.Contains(e.Id));
        }

        /// Host, from ShotLands: a star hit. The rest of its hits are skips, and it goes on to the next enemy.
        void StarSkipped(Bullet b, Enemy e)
        {
            StarSkips f;
            if (!IsSkipStar(b.Kind) || !starSkips.TryGetValue(b.Id, out f))
                return;
            int what = f.Skipped ? StarHitSkip : StarHitFirst;
            V2 way = b.Vel.Normalized();
            b.Pierce = 99;
            if (!f.Skipped)
            {
                f.Skipped = true;
                b.Dmg *= f.Share;
                b.Homing = 0f;  // (from here on it picks its own way, Homing Rounds or not)
            }
            else
                f.Left--;
            f.Hit.Add(e.Id);
            if (Heavy(e) || !StaysDown(e))
                PushFoe(e, way * SkipStarPush);
            if (!f.Home)
            {
                var next = f.Left > 0 ? SkipNext(e.Pos, f, e.Id) : null;
                if (next != null)
                {
                    f.Target = next.Id;
                    b.Life = SkipStarSeek;
                    if (!(next.Pos - b.Pos).IsZero)
                        b.Vel = (next.Pos - b.Pos).Normalized() * b.Vel.Length;
                }
                else
                {
                    if (!f.Twin)
                        what = StarHitLast;
                    SkipsDone(b, f);
                }
            }
            BroadcastFx(FxKind.StarHit, e.Pos, new V2(b.Owner, what), Defs.BulletColor(b.Kind), way.Angle, SkipStarFxTime, Sfx.ShurikenSkip);
        }
    }
}
