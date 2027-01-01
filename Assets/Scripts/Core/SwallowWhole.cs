using System;
using System.Collections.Generic;

namespace Arena
{
    /// Swallow Whole, Leech Tendrils' Alt (picked from Docs/LeechTendrilsRework.md; WeaponAlt.SwallowWhole, SwallowCd): the tendrils wind into one giant leech that
    /// lunges at your cursor (within SwallowReach), drags a crowd to its mouth and gulps up to SwallowMost of them (SwallowBiteDmg to everyone there). The
    /// lumps run down its throat to you, each healing you SwallowHeal; then it spits them out as one cannonball at your cursor (within SwallowFar), which hits
    /// everyone where it lands (SwallowSpitDmg in SwallowSpitR) and throws them out and up.
    ///   - In its throat (Enemy.GulpBy) an enemy is nowhere: nothing finds, hits or draws it (HeldUp, Targetable, IsHidden).
    ///   - Heavies, bosses and what never moves take the bite (and heal you) but aren't swallowed. With nobody in its throat it stays latched on the nearest of those
    ///     (GulpRun.Latch): it drinks SwallowSips mouthfuls out of them, then, when it would spit, rips itself off: what the cannonball does, there, and a rock
    ///     towards you. Should they die or get away first, it spits blood at your cursor that lands as hard.
    ///   - Where it lunges is settled at SwallowLock, where it spits at SwallowAim. No Fire meanwhile, and a Thresher under way is dropped. Going down or putting
    ///     the weapon away brings them straight back up.
    /// Its key, cooldown and bots: HemomancerAlts.cs. The look: FxKind.SwallowWhole (Game/Views/Models/LeechMoves.cs).
    public partial class Game
    {
        public const float SwallowCd = 9f, SwallowReach = 214f, SwallowR = 66f, SwallowBiteDmg = 20f, SwallowHeal = 10f, SwallowSpitDmg = 55f, SwallowSpitR = 80f, SwallowFar = 290f;
        public const float SwallowLock = 0.3f, SwallowSuck = 0.42f, SwallowBite = 0.52f, SwallowGulp = 0.84f, SwallowAim = 1.18f, SwallowSpit = 1.28f, SwallowLand = 1.46f, SwallowOver = 2.1f;  // s after the press
        public const float SwallowGap = 0.05f, SwallowLip = 130f, SwallowFxTail = 1.1f;  // between two heals; how far out its lips are as it spits
        public const int SwallowMost = 5, SwallowSips = 3;
        public const float SwallowSip = 0.16f;  // s between two mouthfuls out of somebody it's latched on
        const float SwallowNear = 90f, SwallowSpitNear = 150f, SwallowPull = 0.55f, SwallowRest = 1.75f, SwallowShove = 58f, SwallowAir = 0.6f, SwallowStretch = 70f;  // (Stretch: how much further than it lunges it holds on)
        /// FxKind.SwallowWhole's Pos2.Y: the press; where it lunges, and where it spits, as they're settled; broken off; how many mouthfuls (Radius) it heals them for; who (Radius) it's latched on; from SwallowFxIn on: one swallowed.
        public const int SwallowFxStart = 0, SwallowFxLunge = 1, SwallowFxSpit = 2, SwallowFxCut = 3, SwallowFxFed = 4, SwallowFxLatch = 5, SwallowFxIn = 10;

        class GulpRun
        {
            public int Owner, Beat, Mouthfuls, Healed, Latch;  // (Latch: who it's latched on, too big to swallow; 0 nobody)
            public float T, Power;
            public V2 At, To, Lip;
            public readonly List<int> Ids = new List<int>();
        }
        readonly List<GulpRun> gulps = new List<GulpRun>();
        static readonly float[] SwallowBeats = { SwallowLock, SwallowSuck, SwallowBite, SwallowAim, SwallowSpit, SwallowLand };

        public static float SwallowRadius(Player p) => SwallowR * AreaMult(p);
        public static float SwallowSpitRadius(Player p) => SwallowSpitR * AreaMult(p);

        /// Where it lunges (or, `spit`, where it spits them) for a cursor at `aimAt`: short of the first wall on the way.
        public V2 SwallowSpot(Player p, V2 aimAt, bool spit)
        {
            V2 d = aimAt - p.Pos, dir = d.Length > 1f ? d.Normalized() : V2.FromAngle(p.Aim);
            float far = (spit ? SwallowFar : SwallowReach) * p.Stats.ShotSpeedMult * PierceReach(p);
            return LeechLanding(p.Pos, p.Pos + dir * Math.Max(spit ? SwallowSpitNear : SwallowNear, Math.Min(far, d.Length)));
        }

        /// From HostHemomancerAlts.
        void HostSwallow(Player p)
        {
            if (hostClock < p.HmSwallowAt)
                return;
            p.HmSwallowAt = hostClock + SwallowCd - 0.1f;  // (a little slack for the caster's own timer)
            DropThresh(p);
            p.FireCd = Math.Max(p.FireCd, SwallowRest);
            p.Run.ShotsFired++;
            gulps.Add(new GulpRun { Owner = p.Id, Power = LeechPower(p) });
            BroadcastFx(FxKind.SwallowWhole, p.Pos, new V2(p.Id, SwallowFxStart), LtRed, 0f, SwallowOver + SwallowFxTail, Sfx.SwallowLunge);
        }

        void SwallowSays(Player p, V2 at, int code, float r, float since) => BroadcastFx(FxKind.SwallowWhole, at, new V2(p.Id, code), LtRed, r, SwallowOver + SwallowFxTail - since, Sfx.None);

        /// Host, every tick.
        void TickGulps(float dt)
        {
            for (int i = gulps.Count - 1; i >= 0; i--)
            {
                var r = gulps[i];
                Player p;
                Players.TryGetValue(r.Owner, out p);
                if (r.T < SwallowSpit && (p == null || p.Downed || p.Weapon.Id != WeaponId.LeechTendrils))
                {
                    SwallowRetch(p, r);
                    gulps.RemoveAt(i);
                    continue;
                }
                r.T += dt;
                while (r.Beat < SwallowBeats.Length && r.T >= SwallowBeats[r.Beat])
                    SwallowDoes(p, r, r.Beat++);
                if (r.T >= SwallowBite && r.T < SwallowLand)
                    SwallowHolds(p, r);
                if (r.Latch != 0 && r.T < SwallowSpit && SwallowLatched(p, r) == null)
                    r.Latch = 0;  // (let go of: it has its mouthfuls, and spits them)
                while (p != null && r.Healed < r.Mouthfuls && r.T >= SwallowGulp + (r.Latch != 0 ? SwallowSip : SwallowGap) * r.Healed)
                {
                    r.Healed++;
                    Heal(p, SwallowHeal * p.Stats.LeechDrainMult, p, "Swallow Whole");  // (Hungry Tendrils: more)
                }
                if (r.T >= SwallowLand)
                    gulps.RemoveAt(i);
            }
        }

        void SwallowDoes(Player p, GulpRun r, int beat)
        {
            switch (beat)
            {
                case 0:
                    r.At = SwallowSpot(p, p.AimAt, false);
                    SwallowSays(p, r.At, SwallowFxLunge, SwallowRadius(p), SwallowLock);
                    break;
                case 1:  // it breathes in
                    foreach (var e in FoesInCircle(r.At, SwallowRadius(p) * 1.35f, by: p.Id))
                        if (Targetable(e) && Skewerable(e))
                        {
                            KnockEnemy(e, (r.At - e.Pos) * SwallowPull);
                            Stun(e, SwallowBite - SwallowSuck + 0.05f);
                        }
                    break;
                case 2: SwallowBites(p, r); break;
                case 3:
                    var on = SwallowLatched(p, r);
                    r.To = on != null ? SwallowWound(p, on) : SwallowSpot(p, p.AimAt, true);
                    SwallowSays(p, r.To, SwallowFxSpit, SwallowSpitRadius(p), SwallowAim);
                    break;
                case 4:
                    if (r.Latch != 0)
                    {
                        SwallowRips(p, r);
                        break;
                    }
                    r.Lip = V2.Lerp(p.Pos, r.To, Math.Min(0.8f, SwallowLip / Math.Max(1f, r.To.DistanceTo(p.Pos))));
                    BroadcastSound(Sfx.SwallowSpit);
                    Enemy o;
                    foreach (int id in r.Ids)
                        if (TryFoe(id, out o))
                            o.GulpBy = 0;
                    break;
                default: SwallowLands(p, r); break;
            }
        }

        void SwallowBites(Player p, GulpRun r)
        {
            string src = CreditTo("weapon");
            Enemy big = null;
            foreach (var e in FoesInCircle(r.At, SwallowRadius(p), by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                if (r.Mouthfuls++ == 0)
                    p.Run.ShotsHit++;
                SwallowHurt(p, r, e, SwallowBiteDmg, p.Pos);
                RockBack(e, AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim)) * -RockHaul);  // (too heavy to swallow: hauled at all the same)
                if (e.Hp > 0f && Anchors(e) && !OffTheFloor(e) && (big == null || e.Pos.DistanceSq(r.At) < big.Pos.DistanceSq(r.At)))
                    big = e;
                if (e.Hp <= 0f || r.Ids.Count >= SwallowMost || !Skewerable(e))
                    continue;
                SwallowSays(p, e.Pos, SwallowFxIn + r.Ids.Count, e.Id, SwallowBite);
                r.Ids.Add(e.Id);
                e.GulpBy = p.Id;
            }
            dmgSrc = src;
            if (big != null && r.Ids.Count == 0)
            {
                r.Latch = big.Id;
                r.Mouthfuls = Math.Max(SwallowSips, r.Mouthfuls);
                SwallowSays(p, SwallowWound(p, big), SwallowFxLatch, big.Id, SwallowBite);
            }
            r.Mouthfuls = Math.Min(SwallowMost, r.Mouthfuls);
            GateLockBlast(r.At, SwallowRadius(p), p.Id);  // Warden.cs
            PropBlast(r.At, SwallowRadius(p), p.Id);
            if (r.Mouthfuls > 0)
            {
                SwallowSays(p, r.At, SwallowFxFed, r.Mouthfuls, SwallowBite);
                BroadcastSound(Sfx.SwallowGulp);
            }
        }

        /// Who it's still latched on: they live, and it reaches.
        Enemy SwallowLatched(Player p, GulpRun r)
        {
            Enemy e;
            return r.Latch != 0 && Enemies.TryGetValue(r.Latch, out e) && e.Hp > 0f && Targetable(e) && !OffTheFloor(e) && e.Pos.CloserThan(p.Pos, SwallowReach * p.Stats.ShotSpeedMult * PierceReach(p) + e.Radius + SwallowStretch) ? e : null;
        }

        /// Where its mouth is on somebody: their side towards you.
        static V2 SwallowWound(Player p, Enemy e) => e.Pos + AwayFrom(p.Pos, e.Pos, V2.FromAngle(p.Aim + MathX.Pi)) * (e.Radius * 0.6f);

        /// Off it comes, with a mouthful of them.
        void SwallowRips(Player p, GulpRun r)
        {
            var e = SwallowLatched(p, r);
            if (e != null)
                r.To = SwallowWound(p, e);
            BroadcastSound(Sfx.SwallowSpit);
            SwallowLands(p, r);
            r.Beat = SwallowBeats.Length;  // (that was all of it)
            r.T = SwallowLand;
        }

        /// Down its throat with you, then out in a ball.
        void SwallowHolds(Player p, GulpRun r)
        {
            bool outside = r.T >= SwallowSpit;
            V2 at = outside ? V2.Lerp(r.Lip, r.To, MathX.Clamp01((r.T - SwallowSpit) / (SwallowLand - SwallowSpit))) : p.Pos + V2.FromAngle(p.Aim) * 30f;
            foreach (int id in r.Ids)
            {
                Enemy e;
                if (!TryFoe(id, out e) || e.Hp <= 0f)
                    continue;
                e.Pos = ClampToArena(at, e.Radius);
                LeechHolds(e, outside ? 40f : 0f);
            }
        }

        /// The cannonball lands.
        void SwallowLands(Player p, GulpRun r)
        {
            V2 ahead = V2.FromAngle(p != null ? p.Aim : 0f);
            for (int k = 0; k < r.Ids.Count; k++)
            {
                Enemy e;
                if (!TryFoe(r.Ids[k], out e) || e.Hp <= 0f)
                    continue;
                V2 at = ClampToArena(r.To + V2.FromAngle(k * MathX.Tau / r.Ids.Count) * (r.Ids.Count > 1 ? 12f : 0f), e.Radius);  // (a heap, not a stack)
                e.Pos = LayoutOn ? PushOutOfSolids(at, e.Radius * 0.8f) : at;
                e.AirT = 0f;
            }
            BroadcastSound(Sfx.LeechDrive);
            if (p == null)
                return;
            string src = CreditTo("weapon");
            float reach = SwallowSpitRadius(p);
            foreach (var e in FoesInCircle(r.To, reach, by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                SwallowHurt(p, r, e, SwallowSpitDmg, r.To);
                RockBack(e, (e.Id == r.Latch ? ahead * -1f : AwayFrom(e.Pos, r.To, ahead)) * RockHaul);  // (only the ones too heavy to throw: RockBack.cs)
                if (StaysDown(e) || e.Hp <= 0f)
                    continue;
                ShoveFrom(e, r.To, SwallowShove, ahead);
                Launch(e, SwallowAir, true);
            }
            dmgSrc = src;
            GateLockBlast(r.To, reach, p.Id);
            PropBlast(r.To, reach, p.Id);
        }

        void SwallowHurt(Player p, GulpRun r, Enemy e, float dmg, V2 from)
        {
            bool was = firingWeapon;
            firingWeapon = true;  // (credited to the weapon)
            HurtEnemy(e, dmg * r.Power, p.Id);
            firingWeapon = was;
        }

        /// Broken off (they went down, left, or put it away): up they come again, by the one who swallowed them.
        void SwallowRetch(Player p, GulpRun r)
        {
            foreach (int id in r.Ids)
            {
                Enemy e;
                if (!TryFoe(id, out e))
                    continue;
                e.GulpBy = 0;
                e.AirT = 0f;
                if (LayoutOn)
                    e.Pos = PushOutOfSolids(e.Pos, e.Radius * 0.8f);
                Launch(e, 0.3f, true);
            }
            if (p != null)
                BroadcastFx(FxKind.SwallowWhole, p.Pos, new V2(p.Id, SwallowFxCut), LtRed, 0f, 0.4f, Sfx.None);
        }

        /// WeaponDef.BotAlt: a crowd by the one it's shooting at, a boss, or badly hurt with somebody to drink.
        static bool LeechTendrilsBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            if (g.HemomancerAltCd(WeaponId.LeechTendrils) > 0f || v.ShootAt == null || !v.ShootAt.Pos.CloserThan(me.Pos, SwallowReach))
                return false;
            int n = 0;
            foreach (var e in g.Enemies.Values)
                if (Targetable(e) && e.Pos.CloserThan(v.ShootAt.Pos, SwallowRadius(me)))
                    n++;
            if (n < 3 && !v.ShootAt.Def.IsBoss && me.Hp > me.MaxHp * 0.5f || !g.Tap(true, 1f))
                return false;
            aimAt = v.ShootAt.Pos;
            return true;
        }
    }

    public partial class Enemy
    {
        public int GulpBy;  // the player whose leech has swallowed it (0: nobody; a guest only knows that one has)
    }
}
