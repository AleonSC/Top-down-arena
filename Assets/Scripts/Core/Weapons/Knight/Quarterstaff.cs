using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Quarterstaff (Healer Knight; Docs/QuarterstaffRework.md; the motion is QuarterstaffMotion.cs).
    ///   - Chain: Sweep, Return Sweep, Halo, Lantern Slam, then it starts over. The next press counts once a step is Next of the way
    ///     through; StaffChainWindow after a step ends without one, the chain starts over. The step is Player.Combo's low bits, as the
    ///     Censer keeps its (the high bits count steps); each but the Alt moves you in a little on your own game (LocalStaff).
    ///       The sweeps and Halo hit what the lantern passes, as it passes (QuarterstaffMotion's Slices), each enemy once, and bat
    ///       enemy bullets back as your holy shots (big orbs too, never red aimed shots). Halo goes round and draws a ring on the
    ///       floor (HaloRadiusOf) that flares as it closes: it hits whoever in it the lantern missed, bats what's in it out and heals StaffHaloHeal.
    ///       The Slam is a ring in front of you that stuns, throws up and outward, bats every bullet in it back out and heals StaffSlamHeal.
    ///     Each enemy hit heals you and allies near you (StaffHitHeal; the first StaffHealHits a step).
    ///   - Radiance (Player.Radiance, replicated, 0 to RadianceMax): each enemy a sweep or Halo hits adds StaffSweepGain, each the Slam
    ///     hits StaffSlamGain. It never fades, and goes when the staff is put away.
    ///   - Alt (the weapon-action key) with full Radiance: Gathering Light. From GatherFrom to GatherBurst the light of every enemy within
    ///     GatherReach is drawn into the lantern (GatherDps) and on into you and the allies in reach (what it drains, at most
    ///     GatherHealMax a tick), and enemy bullets that come within GatherDrink of you go with it (not red aimed shots). Then all of it is let
    ///     go: GatherBurstDmg, a shove and a stun to the enemies, GatherBurstHeal to the allies, every bullet in reach gone. You can't move or
    ///     swing until GatherFree (Player.StaffGather, replicated, roots your own game); stunned or down, it's lost. Your game sends
    ///     Msg.WeaponDash (WeaponAlt.Gather); the host does the rest.
    /// Each step is one effect (FxKind.StaffStep), as is each Alt (StaffGather), each enemy struck (StaffHit) and each heal on its way to an
    /// ally (StaffMote): Game/QuarterstaffLook.cs, Game/Views/Models/StaffMoves.cs.
    public partial class Game
    {
        /// Its entry (KnightWeapons, Knight.cs): its numbers, its place in the lobby and its text.
        static WeaponDef QuarterstaffDef() => new WeaponDef
        {
            Damage = 12f, FireInterval = 0.5f, Reach = 145f,
            Id = WeaponId.Quarterstaff, BotAltHold = true, Kit = Kit.Knight, Role = Role.Healer, Choice = 0, Melee = true,
            BotAlt = QuarterstaffBotAlt,
            Name = "Quarterstaff",
            Desc = "Primary Fire: Sweep, Return Sweep, a Halo all round you, then a Lantern Slam that throws enemies in the air. Swings bat bullets back and heal you and allies.\n\nAlternative Fire: With full Radiance, Gathering Light: drains every enemy near you to heal you and allies, then bursts.",
            ExtraDesc = "Halo and the Lantern Slam 10% wider",
        };

        /// Its upgrade card (KnightCards, Knight.cs).
        static UpgradeDef QuarterstaffCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Quarterstaff }, MaxStacks = 2, Name = "Pilgrim's Staff", Desc = "Each Quarterstaff hit heals 1 more, and Radiance fills 25% faster",
            Apply = s => { s.StaffHealBonus += 1f; s.StaffGainMult += 0.25f; } };

        const float DeflectSpeed = 520f, DeflectDamage = 12f;

        public const float StaffChainWindow = 0.8f, StaffFxTail = 0.6f, StaffSlamLinger = 1.6f;  // ...; how long a step's effect outlasts it, and the Slam's mark its landing
        public static readonly float[] StaffMult = { 1f, 14f / 12f, 22f / 12f, 40f / 12f };     // each step's damage against the weapon's Damage (12, 14, 22, 40)
        public static readonly float[] StaffKnockOf = { 12f, 14f, 22f, 46f };                   // each step's push, px (the Slam's outward from its ring)
        public const float StaffHaloRadius = 132f, StaffHaloStun = 0.5f, StaffHaloUp = 12f;
        public const float StaffSlamAt = 106f, StaffSlamRadius = 115f, StaffSlamStun = 0.6f, StaffGrowPerShot = 0.1f;  // the ring's centre ahead of you, its size (it and Halo: +10% per extra projectile), the stun
        public const float StaffHitHeal = 2f, StaffHaloHeal = 4f, StaffSlamHeal = 6f, StaffHealRange = 220f, StaffMoteTime = 0.34f;  // StaffMoteTime: how long the light takes to an ally (the look; they're healed at once)
        public const int StaffHealHits = 4;
        public const int RadianceMax = 100, StaffSweepGain = 6, StaffSlamGain = 10;
        public const byte StaffHitMore = 10;  // StaffHit's code: the move, + this if it isn't the first it struck
        public const float GatherFrom = 0.3f, GatherBurst = 1.5f, GatherFree = 1.8f, GatherTick = 0.2f, GatherReach = 215f, GatherDrink = 90f;
        public const float GatherDps = 30f, GatherHealMax = 9f, GatherBurstDmg = 30f, GatherBurstHeal = 10f, GatherKnock = 30f, GatherUp = 16f, GatherStun = 0.5f;
        public static readonly Rgba StaffGold = new Rgba(1f, 0.83f, 0.42f);

        float staffAltLocalCd;   // your own game: the key's repeat guard (the host checks its own)

        float StaffGrow(Player p) => 1f + StaffGrowPerShot * ExtraShots(p);

        /// The Lantern Slam's ring, and Halo's: 10% more for each extra projectile.
        public float SlamRadiusOf(Player p) => StaffSlamRadius * StaffGrow(p);
        public float HaloRadiusOf(Player p) => StaffHaloRadius * StaffGrow(p);

        /// The staff's reach against its base (upgrades), and its moves' px by it.
        public static float StaffFar(Player p) => MeleeReach(p, p.Weapon.Reach) / QuarterstaffMotion.BaseReach;

        /// The chain step a player is on (1 to 4; 0 at rest).
        public static int QuarterstaffStepOf(Player p) => QuarterstaffMotion.StepOf(p.Combo);

        /// How full the gauge is, 0 to 1.
        public static float RadianceFrac(Player p) => Math.Min(1f, p.Radiance / (float)RadianceMax);

        /// Host: one press of the primary with the Quarterstaff (from FireKnightWeapon): the next step of the chain.
        void FireQuarterstaff(Player p, float aim, float dmg, int extra)
        {
            if (p.StaffGather)
                return;  // the Alt holds the staff
            int last = QuarterstaffMotion.StepOf(p.Combo);
            int step = last >= 1 && last < QuarterstaffMotion.Slam && p.ComboT > 0f ? last + 1 : 1;
            p.Combo = ((((p.Combo >> 3) + 1) & 31) << 3) | step;
            var m = QuarterstaffMotion.Of(step);
            float rate = Math.Max(0.2f, FireRate(p)), dur = m.Len / rate, far = StaffFar(p), hit = p.Weapon.Damage * dmg * StaffMult[step - 1];
            p.ComboT = dur + StaffChainWindow;
            p.FireCd = dur * m.Next;
            int group = ++sweepCount;
            if (step == QuarterstaffMotion.Slam)
            {
                var s = StaffSwing(p, step, group, aim, 0f, hit, m.Land / rate);
                s.Circle = SlamRadiusOf(p);
                s.CircleAt = StaffSlamAt * far;
                s.Stun = StaffSlamStun;
                s.StarStun = true;  // dazed, stars over its head (not frozen)
                s.Launch = LaunchAir;  // up in the air (Launch.cs)
                s.Heavy = true;
                s.NoCut = true;  // its ring bats the bullets instead (StaffLanded)
                s.StaffRing = true;
                s.Sound = Sfx.QuarterstaffSlam;
                QueueSwing(s);
            }
            else
            {
                bool halo = step == QuarterstaffMotion.Halo, first = true;
                foreach (var q in m.Slices(m.CutFrom, m.CutTo))
                {
                    var s = StaffSwing(p, step, group, aim + q.Mid, halo ? HaloRadiusOf(p) * far : p.Weapon.Reach * far, hit, q.T / rate);
                    s.HalfArc = q.Half;
                    s.Deflect = true;
                    s.Slice = !first;
                    if (first && !halo)
                        s.Sound = Sfx.QuarterstaffSwipe;
                    if (halo)
                        HalberdBlow(s, StaffKnockOf[step - 1], StaffHaloUp, StaffHaloStun);
                    QueueSwing(s);
                    first = false;
                }
                if (halo)  // the ring closes: whoever the lantern didn't pass
                {
                    var s = StaffSwing(p, step, group, aim, HaloRadiusOf(p) * far, hit, m.CutTo / rate + 0.01f);
                    s.HalfArc = MathX.Pi;
                    s.Slice = s.NoCut = s.StaffRing = true;
                    HalberdBlow(s, StaffKnockOf[step - 1], StaffHaloUp, StaffHaloStun);
                    QueueSwing(s);
                }
            }
            // The whole move, drawn from its age: Radius carries who and which step.
            BroadcastFx(FxKind.StaffStep, p.Pos, p.Pos + V2.FromAngle(aim) * (QuarterstaffMotion.BaseReach * far), StaffGold, p.Id * 10 + step,
                dur + (step == QuarterstaffMotion.Slam ? StaffSlamLinger : StaffFxTail), step == QuarterstaffMotion.Halo ? Sfx.QuarterstaffHalo : Sfx.None);
        }

        Swing StaffSwing(Player p, int step, int group, float aim, float reach, float dmg, float delay)
        {
            return new Swing { Owner = p.Id, Aim = aim, Reach = reach, Dmg = dmg, Delay = delay, Sweep = group, NoFx = true, StaffStep = (byte)step, Knock = StaffKnockOf[step - 1],
                HealPerHit = StaffHitHeal + p.Stats.StaffHealBonus };  // each enemy hit heals you and allies near you (Pilgrim's Staff: more)
        }

        /// Host, from LandSwing: (a slice of) a step landed on `hits`: a mark on each, Radiance, the healing; a ring bats the bullets in it back out.
        /// True: the first that step has struck.
        bool StaffLanded(Player p, Swing s, V2 circleAt, List<Enemy> hits)
        {
            bool first = p.StaffHitSweep != s.Sweep;
            if (first && hits.Count > 0)
            {
                p.StaffHitSweep = s.Sweep;
                p.StaffMended = 0;
            }
            bool slam = s.StaffStep == QuarterstaffMotion.Slam;
            if (hits.Count > 0)
            {
                p.StaffCarry += hits.Count * (slam ? StaffSlamGain : StaffSweepGain) * p.Stats.StaffGainMult;  // (the fraction carries over)
                int whole = (int)(p.StaffCarry + 0.001f);
                p.StaffCarry -= whole;
                p.Radiance = (byte)Math.Min(RadianceMax, p.Radiance + whole);
            }
            float turn = s.StaffStep == QuarterstaffMotion.Return || s.StaffStep == QuarterstaffMotion.Halo ? MathX.Pi / 2f : -MathX.Pi / 2f;
            for (int i = 0; i < hits.Count && i < 6; i++)
            {
                V2 from = slam ? circleAt : p.Pos;
                float way = s.StaffRing ? (hits[i].Pos - from).Angle : s.Aim + turn;  // (a ring throws out, the lantern bats along its swing)
                StaffHitCue(hits[i], p, way, s.StaffStep + (first && i == 0 ? 0 : StaffHitMore));
            }
            int counted = Math.Min(hits.Count, StaffHealHits - (hits.Count > 0 ? p.StaffMended : 0));
            p.StaffMended += counted;
            float heal = counted * s.HealPerHit;
            if (s.StaffRing)
            {
                DeflectInCircle(p, circleAt, slam ? s.Circle : s.Reach);
                heal += (slam ? StaffSlamHeal : StaffHaloHeal) + p.Stats.StaffHealBonus;
            }
            StaffMend(p, heal, StaffHealRange, circleAt + V2.FromAngle(s.Aim) * (slam ? 0f : s.Reach * 0.9f), s.StaffRing ? slam ? 3 : 2 : 1);
            return first;
        }

        void StaffHitCue(Enemy e, Player p, float way, int code) =>
            BroadcastFx(FxKind.StaffHit, e.Pos - V2.FromAngle(way) * (e.Radius * 0.4f), new V2(p.Id, code), StaffGold, way, 0.6f, Sfx.None);

        /// Heals you and every ally within `range` by `amount`, a mote of light going out to each of them from `from` (`size`: 1 to 3).
        void StaffMend(Player p, float amount, float range, V2 from, int size)
        {
            if (amount <= 0f)
                return;
            foreach (var q in Players.Values)
            {
                if (q.Downed || q.Pos.FartherThan(p.Pos, range + q.Def.BodyR) || Heal(q, amount, p) <= 0f || q.Id == p.Id || size <= 0)
                    continue;
                BroadcastFx(FxKind.StaffMote, from, new V2(q.Id, size), StaffGold, p.Id, StaffMoteTime + 0.1f, Sfx.None);
                LightMark(q, 1, StaffMoteTime, size > 2);
            }
        }

        readonly List<Bullet> staffBatted = new List<Bullet>();

        /// Enemy bullets in a ring (big orbs too, never red aimed shots) batted straight out from its centre as your own shots of `kind`.
        int DeflectInCircle(Player p, V2 at, float radius, byte kind = Defs.HolyShot)
        {
            var hit = staffBatted;
            hit.Clear();
            foreach (var b in Bullets.Values)
                if (Defs.IsEnemyShot(b.Kind) && !Defs.Unblockable(b.Kind) && b.Pos.WithinReach(at, radius + b.Radius))
                    hit.Add(b);
            foreach (var b in hit)
            {
                KillBullet(b.Id);
                V2 away = b.Pos - at;
                away = away.IsZero ? V2.FromAngle(p.Aim) : away.Normalized();
                SpawnBullet(kind, b.Pos, away * DeflectSpeed, 0f, 1f, DeflectDamage * p.Stats.DmgMult, p.Id);
            }
            return hit.Count;
        }

        /// Host: the weapon-action key with the Quarterstaff: Gathering Light, if the gauge is full.
        void HostGather(Player p)
        {
            if (p.Weapon.Id != WeaponId.Quarterstaff || p.StaffGather || p.Radiance < RadianceMax || p.Downed || p.StunT > 0f || p.SwallowT > 0f || p.ParryActive || State == MatchState.GameOver)
                return;
            p.Radiance = 0;
            p.StaffCarry = 0f;
            p.StaffGather = true;
            p.StaffGatherT = 0f;
            ResetStaffChain(p);
            p.FireCd = GatherFree;
            BroadcastFx(FxKind.StaffGather, p.Pos, p.Pos + V2.FromAngle(p.Aim), StaffGold, p.Id, QuarterstaffMotion.Of(QuarterstaffMotion.Gather).Len + StaffFxTail, Sfx.QuarterstaffGather);
        }

        /// Host, every tick: the chain forgets its place, Radiance goes with the staff, the Alt drains.
        void TickStaff(float dt)
        {
            foreach (var p in Players.Values)
            {
                if (p.Weapon.Id != WeaponId.Quarterstaff)
                {
                    p.Radiance = 0;
                    p.StaffGather = false;
                    continue;
                }
                if (QuarterstaffMotion.StepOf(p.Combo) != 0 && ((p.ComboT -= dt) <= 0f || p.Downed))
                    p.Combo = (byte)(p.Combo & ~7);  // back to the Sweep (the swing count stays)
                if (p.StaffGather)
                    TickGather(p, dt);
            }
        }

        void TickGather(Player p, float dt)
        {
            float t0 = p.StaffGatherT, t1 = p.StaffGatherT = t0 + dt;
            if (p.Downed || p.StunT > 0f || t1 >= GatherFree)
            {
                p.StaffGather = false;
                return;
            }
            if (t1 < GatherFrom || t0 >= GatherBurst)
                return;
            if (t1 >= GatherBurst)
            {
                LandGather(p);
                return;
            }
            PopShots(p.Pos, GatherDrink);
            int k0 = (int)Math.Floor((Math.Max(t0, GatherFrom) - GatherFrom) / GatherTick), k1 = (int)Math.Floor((t1 - GatherFrom) / GatherTick);
            if (k1 <= k0 && t0 >= GatherFrom)
                return;
            float dmg = GatherDps * GatherTick * p.Stats.DmgMult, drained = 0f;
            foreach (var e in FoesInCircle(p.Pos, GatherReach, by: p.Id))
            {
                WeaponHurt(e, dmg, p.Id);
                drained += dmg;
            }
            StaffMend(p, Math.Min(drained, GatherHealMax), GatherReach, p.Pos, 0);  // (the threads to them show it: no motes)
        }

        /// All it has drawn, let go at once.
        void LandGather(Player p)
        {
            PopShots(p.Pos, GatherReach);
            float dmg = GatherBurstDmg * p.Stats.DmgMult;
            bool first = true;
            foreach (var e in FoesInCircle(p.Pos, GatherReach, by: p.Id))
            {
                V2 away = AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim));
                StaffHitCue(e, p, away.Angle, QuarterstaffMotion.Gather + (first ? 0 : StaffHitMore));
                first = false;
                WeaponHurt(e, dmg, p.Id);
                ModHit(e, p.Id, dmg, Defs.KnightSlash, away);
                Daze(e);
                if (e.Def.IsBoss)
                    continue;
                Stun(e, GatherStun);
                Launch(e, HbAir(GatherUp));
                PushFoe(e, away * GatherKnock);
            }
            StaffMend(p, GatherBurstHeal + p.Stats.StaffHealBonus, GatherReach, p.Pos, 3);
        }

        /// Raising the parry cancels the chain (ResetAttackChains): back to the Sweep, a step still winding up never lands.
        void ResetStaffChain(Player p)
        {
            p.Combo = (byte)(p.Combo & ~7);
            p.ComboT = 0f;
            if (!p.StaffGather)
                p.FireCd = 0f;
            pendingSwings.RemoveAll(s => s.Owner == p.Id && s.StaffStep > 0 && s.Delay > 0f);
        }

        // --- Your own game ------------------------------------------------------------------------------------------

        int staffCountSeen = -1;

        /// Your own game: each step carries you in a little if you're standing still, and the weapon-action key is Gathering Light once the gauge is full.
        void LocalStaff(Player me, V2 move, bool weaponAction, V2 aimAt, float dt)
        {
            staffAltLocalCd -= dt;
            if (me.Weapon.Id != WeaponId.Quarterstaff)
            {
                staffCountSeen = -1;
                return;
            }
            TickStepIn(me, move, dt);
            int count = me.Combo >> 3;
            var m = QuarterstaffMotion.Of(QuarterstaffMotion.StepOf(me.Combo));
            if (staffCountSeen >= 0 && count != staffCountSeen && m != null)
                StepIn(m.StepAt, m.StepTime, m.StepIn);
            staffCountSeen = count;
            if (!weaponAction || staffAltLocalCd > 0f || me.Radiance < RadianceMax || me.StaffGather)
                return;
            staffAltLocalCd = 0.4f;  // (until the host's answer comes back)
            SendWeaponAlt(WeaponAlt.Gather, aimAt);
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): Gathering Light with full Radiance, among a few enemies or with an ally near to heal.
        static bool QuarterstaffBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            if (me.Radiance < RadianceMax || me.StaffGather || late || v.ShootAt == null || v.ShootD > GatherReach * 0.8f)
                return false;
            bool hurt = me.Hp < me.MaxHp * 0.6f || v.Lowest != null && v.Lowest.Hp < v.Lowest.MaxHp * 0.6f && !v.Lowest.Pos.FartherThan(me.Pos, GatherReach);
            return g.Tap(hurt || g.EnemiesNear(me.Pos, GatherReach * 0.8f) >= 2, 0.5f);
        }

        /// The Quarterstaff parries as it swings: enemy bullets in the arc (big orbs too, but never red aimed shots) are
        /// batted back out the way the staff was swinging, as the swinger's own holy shots.
        int DeflectBullets(Player p, V2 origin, float aim, float reach, float halfArc)
        {
            var hit = swingDeflected;
            hit.Clear();
            foreach (var b in Bullets.Values)
            {
                if (!Defs.IsEnemyShot(b.Kind) || Defs.Unblockable(b.Kind))
                    continue;
                if (b.Pos.FartherThan(origin, reach + b.Radius) || AngleTo(origin, b.Pos, aim) > halfArc)
                    continue;
                hit.Add(b);
            }
            foreach (var b in hit)
            {
                KillBullet(b.Id);
                V2 away = (b.Pos - origin).Normalized();
                if (away.IsZero)
                    away = V2.FromAngle(aim);
                SpawnBullet(Defs.HolyShot, b.Pos, away * DeflectSpeed, 0f, 1f, DeflectDamage * p.Stats.DmgMult, p.Id);
            }
            if (hit.Count > 0)
                BroadcastFx(FxKind.Spark, origin + V2.FromAngle(aim) * reach * 0.6f, new Rgba(1f, 0.92f, 0.6f), 26f, 0.25f, Sfx.Clang);
            return hit.Count;
        }
    }
}
