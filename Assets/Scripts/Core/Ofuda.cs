using System;
using System.Collections.Generic;

namespace Arena
{
    /// Paper Serpent, the Fire of the Healer Ninja's Ofuda (picked from Docs/OfudaRework.md): a ribbon of paper charms on a red cord, held.
    ///   - Hold: after SerpentWind the charms pour out of your hand behind a head that flies (the weapon's Speed) after your cursor, at most SerpentReachOf you and
    ///     never through a wall, until SerpentCharmsOf of them are out; from there the tail follows. At your cursor the head coils, round the enemy or ally there.
    ///   - Every weapon tick (FireInterval) each enemy within SerpentWide of it takes the weapon's damage, and each ally within SerpentHealWide heals SerpentHeal
    ///     a second (you half of that).
    ///   - Small enemy shots stop on it. Each takes the last charm off its tail; they come back SerpentMend a second.
    ///   - Led through a Torii Gate (ToriiGate.cs, the Alt), it hits and heals ToriiBoost harder for as long as that gate stands.
    /// Let go, a parry, a stun, going down or putting it away: it falls apart.
    /// On the wire: Player.Serpent's Charms (0: none) and Head; each screen lays the body behind the head itself (SerpentLay). Looks: Game/Views/Models/SerpentMoves.cs.
    public partial class Game
    {
        /// Its entry (NinjaWeapons, Ninja.cs): its numbers, its place in the lobby and its text.
        static WeaponDef OfudaDef() => new WeaponDef
        {
            Damage = 11f, FireInterval = 0.25f, Speed = 380f, BotRange = 260f,
            Id = WeaponId.Ofuda, Kit = Kit.Ninja, Role = Role.Healer, Choice = 2, Sound = Sfx.SerpentPour,
            Range = (g, p, w, x) => SerpentReachOf(p),
            BotAlt = OfudaBotAlt,
            Name = "Ofuda",
            Desc = "Primary Fire: Paper Serpent: hold to pour out a ribbon of charms that follows your cursor. It cuts every enemy along it, heals the allies it coils round, and stops small bullets at the cost of a charm each.\n\nAlternative Fire: Torii Gate: a gate rises ahead for 4 s. Enemy bullets burn on it, your side's shots (and the serpent) come through 40% stronger, and allies who walk through heal and speed up (9 s cooldown).",
            ExtraDesc = "+8 charms and +15% damage",
            AreaDesc = "the Paper Serpent cuts and heals 25% wider, and the Torii Gate is 25% wider",
            BarrageDesc = "+8 charms a stack",
        };

        /// Its upgrade card (NinjaCards, Ninja.cs).
        static UpgradeDef OfudaCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Ofuda }, MaxStacks = 2, Name = "Blessed Paper", Desc = "The Paper Serpent is 8 charms longer, the Torii Gate 25% wider, and both heal 30% more",
            Apply = s => { s.SerpentCharmBonus += 8; s.ToriiWidthMult += 0.25f; s.SerpentHealMult += 0.3f; } };

        public const float SerpentReach = 340f, SerpentGap = 13.5f, SerpentWind = 0.18f, SerpentRest = 0.3f;  // px from you; px from charm to charm; s until it's out, and until you can send it again
        public const float SerpentWide = 16f, SerpentHealWide = 40f, SerpentHeal = 10f, SerpentSelf = 0.5f, SerpentMend = 8f;
        public const int SerpentCharms = 34, SerpentMore = 8, SerpentFan = 8, SerpentCap = 90;  // charms: its own, an extra projectile's, a Barrage's, the most
        const float SerpentTurn = 18f, SerpentCoil = 23f, SerpentClings = 46f, SerpentMoreDmg = 0.15f, SerpentRustleEvery = 0.5f, SerpentStuck = 0.25f;  // rad/s; px round your cursor; px from it somebody is "at" it
        public static readonly Rgba OfudaRed = new Rgba(1f, 0.36f, 0.28f), OfudaGreen = new Rgba(0.44f, 0.96f, 0.63f), OfudaGold = new Rgba(1f, 0.8f, 0.38f);

        /// How far from you its head goes (Piercing Rounds).
        public static float SerpentReachOf(Player p) => SerpentReach * PierceReach(p);

        /// How many charms it has (extra projectiles, Barrage, Blessed Paper).
        public int SerpentCharmsOf(Player p) => Math.Min(SerpentCap, SerpentCharms + SerpentMore * ExtraShots(p) + SerpentFan * p.Stats.Fan + p.Stats.SerpentCharmBonus);

        /// The body behind a head that has moved on: a spot every SerpentGap px, the newest last, `most` of them. How many are new.
        public static int SerpentLay(List<V2> body, V2 head, int most)
        {
            if (body.Count == 0)
                body.Add(head);
            int laid = 0;
            for (V2 last = body[body.Count - 1]; head.FartherThan(last, SerpentGap); laid++)
            {
                last += (head - last).Normalized() * SerpentGap;
                body.Add(last);
            }
            if (body.Count > most)
                body.RemoveRange(0, body.Count - most);
            return laid;
        }

        /// Is that spot within `r` of the serpent, `n` charms of it?
        static bool SerpentAt(Serpent s, int n, V2 at, float r)
        {
            if (at.WithinReach(s.Head, r))
                return true;
            for (int i = s.Body.Count - 1, k = 0; i >= 0 && k < n; i--, k++)
                if (at.WithinReach(s.Body[i], r))
                    return true;
            return false;
        }

        /// Host, from TickPlayers with the weapon in hand and nothing in its way.
        void TickSerpent(Player p, float dt)
        {
            var s = p.Serpent;
            s.Live = true;
            bool stop = p.ParryActive || p.StunT > 0f || State == MatchState.GameOver;
            if (stop || !p.Firing)
            {
                DropSerpent(p);
                return;
            }
            if (s.Held <= 0f)
            {
                if (p.FireCd > 0f)
                    return;
                s.Left = SerpentCharmsOf(p);
                BroadcastSound(Sfx.SerpentPour);
            }
            s.Held += dt;
            if (s.Held < SerpentWind)
                return;
            if (s.Charms == 0)
                StartSerpent(p);
            MoveSerpent(p, dt);
            s.Left = Math.Min(SerpentCharmsOf(p), s.Left + SerpentMend * dt);
            SerpentStops(p);
            s.Gilt = ToriiGilds(s.Gilt, s.Body, s.Charms, s.Head);
            s.Charms = Math.Max(1, (int)s.Left);
            s.HitT -= dt;
            if (s.HitT > 0.0001f)
                return;
            s.HitT += p.Weapon.FireInterval / FireRate(p);
            SerpentCuts(p);
        }

        /// Out of your hand, the way you aim.
        void StartSerpent(Player p)
        {
            var s = p.Serpent;
            s.Way = p.Aim;
            s.Head = p.Pos + V2.FromAngle(p.Aim) * (p.Def.BodyR + 6f);
            if (WallCuts(p.Pos, s.Head, 0f))
                s.Head = p.Pos;
            s.Gilt = false;
            s.Body.Clear();
            s.Body.Add(s.Head);
            s.HitT = s.StuckT = 0f;
            s.Charms = 1;
        }

        /// The head after your cursor; there, round and round it.
        void MoveSerpent(Player p, float dt)
        {
            var s = p.Serpent;
            V2 to = SerpentTarget(p, out float coil);
            V2 d = to - s.Head;
            float far = d.Length;
            // straight for the edge of its coil, then along it (a little in or out when it's off it)
            float side = far > coil ? (float)Math.Asin(coil / far) : MathX.Pi / 2f + (coil - far) / coil * 0.8f;
            float turn = MathX.WrapPi((far > 0.5f ? d.Angle : s.Way) + side - s.Way), most = SerpentTurn * dt;
            s.Way += Math.Max(-most, Math.Min(most, turn));
            V2 step = V2.FromAngle(s.Way) * (p.Weapon.Speed * p.Stats.ShotSpeedMult * dt);
            V2 next = ClampToArena(s.Head + step, 4f);
            bool blocked = SerpentWalled(s.Head, next);
            if (blocked)  // along the wall, whichever way is open
            {
                V2 x = new V2(next.X, s.Head.Y), y = new V2(s.Head.X, next.Y);
                next = !SerpentWalled(s.Head, x) ? x : !SerpentWalled(s.Head, y) ? y : s.Head;
            }
            s.StuckT = blocked ? s.StuckT + dt : 0f;
            s.Head = next;
            SerpentLay(s.Body, s.Head, SerpentCharmsOf(p));
            if (s.StuckT > SerpentStuck && SerpentWalled(p.Pos, s.Head) || !s.Head.WithinReach(p.Pos, SerpentReachOf(p) * 1.6f))
                StartSerpent(p);  // (you went round a corner, or blinked away: anew from your hand)
        }

        bool SerpentWalled(V2 a, V2 b) => WallBetween(ActiveLayout, ShiftWallsNow, a, b) || NearSolid(b, 2f);

        /// Where it's going: your cursor, or whoever is there, and how wide it coils round that.
        V2 SerpentTarget(Player p, out float coil)
        {
            coil = SerpentCoil;
            V2 to = p.AimAt;
            float near = SerpentClings;
            foreach (var q in Players.Values)
            {
                float d = q.Pos.DistanceTo(p.AimAt) - q.Def.BodyR;
                if (q == p || q.Downed || q.WarpT > 0f || d >= near)
                    continue;
                near = d;
                to = q.Pos;
            }
            foreach (var e in AllFoes(by: p.Id))
            {
                float d = e.Pos.DistanceTo(p.AimAt) - e.Radius;
                if (!Targetable(e) || d >= near)
                    continue;
                near = d;
                to = e.Pos;
                coil = Math.Max(SerpentCoil, e.Radius + 6f);
            }
            V2 way = to - p.Pos;
            float reach = SerpentReachOf(p);
            if (way.Length > reach)
                to = p.Pos + way.Normalized() * reach;
            if (!SerpentWalled(p.Pos, to))
                return to;
            float lo = 0f, hi = 1f;  // as far as the wall
            for (int i = 0; i < 7; i++)
            {
                float mid = (lo + hi) / 2f;
                if (WallBetween(ActiveLayout, ShiftWallsNow, p.Pos, p.Pos + (to - p.Pos) * mid))
                    hi = mid;
                else
                    lo = mid;
            }
            way = (to - p.Pos) * lo;
            coil = SerpentCoil;
            return p.Pos + way.Normalized() * Math.Max(0f, way.Length - SerpentCoil - 6f);
        }

        readonly List<int> serpentStopped = new List<int>();

        /// Small enemy shots touching it are gone, and a charm with each.
        void SerpentStops(Player p)
        {
            var s = p.Serpent;
            V2 lo = s.Head, hi = s.Head;
            foreach (V2 b in s.Body)
            {
                lo = new V2(Math.Min(lo.X, b.X), Math.Min(lo.Y, b.Y));
                hi = new V2(Math.Max(hi.X, b.X), Math.Max(hi.Y, b.Y));
            }
            serpentStopped.Clear();
            float r = 9f * AreaMult(p);
            foreach (var b in Bullets.Values)
            {
                if (serpentStopped.Count >= (int)s.Left - 1)
                    break;
                float reach = r + b.Radius;
                if (!Defs.IsEnemyShot(b.Kind) || Defs.Unblockable(b.Kind) || b.Radius > 8f || Lobbed(b.Kind)
                    || b.Pos.X < lo.X - reach || b.Pos.X > hi.X + reach || b.Pos.Y < lo.Y - reach || b.Pos.Y > hi.Y + reach)
                    continue;
                if (SerpentAt(s, (int)s.Left - serpentStopped.Count, b.Pos, reach))
                    serpentStopped.Add(b.Id);
            }
            foreach (int id in serpentStopped)
            {
                BroadcastFx(FxKind.Spark, Bullets[id].Pos, default(V2), OfudaRed, 9f, 0.22f, Sfx.None);
                KillBullet(id);
                s.Left -= 1f;
            }
        }

        /// One tick of it: every enemy and ally along it at once.
        void SerpentCuts(Player p)
        {
            var s = p.Serpent;
            string was = CreditTo("weapon");
            float every = p.Weapon.FireInterval, wide = AreaMult(p), boost = s.Gilt ? ToriiBoost : 1f;
            float dmg = p.Weapon.Damage * p.Stats.DmgMult * HomingCost(p) * (1f + SerpentMoreDmg * ExtraShots(p)) * boost;
            bool hit = false;
            foreach (var e in AllFoes(by: p.Id))
            {
                if (!Targetable(e) || !SerpentAt(s, s.Charms, e.Pos, SerpentWide * wide + e.Radius))
                    continue;
                V2 from = SerpentNear(s, e.Pos);
                if (BlocksShot(e, from))
                {
                    WearShield(e, dmg);
                    continue;
                }
                hit = true;
                V2 at = e.Pos;
                HurtEnemy(e, dmg, p.Id);
                ModHit(e, p.Id, dmg, Defs.HealerShot, AwayFrom(at, from, V2.FromAngle(s.Way)));  // weapon mods ride it
            }
            foreach (var q in Players.Values)
                if (!q.Downed && q.WarpT <= 0f && SerpentAt(s, s.Charms, q.Pos, SerpentHealWide * wide))
                    Heal(q, SerpentHeal * every * p.Stats.DmgMult * p.Stats.SerpentHealMult * boost * (q == p ? SerpentSelf : 1f), p);
            p.Run.ShotsFired++;
            if (hit)
                p.Run.ShotsHit++;
            HeldCue(p, Sfx.SerpentRustle, SerpentRustleEvery);
            dmgSrc = was;
        }

        /// The place on it nearest there.
        static V2 SerpentNear(Serpent s, V2 at)
        {
            V2 best = s.Head;
            foreach (V2 b in s.Body)
                if (b.DistanceSq(at) < best.DistanceSq(at))
                    best = b;
            return best;
        }

        /// It falls apart.
        void DropSerpent(Player p)
        {
            var s = p.Serpent;
            if (s.Charms > 0)
            {
                p.FireCd = SerpentRest / FireRate(p);
                BroadcastSound(Sfx.SerpentScatter);
            }
            s.Charms = 0;
            s.Held = 0f;
            s.Body.Clear();
        }

        /// Host, every tick for every player before the triggers: down, riding, or another weapon out last tick: it's gone.
        void KeepSerpent(Player p)
        {
            if (!p.Serpent.Live && (p.Serpent.Charms > 0 || p.Serpent.Held > 0f))
                DropSerpent(p);
            p.Serpent.Live = false;
        }

        // --- Network (SyncPlayer) ---

        void SyncSerpent(NetSync s, Player p)
        {
            s.Byte(ref p.Serpent.Charms);
            if (p.Serpent.Charms > 0)
                s.Vec(ref p.Serpent.Head);
        }
    }

    /// A player's Paper Serpent (Ofuda.cs).
    public sealed class Serpent
    {
        public int Charms;         // replicated: how many it has now (0: it isn't out)
        public V2 Head;            // replicated
        public readonly List<V2> Body = new List<V2>();  // host: where the charms are, the one behind the head last
        public float Way, Held, Left, HitT, StuckT;      // host: the head's heading; s Fire has been held; charms left; until the next tick; s against a wall
        public bool Live, Gilt;    // host: the Ofuda had its tick; it has been through a gate that still stands
    }

    public partial class Player
    {
        public readonly Serpent Serpent = new Serpent();
    }
}
