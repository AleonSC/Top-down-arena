using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Hemomancer: health is its resource. Every 1st ability and some weapons cost health, never below the blood floor
    /// (HemoFloor, 20%). It hits 15% harder (BloodMight), and up to 40% more the more health it's missing (Blood Price). It has
    /// no lifesteal of its own: some kills drop a blood orb only it drinks (Combat.cs DropBloodOrb). Tanks turn health into
    /// protection, healers give their own health away, and DPS are strongest near death.
    public partial class Game
    {
        // (The Gore Mortar: GoreMortar.cs, RedLeap.cs.) Its pools slow enemies and congeal after PoolCongeal: a look only, it never stops them.
        const float BloodPriceMax = 0.4f;

        // --- Weapons ------------------------------------------------------------------

        /// A Hemomancer weapon's attack. `extra` is the number of extra projectiles; each weapon uses them its own way.
        void FireBloodWeapon(Player p, float aim, V2 dir, V2 muzzle, float dmg, int extra)
        {
            var w = p.Weapon;  // its Speed, Life, Damage, Reach and Grow (Defs)
            switch (w.Id)
            {
                case WeaponId.BloodLash:
                    FireBloodLash(p, aim, dmg, extra);  // the chain's next step (BloodLash.cs)
                    break;
                case WeaponId.BloodBlast:
                    FireBloodBlast(p, aim, dmg, extra);  // the chain of blood weapons (BloodBlast.cs)
                    break;
                case WeaponId.GoreMortar:
                    FireGoreMortar(p, dmg, extra);  // Three Shells: the chain's next one (GoreMortar.cs)
                    break;
                case WeaponId.LeechTendrils:
                    break;  // never a volley: ThreshTrigger and TickThresher play it (LeechTendrils.cs)
                case WeaponId.VeinTether:
                    FireVein(p, aim, dmg, extra);  // a tick of the beam (VeinTether.cs)
                    break;
                case WeaponId.TransfusionDarts:
                {
                    // (its chain goes from TickThirstyDarts: TransfusionDarts.cs; this is a volley something else fires)
                    int n = 1 + extra;
                    for (int i = 0; i < n; i++)
                        ThrowDart(p, Fanned(aim, i, n, 0.08f), w.Damage * dmg);
                    break;
                }
                case WeaponId.SanguineOrb:
                    break;  // never a volley: VolleyTrigger and TickBloodVolley play it (SanguineOrb.cs)
                case WeaponId.Implosion:
                {
                    FireImplosion(p, dmg * (casting && !firingWeapon ? castPower : 1f), extra);  // Blood Moons on the enemy under the cursor (Implosion.cs; ImplodeReady made sure there is one)
                    break;
                }
                case WeaponId.HeartFlail:
                    break;  // never a volley: HfTrigger and TickHeartFlail swing and spin it (HeartFlail.cs)
                case WeaponId.BloodBrawler:
                    FireBloodBrawler(p, dmg, extra);  // the Puppet Fists' string (BloodBrawler.cs)
                    break;
            }
        }

        // --- Leech Tendrils (the weapon itself: LeechTendrils.cs, SwallowWhole.cs; the Arterial Spray uses the arc too) -----------

        readonly List<Enemy> graspNew = new List<Enemy>();
        V2 graspFrom;  // the holder, for the sort (one comparer made once, not a closure every time)
        Comparison<Enemy> graspByDist;

        /// Is the enemy (its body) within an arc `arc` wide in front of you?
        public static bool InGraspArc(V2 from, float aim, V2 pos, float radius, float arc)
        {
            V2 rel = pos - from;
            float d = rel.Length;
            if (d <= radius)
                return true;
            float cos = (rel.X * (float)Math.Cos(aim) + rel.Y * (float)Math.Sin(aim)) / d;
            float off = (float)Math.Acos(Math.Max(-1f, Math.Min(1f, cos))), slack = (float)Math.Asin(radius / d);
            return off <= arc / 2f + slack;
        }

        // --- Implosion's targeting (the weapon itself: Implosion.cs; the Blood Brawler uses it too) ---------------------

        /// Implosion only fires with an enemy under the cursor, the Blood Brawler with one near it; otherwise holding fire waits (and keeps the cooldown).
        bool ImplodeReady(Player p) => p.Weapon.Id == WeaponId.BloodBrawler ? BfTarget(p, p.AimAt) != null  // (BloodBrawler.cs)
            : p.Weapon.Id != WeaponId.Implosion || ImplodeTarget(p, p.AimAt) != null;

        /// Shot i of n, fanned out `step` radians apart around the aim (a lone shot flies straight). Use this for any spread.
        public static float Fanned(float aim, int i, int n, float step) => aim + (n == 1 ? 0f : (i / (n - 1f) - 0.5f) * step * (n - 1));

        /// What a Hemomancer's shot does when it hits, after the damage (dmg) is dealt.
        void BloodShotHit(Bullet b, Enemy e, float dmg)
        {
            if (b.Kind < Defs.BloodShot || b.Kind > Defs.BloodBrawlerShot)
                return;
            Player p;
            if (!Players.TryGetValue(b.Owner, out p) || p.Downed)
                return;
            switch (b.Kind)
            {
                case Defs.TransfuseShot:
                    Heal(p, TransfuseSteal, p);  // a sliver of the enemy's blood (it's for giving, not for soloing)
                    break;
                case Defs.VeinShot:
                {
                    // Split between you and the nearest ally (all yours if no one is near).
                    var ally = VeinAlly(p);
                    float heal = dmg * (VeinSteal + p.Stats.VeinStealBonus);  // (Lifeline: more)
                    if (ally == null)
                        Heal(p, heal, p);
                    else
                    {
                        Heal(p, heal * 0.5f, p);
                        Heal(ally, heal * 0.5f, p);
                    }
                    break;
                }
            }
        }

        // --- Health as a resource ---------------------------------------------------------

        /// The blood floor: no health cost, toggle or drain takes you under this share of your max health (only enemies
        /// can), so spending health never downs you. Shown as a line on the health bar.
        public const float HemoFloor = 0.2f;
        public const float BloodMight = 0.15f;  // a Hemomancer's flat damage bonus (BloodDamageMult)
        public static float HealthFloor(Player p) => Math.Max(1f, p.MaxHp * HemoFloor);
        public static bool AtHealthFloor(Player p) => p.Hp <= HealthFloor(p) + 0.01f;

        /// Spend health, never below the blood floor (or nothing while down). Returns how much was actually paid; the
        /// session recording counts it as health spent on `what`, not damage taken.
        float PayHealth(Player p, float cost, string what)
        {
            cost *= p.Stats.HealthCostMult;  // Bloodthirst (the Hemomancer's class card)
            if (p.Downed || cost <= 0f)
                return 0f;
            float paid = Math.Max(0f, Math.Min(cost, p.Hp - HealthFloor(p)));
            p.Hp -= paid;
            return paid;
        }

        float castPaid;  // health paid for the ability being cast (Hemomancer abilities scale with it)

        /// Host, as an ability is cast: pay its health cost, if it has one. What the blood floor leaves unpaid goes on the
        /// cooldown instead: nothing paid doubles it, half paid adds half.
        void PayAbilityCost(Player p, int slot, AbilityId id)
        {
            castPaid = 0f;
            if (id == AbilityId.None)
                return;
            var d = Upgrades.Ability(id);
            if (d.HealthCost > 0f)
            {
                float want = (d.CostsCurrent ? p.Hp : p.MaxHp) * d.HealthCost;
                castPaid = PayHealth(p, want, d.Name);
                float owed = want * p.Stats.HealthCostMult;
                if (owed > 0f && castPaid < owed - 0.01f && !p.Downed)
                {
                    p.Slots[slot].Timer += Cooldown(p, slot) * (1f - castPaid / owed);
                    SendSlot(p, slot);  // (that player's own game runs its cooldowns)
                }
            }
            if (castPaid >= 1f)  // blood spurts off you: you can see what it cost
                BroadcastFx(FxKind.Bleed, p.Pos, new V2(p.Id, 0f), new Rgba(0.85f, 0.12f, 0.2f), castPaid, 0.55f, Sfx.None);
        }

        /// A real Hemomancer: its class, not a Wildcard with borrowed blood gear (class passives don't come with borrowed gear).
        public static bool IsHemomancer(Player p) => p.Kit == Kit.Hemomancer && p.Role != Role.Wildcard;

        /// Blood Price: a Hemomancer deals 15% more damage (BloodMight, owner Nov 26: pays for the risk of spending its own
        /// health; class only, so a Wildcard with blood weapons doesn't get it), and up to 40% more
        /// the more health it's missing (full bonus at the blood floor, HemoFloor). Applied in HurtEnemy, with Blood Boil's share.
        float BloodDamageMult(Player p)
        {
            float boil = BoilDmgMult(p);  // Blood Boil (BloodBoil.cs), whatever the class (a Wildcard can pick it)
            if (!IsHemomancer(p) || p.MaxHp <= 0f)
                return boil;
            float missing = Math.Max(0f, Math.Min(1f, (1f - p.Hp / p.MaxHp) / (1f - HemoFloor)));
            return (1f + BloodMight) * (1f + BloodPriceMax * missing) * boil;
        }

        /// Healing from damage dealt (HurtEnemy): Blood Debt's 15% while it runs, and a boss's blood paying the debt back
        /// (BloodDebt.cs). The Hemomancer has no lifesteal of its own (owner Nov 26): its kills drop its own health orbs.
        void BloodLifesteal(Player p, Enemy e, float dealt)
        {
            if (p.Downed || dealt <= 0f)
                return;
            float frac = 0f;
            if (p.DebtT > 0f)
                frac += DebtSteal;
            if (frac > 0f)
                Heal(p, dealt * frac, p);
            if (p.Debt > 0f && e.Def.IsBoss)
                RepayDebt(p, dealt * DebtBossShare * p.DebtRepay, e.Pos, false);
        }

        /// This enemy goes for `p` for a while (the tip of a Blood Lash's Flay, a bite of the Burst Pool).
        void TauntEnemy(Player p, Enemy e, float time)
        {
            e.TargetId = p.Id;
            e.RetargetT = Math.Max(e.RetargetT, time);
        }

        // --- Abilities ------------------------------------------------------------------

        /// The Hemomancer (Kit.Hemomancer): FireBloodWeapon, BloodAbility, TickHemomancers, BloodShotHit. See KitDef (Classes.cs) for what each hook does.
        internal static readonly KitDef HemomancerKit = new KitDef
        {
            Id = Kit.Hemomancer, Name = "Hemomancer", Icon = "class_hemomancer",
            Blurb = "Blood magic: health is your resource. Every 1st ability costs a share of your health (never below 20%: what you can't pay lengthens the cooldown), your kills drop health orbs only you can drink, you deal 15% more damage and hit harder still the lower your health (up to +40% more), and you never take wounds. Shorter cooldowns make up for it. Full health and normal speed: live on the edge.",
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireBloodWeapon(p, aim, dir, muzzle, dmg, extra),
            Ability = (g, p, id, target) => g.BloodAbility(p, id, target),
            Tick = (g, dt) => g.TickHemomancers(dt),
            OnShotHit = (g, b, e, hit) => g.BloodShotHit(b, e, hit),  // Hemomancer shots drain, pool and drop orbs
            OnKill = (g, e) => { g.DebtKill(e); g.BlastKill(e); g.GolemKill(e); g.SacKill(e); g.FreezeKill(e); },  // a kill pays back Blood Debt (BloodDebt.cs), sends Blood Blast stacks home (BloodBlast.cs), grows a Blood Golem a coat (BloodGolem.cs) and heals a Blood Freeze's caster (BloodFreeze.cs)
        };

        /// The Hemomancer's weapons (Kit.Hemomancer; FireBloodWeapon).
        /// Each entry's Kit, Role and Choice place it in the lobby (Defs.Weapons gathers every class's list).
        internal static readonly WeaponDef[] HemomancerWeapons =
        {
            // Tank
            BloodLashDef(),
            GoreMortarDef(),
            LeechTendrilsDef(),
            BloodBlastDef(),
            // Healer
            TransfusionDartsDef(),
            SanguineOrbDef(),
            VeinTetherDef(),
            HeartFlailDef(),
            // DPS
            NeedleSwarmDef(),
            ImplosionDef(),
            BloodBrawlerDef(),
            EmbolusSpearsDef(),
        };

        /// The Hemomancer's own upgrade cards. One for an ability or weapon is in that one's file (`XCard`); the class's own is written here.
        /// Upgrades.All gathers every class's list (Docs/UpgradePools.md).
        internal static readonly UpgradeDef[] HemomancerCards =
        {
            BloodBlastCard(),
            EmbolusSpearsCard(),
            BloodShellCard(),
            BloodWallCard(),
            ExsanguinateCard(),
            BloodGiftCard(),
            BloodFreezeCard(),
            MartyrCard(),
            ArterialSprayCard(),
            BloodDebtCard(),
            VeinRushCard(),
            ThornBloomCard(),
            BloodTotemCard(),
            ClotCrystalsCard(),
            new UpgradeDef { Rarity = Rarity.Rare, Kit = Arena.Kit.Hemomancer, MaxStacks = 2, Name = "Bloodthirst", Desc = "Your abilities cost 20% less health, and each kill heals you 2",
                Apply = s => { s.HealthCostMult *= 0.8f; s.KillHeal += 2f; } },
            BloodLashCard(),
            GoreMortarCard(),
            LeechTendrilsCard(),
            TransfusionDartsCard(),
            SanguineOrbCard(),
            VeinTetherCard(),
            HeartFlailCard(),
            NeedleSwarmCard(),
            ImplosionCard(),
            BloodBrawlerCard(),
        };

        /// The Hemomancer's abilities and ultimates: every 1st ability costs health. Each one's entry is in its ability's own file, with its numbers and code. (Upgrades.Abilities gathers every class's list.)
        internal static readonly AbilityDef[] HemomancerAbilities =
        {
            BloodShellDef(),
            BloodWallDef(),
            ExsanguinateDef(),
            BloodGiftDef(),
            BloodFreezeDef(),
            MartyrDef(),
            ClotCrystalsDef(),
            ArterialSprayDef(),
            BloodDebtDef(),
            VeinRushDef(),
            ThornBloomDef(),
            BloodTotemDef(),
            VeinTitheDef(),
            BloodbathDef(),
            SanguineRainDef(),
            CrimsonHarvestDef(),
        };

        /// Hemomancer abilities and ultimates. Returns false if `id` isn't one. castPaid is what this cast cost.
        bool BloodAbility(Player p, AbilityId id, V2 target)
        {
            var s = p.Stats;
            bool cap = castMastered;
            float pw = castPower;
            var blood = new Rgba(0.85f, 0.12f, 0.2f);
            switch (id)
            {
                case AbilityId.BloodShell:
                    CastBloodShell(p, pw, cap, blood);  // BloodShell.cs: held, not timed
                    return true;
                case AbilityId.BloodWall:
                    OpenBloodWall(p, pw, cap);  // BloodWall.cs: a toggle, laid as you walk
                    return true;
                case AbilityId.Exsanguinate:
                    CastExsanguinate(p, cap, blood);  // Exsanguinate.cs: the limbs seize them, the drain and the slam come later
                    return true;
                case AbilityId.BloodGift:
                    CastBloodGift(p, cap, pw, blood);  // BloodGift.cs
                    return true;
                case AbilityId.BloodFreeze:
                {
                    CastBloodFreeze(p, cap, s.FreezeBonusTime);  // BloodFreeze.cs
                    return true;
                }
                case AbilityId.Martyr:
                    CastMartyr(p, target, cap, pw, blood);  // Martyr.cs
                    return true;
                case AbilityId.ArterialSpray:
                    OpenSpray(p, pw, cap);  // ArterialSpray.cs: a toggle, not timed
                    return true;
                case AbilityId.BloodDebt:
                    BorrowDebt(p, pw, cap);  // BloodDebt.cs
                    return true;
                case AbilityId.VeinRush:
                    CastVeinRush(p, target, pw, cap);  // VeinRush.cs
                    return true;
                case AbilityId.ThornBloom:
                    CastThornBloom(p, pw, cap);  // ThornBloom.cs
                    return true;
                case AbilityId.BloodTotem:
                    CastBloodTotem(p, target, pw, cap);  // BloodTotem.cs
                    return true;
                case AbilityId.ClotCrystals:
                    CastClotCrystals(p, cap);  // ClotCrystals.cs
                    return true;

                // Ultimates
                case AbilityId.VeinTithe:
                {
                    CastTithe(p, cap);  // VeinTithe.cs
                    return true;
                }
                case AbilityId.BloodGolem:
                    CastGolem(p, cap);  // BloodGolem.cs
                    return true;
                case AbilityId.SacrificialRitual:
                    CastSacrifice(p, cap);  // SacrificialRitual.cs
                    return true;
                case AbilityId.Bloodbath:
                    CastBloodbath(p, cap);  // Bloodbath.cs
                    return true;
                case AbilityId.BloodRitual:
                    CastRitual(p, target, cap);  // BloodRitual.cs
                    return true;
                case AbilityId.BloodGarden:
                    CastGarden(p, cap);  // BloodGarden.cs
                    return true;
                case AbilityId.SanguineRain:
                    CastRain(p, cap);  // SanguineRain.cs
                    return true;
                case AbilityId.CrimsonHarvest:
                    CastHarvest(p, cap);  // CrimsonHarvest.cs
                    return true;
            }
            return false;
        }

        // --- Timed effects ---------------------------------------------------------------

        /// Host, every tick: Blood Wall drains and is laid, Blood Debt's window runs out, Arterial Spray gushes.
        void TickHemomancers(float dt)
        {
            TickCoats(dt);  // (SanguineOrb.cs)
            TickRain(dt);  // SanguineRain.cs
            TickTithe(dt);  // VeinTithe.cs
            foreach (var p in Players.Values)  // a Bloodbath cleared with the wave's zones: its channel's time goes too (Bloodbath.cs)
                if (p.UltT > 0f && p.Slots[Upgrades.UltSlot].Id == AbilityId.Bloodbath && ActiveBath(p) == null)
                    p.UltT = 0f;
            TickReels(dt);  // Exsanguinate.cs
            TickBloodLash(dt);  // BloodLash.cs: its chains, the Spine Splitter's rip
            TickBloodBrawler(dt);  // BloodBrawler.cs: the string, the mark, the Puppet Flail
            TickImplosion(dt);  // Implosion.cs: the Blood Moons out, their falls and blasts; DeadWeight.cs
            TickThornBloom(dt);  // ThornBloom.cs: needles and tendrils landing
            TickBloodTotems(dt);  // BloodTotem.cs: the hands slow (and, mastered, drain) what they hold
            foreach (var p in Players.Values)
            {
                if (p.Downed)
                {
                    EndBloodWall(p);  // BloodWall.cs
                    ForfeitDebt(p, false);  // BloodDebt.cs
                    if (p.SprayOn)
                        CloseSpray(p, false);  // ArterialSpray.cs
                    p.Clot = 0;
                    continue;
                }
                if (p.Clot > 0 && (p.ClotT -= dt) <= 0f)  // Clot holds while you keep hitting, then fades a stack at a time
                {
                    p.Clot--;
                    p.ClotT = ClotFade;
                }
                TickBloodWall(p, dt);  // BloodWall.cs
                TickDebt(p, dt);   // BloodDebt.cs
                TickSpray(p, dt);  // ArterialSpray.cs
            }
        }

        // --- Network: the player's Hemomancer fields (SyncPlayer) ---

        void SyncHemomancer(NetSync s, Player p)
        {
            int reserve = (int)p.BloodReserve;
            s.Byte(ref reserve);
            if (s.Reading)
                p.BloodReserve = reserve;
            s.Float(ref p.CoatT);
        }
    }
}
