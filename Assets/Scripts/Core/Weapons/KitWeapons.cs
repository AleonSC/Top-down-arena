using System;
using System.Collections.Generic;

namespace Arena
{
    /// Elementalist and Summoner weapons (FireKitWeapon) and what they leave behind: bleeds, chain lightning, the
    /// Healer kit's seeds and vines, sent minions, orbiters, refracted shots, ion trails, the wolf pack, arc fields,
    /// bone cages, boulders and shocks (host only).
    public partial class Game
    {
        const float MinionChaseRange = 600f;

        // --- Weapons -----------------------------------------------------------

        // Elementalist and summoner weapons. `extra` is the number of extra projectiles (see FireVolley).
        internal const float BleedTime = 3f, MaxBleed = 5f;  // a bleed lasts 3 s, stacking up to five hits' worth (the Bear Totem's claws: BearTotem.cs)

        void ApplyBleed(Enemy e, float dps, int owner, bool claws = false)
        {
            if (dps <= 0f || e.Hp <= 0f)
                return;
            e.BleedDps = Math.Min(e.BleedDps + dps, dps * MaxBleed);
            e.BleedT = BleedTime;
            e.BleedBy = owner;
            e.BleedStacks = Math.Min((int)MaxBleed, e.BleedStacks + 1);
            if (claws)
                e.BleedHits = Math.Min((int)MaxBleed, e.BleedHits + 1);  // (the Sanguine Orb's coats bleed too, but aren't claw marks)
        }

        void TickBleed(Enemy e, float dt)
        {
            e.CauterT = Math.Max(0f, e.CauterT - dt);  // Cauterize.cs
            if (e.BleedT <= 0f)
                return;
            e.BleedT -= dt;
            if (e.BleedT <= 0f)
            {
                e.BleedDps = 0f;
                e.BleedHits = 0;
                e.BleedStacks = 0;
            }
            if (Hungry(e) || e.SpawnT > 0f || SoulBound(e))
                return;
            DotDamage(e, e.BleedDps * dt, e.BleedBy);
        }

        void FireKitWeapon(Player p, float aim, V2 dir, V2 muzzle, float dmg, int extra)
        {
            var w = p.Weapon;  // its Speed, Life and Damage (Defs)
            switch (w.Id)
            {
                // Elementalist
                case WeaponId.Flamethrower:
                case WeaponId.WaterGun:  // and its variants
                case WeaponId.GaleGun:
                    break;  // held streams, never fired: TickFlameStream (FlameStream.cs)
                case WeaponId.FrostLance:
                    break;  // its chain goes from TickFrostLance, never from FireVolley (FrostLance.cs)
                case WeaponId.StormHammer:
                    QueueHammerThrow(p, aim, extra, dmg);  // the chain's next throw (StormHammer.cs)
                    break;
                case WeaponId.HiveCenser:  // held, never fired (HiveCenser.cs)
                case WeaponId.StaticShock:
                    break;  // held, never fired (StaticShock.cs)
                case WeaponId.RadiantOrb:
                    break;  // its chain goes from OrbTrigger, never from FireVolley (RadiantOrb.cs); extra projectiles become Light Orbs circling you (TickMinions)
                case WeaponId.ChainLight:
                    break;  // held, never fired: TickLiveChain (ChainLight.cs)
                case WeaponId.Nimbus:
                    NimbusStrike(p, w.Damage * dmg, extra);  // lightning under the cloud (Nimbus.cs)
                    break;
                case WeaponId.Fireball:
                case WeaponId.Waterball:
                case WeaponId.Earthball:
                    FireBall(p, p.Weapon, aim, muzzle, dmg, extra);  // a tap or a charged ball, extras fanned out (BallCharge.cs)
                    break;
                case WeaponId.ArcLightning:
                    ArcChain(p, aim, (1f + ArcGrow * extra) * HomingCost(p) * dmg);  // the lock-on chain through every tag (ArcLightning.cs)
                    break;
                case WeaponId.Stonespear:
                    ThrowStonespear(p, aim, muzzle, dmg, extra);  // a hovering spear at your cursor (Stonespear.cs)
                    break;
                case WeaponId.WindClash:
                    break;  // its waves go from TickWindClash, never from FireVolley (WindClash.cs)
                case WeaponId.WyvernStaff:
                    break;  // its breath goes from TickWyvernStaff, never from FireVolley (WyvernStaff.cs)
                case WeaponId.IceShards:
                    FireIceShards(p, aim, muzzle, dmg, extra);  // IceShards.cs
                    break;
                // Summoner (extra projectiles mostly add companions: see CompanionCount)
                case WeaponId.GolemStaff:
                    FireGolemStaff(p, aim, dmg);  // a boulder (GolemStaff.cs)
                    break;
                case WeaponId.WolfWhistle:
                    WhistleBlown(p);  // every mark is called (WolfWhistle.cs)
                    break;
                case WeaponId.HoneybeeStaff:
                    HatchBees(p, dmg, extra);  // a bee at your cursor (HoneybeeStaff.cs)
                    break;
                case WeaponId.ImpCaller:
                    FireImpCaller(p, BowCharge(p, p.BowShotDraw));  // a tap throws one; held, the finger snap (ImpCaller.cs)
                    break;
                case WeaponId.SpriteStaff:
                    FireSpriteStaff(p, aim, dir, muzzle, dmg);  // a firefly (SpriteStaff.cs)
                    break;
                case WeaponId.SpiritChalk:
                    FireSpiritChalk(p, aim, dmg, extra);  // the chain's next drawing (SpiritChalk.cs)
                    break;
                case WeaponId.TreantRod:
                    FireTreantRod(p, aim, dmg, extra);  // the chain's next step (TreantRod.cs)
                    break;
                case WeaponId.WispLantern:
                    break;  // its chain goes from WispTrigger, never from FireVolley (WispLantern.cs); extra projectiles are more wisps
            }
        }

        public MinionKind CompanionKind(Player p) => p.Weapon.Id == WeaponId.RadiantOrb ? MinionKind.LightOrb : p.Weapon.Companion;

        public int CompanionCount(Player p)
        {
            var w = p.Weapon;
            int extra = ExtraShots(p);
            switch (w.Id)
            {
                case WeaponId.RadiantOrb: return extra + p.Stats.Fan;  // Multishot and Barrage each bring a light orb
                case WeaponId.TreantRod: return w.CompanionCount;
                case WeaponId.Nimbus: return w.CompanionCount;  // extra projectiles are extra strikes
                case WeaponId.BearTotem: return w.CompanionCount;  // the bear cleaves instead
                case WeaponId.BumbleRemote: return w.CompanionCount;  // one Bumble Bot; extra projectiles are more stingers and bees (BumbleRemote.cs)
                case WeaponId.WyvernStaff: return w.CompanionCount;  // one Wyvern; extra projectiles make its breath, gale and slam stronger (WyvernStaff.cs)
                case WeaponId.GolemStaff: return Math.Min(3, w.CompanionCount + extra);
                case WeaponId.WispLantern: return w.CompanionCount + extra + p.Stats.Fan + p.Stats.WispExtra;  // (Multishot, Barrage, Will-o'-Wisp: each joins the steps)
                case WeaponId.GlyphStylus: return 2 * (w.CompanionCount + extra);
                case WeaponId.Grimoire: return w.CompanionCount;  // one book; extra projectiles make its pages stronger (Grimoire.cs)  // a Harm and a Mend set (GlyphStylus.cs)
                default: return w.Companion == MinionKind.None ? 0 : w.CompanionCount + extra
                    + (w.Id == WeaponId.ImpCaller ? p.Stats.ImpExtra : 0);  // (Imp Horde)
            }
        }

        /// Lightning jumps from the enemy that was hit to the nearest others.
        const float ChainReach = 170f;  // how far lightning jumps between enemies

        void ChainLightning(Enemy from, float dmg, int jumps, int owner, float reach = ChainReach)
        {
            var hit = new HashSet<int> { from.Id };
            Enemy cur = from;
            for (int j = 0; j < jumps; j++)
            {
                Enemy next = null;
                foreach (var e in AllFoes(by: owner))
                    if (!hit.Contains(e.Id) && Targetable(e) && e.Pos.CloserThan(cur.Pos, reach) &&
                        (next == null || e.Pos.DistanceSq(cur.Pos) < next.Pos.DistanceSq(cur.Pos)))
                        next = e;
                if (next == null)
                    break;
                HurtEnemy(next, dmg, owner);
                BroadcastFx(FxKind.Bolt, cur.Pos, next.Pos, Defs.BulletColor(Defs.BoltShot), 0f, 0.15f, Sfx.None);
                hit.Add(next.Id);
                cur = next;
            }
        }

        // --- Healer kit: the Censer's incense (made by its swings, Censer.cs), Sprite Staff seeds ---------

        /// Host, every tick: who walks through a Torii Gate; seeds wear off. (The Censer's incense comes from its swings: Censer.cs.)
        void TickHealerKit(float dt)
        {
            TickToriiGates();  // ToriiGate.cs
            foreach (var e in Enemies.Values)
                if (e.SeededT > 0f)
                    e.SeededT -= dt;
        }

        // --- Wisp Lantern: companions you send (the Imp Caller's: ImpCaller.cs) -------------------------

        public const float SendPick = 120f;

        /// Homing Rounds on a sent wisp or imp: it picks an enemy up to 50% farther from your cursor a stack, and one
        /// sent at empty ground (or whose target dies) turns onto the nearest enemy within HomingRange of it.
        public const float SendPickPerStack = 0.5f;
        static float SendPickRange(Player p) => SendPick * (1f + SendPickPerStack * p.Stats.Homing / 2f);  // Homing Rounds give 2 turn a stack

        /// What a sent companion goes for: the enemy nearest your cursor (within SendPick of it), or just the cursor.
        void PickGoal(Player p, Minion m, float reach)
        {
            V2 at = p.Pos + (p.AimAt - p.Pos).LimitLength(reach);
            var e = NearestEnemy(at, SendPickRange(p), by: p.Id);
            m.GoalEnemy = e != null ? e.Id : 0;
            m.Goal = at;
            m.Sent = true;
            m.SentT = 0f;
        }

        // --- Railgun: the ion trail --------------------------------------------------------------

        /// Host, every tick for each enemy: a hold (CageT) runs out, and a Bone Guard mark fades (BoneGuard.cs).
        void TickCage(Enemy e, float dt)
        {
            if (e.CageT > 0f)
                e.CageT -= dt;
            TickBoneMark(e, dt);
        }

    }
}
