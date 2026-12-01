using System;
using System.Collections.Generic;

namespace Arena
{
    /// One beam tick Vein Tether landed (host), for Snap: when, on whom, for how much.
    public struct VeinSnapHit
    {
        public float At, Dmg;
        public int Enemy;
    }

    /// The Hemomancer's late Alts' host state (LateAlts.cs).
    public partial class Player
    {
        public float HmPoolAt, HmReelAt, HmBondAt, HmOutpourAt, HmSnapAt;  // host: the host clock when each Alt is ready again
        public int BondTo;     // host: Blood Bond: the ally you're tethered to (while BondT runs)
        public float BondT;    // host: Blood Bond's time left
        public readonly List<VeinSnapHit> SnapLog = new List<VeinSnapHit>();  // host: Vein Tether's beam ticks of the last SnapWindow s
    }

    /// The Hemomancer's five late Alts (the hub: LateAlts.cs), each on the weapon-action key over Msg.WeaponDash like the Rivet Fan
    /// (RivetGun.cs): your own game keeps the cooldown (hemoAltCd) and sends the press; the host checks it again on its clock.
    ///   - Gore Mortar, Burst Pool (WeaponAlt.BurstPool): the newest Blood Pool you made erupts, BurstPoolDmg to every enemy in it,
    ///     taunting them BurstPoolTaunt s; the pool is used up. No pool out: nothing, no cooldown.
    ///   - Leech Tendrils, Reel (WeaponAlt.Reel): every enemy the tendrils hold is yanked to ReelTo px from you (Heavy ones and
    ///     bosses stay put) and hit for ReelBase + ReelPerSec a second it was held (up to ReelMax), then let go. Nothing held: nothing.
    ///   - Transfusion Darts, Blood Bond (WeaponAlt.BloodBond): a tether to the ally nearest the cursor within BondReach of you for
    ///     BondTime s: your darts heal them BondHealMult times (BondHeal, from HealAllyHit), and BondShare of the damage they take
    ///     moves onto you (BondSoak, from Damage), never past your blood floor. No ally in reach: nothing.
    ///   - Sanguine Orb, Outpour (WeaponAlt.Outpour): with OutpourMin or more in the heal reserve, it all pours out as an OutpourR
    ///     pulse, healing you and every ally in it by the reserve's amount.
    ///   - Vein Tether, Snap (WeaponAlt.VeinSnap): the beam breaks; what it dealt in the last SnapWindow s (SnapNote, from
    ///     ResolveBeams) lands again at once on what it's on (else the last enemy it hit), healing as the beam does, and the beam
    ///     can't fire for SnapLock s.
    /// Every screen draws them from FxKind.HemoAlt (Game/HemomancerAltsLook.cs): Pos2.X = what (HaPool..HaSnap) + 16 x the
    /// Hemomancer's id, Pos2.Y the other end (the enemy or ally's id, or Outpour's amount).
    public partial class Game
    {
        public const float BurstPoolCd = 5f, BurstPoolDmg = 50f, BurstPoolTaunt = 2f;
        public const float ReelCd = 6f, ReelTo = 50f, ReelBase = 10f, ReelPerSec = 20f, ReelMax = 40f;
        public const float BondCd = 12f, BondTime = 5f, BondReach = 400f, BondHealMult = 2f, BondShare = 0.5f;
        public const float OutpourCd = 8f, OutpourMin = 10f, OutpourR = 150f;
        public const float SnapCd = 6f, SnapWindow = 2f, SnapLock = 0.5f;
        public const int HaPool = 1, HaReel = 2, HaBond = 3, HaOutpour = 4, HaSnap = 5;  // FxKind.HemoAlt's kinds
        public const float HaPoolFx = 0.9f, HaReelFx = 0.55f, HaOutpourFx = 0.9f;

        /// FxKind.HemoAlt's Pos2.X: which Alt, and whose.
        public static float HaCode(int what, int owner) => what + 16 * owner;
        public static int HaWhat(Effect fx) => (int)fx.Pos2.X & 15;
        public static int HaOwner(Effect fx) => (int)fx.Pos2.X >> 4;

        static readonly WeaponId[] HaWeapons = { WeaponId.GoreMortar, WeaponId.LeechTendrils, WeaponId.TransfusionDarts, WeaponId.SanguineOrb, WeaponId.VeinTether };
        static readonly byte[] HaKinds = { WeaponAlt.BurstPool, WeaponAlt.Reel, WeaponAlt.BloodBond, WeaponAlt.Outpour, WeaponAlt.VeinSnap };
        static readonly float[] HaCds = { BurstPoolCd, ReelCd, BondCd, OutpourCd, SnapCd };
        readonly float[] hemoAltCd = new float[5];  // your own game: until each is ready again

        static int HaSlot(WeaponId id) => Array.IndexOf(HaWeapons, id);

        /// Your own game: Alt with one of the five. True when it sent something.
        bool LocalHemomancerAlts(Player me, V2 aimAt, bool held, bool pressed, bool released, float dt)
        {
            for (int i = 0; i < hemoAltCd.Length; i++)
                hemoAltCd[i] = Math.Max(0f, hemoAltCd[i] - dt);
            int k = HaSlot(me.Weapon.Id);
            if (!pressed || k < 0 || hemoAltCd[k] > 0f || !HaCanLocal(me, k, aimAt))
                return false;
            hemoAltCd[k] = HaCds[k];
            if (IsHost)
                HostWeaponDash(MyId, HaKinds[k], aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(HaKinds[k]);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// Your own game: would the press do anything? (Those that need something do nothing, and spend no cooldown, without it.)
        bool HaCanLocal(Player me, int k, V2 aimAt)
        {
            switch (k)
            {
                case 0: return NewestPool(me) != null;
                case 1: return me.Grasp.Count > 0;
                case 2: return BondPick(me, aimAt) != null;
                case 3: return me.BloodReserve >= OutpourMin;
                default: return true;
            }
        }

        /// Host: a Msg.WeaponDash of one of the five. True when the kind was one of them (whether or not it went off).
        bool HostHemomancerAlts(Player p, int kind, V2 target)
        {
            int k = Array.IndexOf(HaKinds, (byte)kind);
            if (k < 0)
                return false;
            if (p.Weapon.Id != HaWeapons[k] || p.Downed || p.StunT > 0f || State == MatchState.GameOver)
                return true;
            switch (k)
            {
                case 0: HostBurstPool(p); break;
                case 1: HostReel(p); break;
                case 2: HostBloodBond(p, target); break;
                case 3: HostOutpour(p); break;
                case 4: HostSnap(p, target); break;
            }
            return true;
        }

        /// Your own game: how much of the weapon's Alt cooldown is left (1 just used, 0 ready or not one of these).
        public float HemomancerAltCd(WeaponId id)
        {
            int k = HaSlot(id);
            return k < 0 ? 0f : hemoAltCd[k] / HaCds[k];
        }

        /// The cooldown ring's colour: each weapon's own blood.
        public static Rgba? HemomancerAltColor(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.GoreMortar: return Defs.BulletColor(Defs.ClotShot);
                case WeaponId.LeechTendrils: return Defs.BulletColor(Defs.LeechShot);
                case WeaponId.TransfusionDarts: return Defs.BulletColor(Defs.TransfuseShot);
                case WeaponId.SanguineOrb: return Defs.BulletColor(Defs.SanguineShot);
                case WeaponId.VeinTether: return Defs.BulletColor(Defs.VeinShot);
            }
            return null;
        }

        /// Host, every tick: Blood Bonds run out (or break when either of you goes down).
        void TickHemomancerAlts(float dt)
        {
            foreach (var p in Players.Values)
            {
                if (p.BondT <= 0f)
                    continue;
                Player q;
                p.BondT -= dt;
                if (p.Downed || !Players.TryGetValue(p.BondTo, out q) || q.Downed)
                    p.BondT = 0f;
                if (p.BondT <= 0f)
                {
                    p.BondT = 0f;
                    p.BondTo = 0;
                }
            }
        }

        // --- Gore Mortar: Burst Pool -------------------------------------------------------------

        /// The newest Blood Pool `p` made (the highest id), or null. Every screen has the zones, so your own game checks too.
        Zone NewestPool(Player p)
        {
            Zone best = null;
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.BloodPool && z.Owner == p.Id && (best == null || z.Id > best.Id))
                    best = z;
            return best;
        }

        void HostBurstPool(Player p)
        {
            var pool = NewestPool(p);
            if (pool == null || hostClock < p.HmPoolAt)
                return;
            p.HmPoolAt = hostClock + BurstPoolCd;
            bool was = firingWeapon;
            firingWeapon = true;  // (credited to the weapon)
            foreach (var e in FoesInCircle(pool.Pos, pool.Radius, by: p.Id))
            {
                HurtEnemy(e, BurstPoolDmg * p.Stats.DmgMult, p.Id);
                TauntEnemy(p, e, BurstPoolTaunt);
            }
            firingWeapon = was;
            GateLockBlast(pool.Pos, pool.Radius, p.Id);  // Warden.cs
            Zones.Remove(pool.Id);
            BroadcastFx(FxKind.HemoAlt, pool.Pos, new V2(HaCode(HaPool, p.Id), 0f), pool.Def.Color, pool.Radius, HaPoolFx, Sfx.BloodTotemBurst);
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): Burst Pool once two or more stand in your newest pool, or the boss does.
        static bool GoreMortarBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var pool = g.NewestPool(v.Me);
            if (pool == null || g.HemomancerAltCd(WeaponId.GoreMortar) > 0f)
                return false;
            int n = 0;
            bool boss = false;
            foreach (var e in g.Enemies.Values)
                if (Targetable(e) && e.Pos.CloserThan(pool.Pos, pool.Radius + e.Radius))
                {
                    n++;
                    boss |= e.Def.IsBoss;
                }
            return g.Tap(n >= 2 || boss, 1f);
        }

        // --- Leech Tendrils: Reel ----------------------------------------------------------------

        void HostReel(Player p)
        {
            if (p.Grasp.Count == 0 || hostClock < p.HmReelAt)
                return;
            p.HmReelAt = hostClock + ReelCd;
            bool was = firingWeapon;
            firingWeapon = true;
            for (int i = 0; i < p.Grasp.Count; i++)
            {
                Enemy e;
                if (!TryFoe(p.Grasp[i], out e) || e.Hp <= 0f)
                    continue;
                float charge = i < p.GraspCharge.Count ? p.GraspCharge[i] : 0f;
                float held = charge * GraspFuse / Math.Max(0.01f, p.Stats.LeechDrainMult);  // (Hungry Tendrils fill the fuse faster: the seconds are the same)
                float dmg = Math.Min(ReelMax, ReelBase + ReelPerSec * held) * p.Stats.DmgMult;
                bool heavy = Heavy(e);
                BroadcastFx(FxKind.HemoAlt, e.Pos, new V2(HaCode(HaReel, p.Id), e.Id), Defs.BulletColor(Defs.LeechShot).WithAlpha(heavy ? 1f : 0.5f), e.Radius, HaReelFx, Sfx.None);
                if (!heavy)
                {
                    V2 dir = AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim));
                    float stop = Math.Max(ReelTo, p.Def.BodyR + e.Radius + 4f);
                    if (e.Pos.DistanceTo(p.Pos) > stop)
                        KnockEnemy(e, ClampToArena(p.Pos + dir * stop, e.Radius) - e.Pos);  // a hard slide in (Knock.cs)
                    e.GraspT = Math.Max(e.GraspT, 0.4f);  // dazed a moment where it lands
                }
                HurtEnemy(e, dmg, p.Id);
            }
            firingWeapon = was;
            p.Grasp.Clear();
            p.GraspCharge.Clear();
            p.GraspCd = GraspCooldown;  // the tendrils need a moment, as after a burst
            BroadcastSound(Sfx.ExsanguinateLash);
        }

        /// WeaponDef.BotAlt: Reel once what it holds has been held long enough for the full hit.
        static bool LeechTendrilsBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            if (me.Grasp.Count == 0 || g.HemomancerAltCd(WeaponId.LeechTendrils) > 0f)
                return false;
            float most = 0f;
            foreach (var c in me.GraspCharge)
                most = Math.Max(most, c);
            return g.Tap(most * GraspFuse >= (ReelMax - ReelBase) / ReelPerSec, 1f);
        }

        // --- Transfusion Darts: Blood Bond ----------------------------------------------------------

        /// The ally a Blood Bond would tether `p` to: the one nearest the cursor of those within BondReach of you.
        Player BondPick(Player p, V2 cursor)
        {
            Player best = null;
            foreach (var q in Players.Values)
                if (q != p && !q.Downed && q.Pos.CloserThan(p.Pos, BondReach) && (best == null || q.Pos.DistanceSq(cursor) < best.Pos.DistanceSq(cursor)))
                    best = q;
            return best;
        }

        void HostBloodBond(Player p, V2 cursor)
        {
            var q = BondPick(p, cursor);
            if (q == null || hostClock < p.HmBondAt)
                return;
            p.HmBondAt = hostClock + BondCd;
            p.BondTo = q.Id;
            p.BondT = BondTime;
            BroadcastFx(FxKind.HemoAlt, p.Pos, new V2(HaCode(HaBond, p.Id), q.Id), Defs.BulletColor(Defs.TransfuseShot), BondTime, BondTime, Sfx.BloodGiftTransfuse);
        }

        /// From HealAllyHit: a Transfusion Dart on the ally its thrower is bonded to heals BondHealMult times.
        float BondHeal(Bullet b, Player q)
        {
            Player p;
            return b.Kind == Defs.TransfuseShot && Players.TryGetValue(b.Owner, out p) && p.BondT > 0f && p.BondTo == q.Id ? BondHealMult : 1f;
        }

        /// From Damage: BondShare of a hit on a bonded ally moves onto the Hemomancer who bonded them, as far as their blood floor
        /// lets them pay. Returns what's left for the ally.
        float BondSoak(Player q, float amount)
        {
            if (amount <= 0f)
                return amount;
            foreach (var p in Players.Values)
            {
                if (p == q || p.BondT <= 0f || p.BondTo != q.Id || p.Downed)
                    continue;
                float paid = Math.Max(0f, Math.Min(amount * BondShare, p.Hp - HealthFloor(p)));
                if (paid <= 0f)
                    continue;
                p.Hp -= paid;
                amount -= paid;
                if (paid >= 2f)
                    BroadcastFx(FxKind.Bleed, p.Pos, new V2(p.Id, 0f), new Rgba(0.85f, 0.12f, 0.2f), paid, 0.55f, Sfx.None);
            }
            return amount;
        }

        /// WeaponDef.BotAlt: Blood Bond on the most hurt ally near you when they're under half health.
        static bool TransfusionDartsBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var q = v.Lowest;
            if (late || q == null || q == v.Me || q.Downed || q.Hp > q.MaxHp * 0.5f || !q.Pos.CloserThan(v.Me.Pos, BondReach * 0.9f)
                || g.HemomancerAltCd(WeaponId.TransfusionDarts) > 0f || v.Me.Hp < v.Me.MaxHp * 0.5f)
                return false;
            if (!g.Tap(true, 1f))
                return false;
            aimAt = q.Pos;
            return true;
        }

        // --- Sanguine Orb: Outpour -------------------------------------------------------------------

        void HostOutpour(Player p)
        {
            if (p.BloodReserve < OutpourMin || hostClock < p.HmOutpourAt)
                return;
            p.HmOutpourAt = hostClock + OutpourCd;
            float amt = p.BloodReserve, r = OutpourR * AreaMult(p);
            p.BloodReserve = 0f;
            foreach (var q in Players.Values)
                if (!q.Downed && q.Pos.CloserThan(p.Pos, r + q.Def.BodyR))
                    Heal(q, amt, p, "Outpour");
            BroadcastFx(FxKind.HemoAlt, p.Pos, new V2(HaCode(HaOutpour, p.Id), amt), Defs.BulletColor(Defs.SanguineShot), r, HaOutpourFx, Sfx.HeartOfTheSwarmMend);
        }

        /// WeaponDef.BotAlt: Outpour when the reserve would mostly go to someone hurt nearby (you or an ally).
        static bool SanguineOrbBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            if (me.BloodReserve < 40f || g.HemomancerAltCd(WeaponId.SanguineOrb) > 0f)
                return false;
            float r = OutpourR * AreaMult(me), missing = 0f;
            foreach (var q in g.Players.Values)
                if (!q.Downed && q.Pos.CloserThan(me.Pos, r))
                    missing += Math.Min(me.BloodReserve, q.MaxHp - q.Hp);
            return g.Tap(missing >= me.BloodReserve * 0.8f, 1f);
        }

        // --- Vein Tether: Snap ---------------------------------------------------------------------

        /// From ResolveBeams: a beam tick landed `hit` on `e`; Snap keeps the last SnapWindow s of them.
        void SnapNote(Player p, Enemy e, float hit)
        {
            var log = p.SnapLog;
            while (log.Count > 0 && log[0].At < hostClock - SnapWindow)
                log.RemoveAt(0);
            log.Add(new VeinSnapHit { At = hostClock, Dmg = hit, Enemy = e.Id });
        }

        /// The lobby preview (ShowcaseAlt.cs): a beam tick of `dmg` on `e` just now, as if the beam had been on it (ALT FIRE never fires).
        public void SnapStage(Player p, Enemy e, float dmg) => SnapNote(p, e, dmg);

        readonly List<Enemy> snapHits = new List<Enemy>();

        void HostSnap(Player p, V2 cursor)
        {
            if (hostClock < p.HmSnapAt)
                return;
            p.HmSnapAt = hostClock + SnapCd;
            var w = p.Weapon;
            float aim = (cursor - p.Pos).IsZero ? p.Aim : (cursor - p.Pos).Angle, total = 0f;
            float range = w.Reach * (1f + w.Grow * ExtraShots(p)) * p.Stats.ShotSpeedMult;
            V2 dir = V2.FromAngle(aim), from = p.Pos + dir * p.Def.BodyR;
            V2 end = BeamEnd(from, aim, range, p.Stats.Pierce, snapHits, false, p.Id, VeinBeamHalfWidth * AreaMult(p));
            Enemy target = snapHits.Count > 0 ? snapHits[0] : null;
            int last = 0;
            foreach (var h in p.SnapLog)
                if (h.At >= hostClock - SnapWindow)
                {
                    total += h.Dmg;
                    last = h.Enemy;
                }
            Enemy fallback;
            if (target == null && last != 0 && TryFoe(last, out fallback) && Targetable(fallback))
                target = fallback;  // (looking away: it lands on the last enemy it drank from)
            p.SnapLog.Clear();
            p.FireCd = Math.Max(p.FireCd, SnapLock);  // the beam is broken a moment
            if (target != null && total > 0f)
            {
                bool was = firingWeapon;
                firingWeapon = true;
                HurtEnemy(target, total, p.Id);
                BloodShotHit(new Bullet { Pos = target.Pos, Vel = dir, Owner = p.Id, Dmg = total, Kind = Defs.VeinShot }, target, total);  // the heal, as the beam's
                firingWeapon = was;
                end = target.Pos;
            }
            BroadcastFx(FxKind.HemoAlt, end, new V2(HaCode(HaSnap, p.Id), target != null && total > 0f ? target.Id : 0), Defs.BulletColor(Defs.VeinShot), total, SnapLock + 0.15f, Sfx.VeinTitheSnap);
        }

        /// WeaponDef.BotAlt: Snap while the beam has been on a target a while.
        static bool VeinTetherBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            return v.ShootAt != null && v.InReach && firing && g.Tap(g.HemomancerAltCd(WeaponId.VeinTether) <= 0f && v.Me.FiringSeen, 2.5f);
        }
    }
}
