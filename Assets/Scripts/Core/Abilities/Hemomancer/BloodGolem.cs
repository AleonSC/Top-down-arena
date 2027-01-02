using System;
using System.Collections.Generic;

namespace Arena
{
    /// Blood Golem: the Tank Hemomancer's third ultimate (key 2 of the lobby's Ultimate row; Vein Tithe stays the default, Bloodbath
    /// is key 1). Docs/BloodGolemRework.md. You pile blood onto yourself in coats and rise waist-high out of your own pool as a giant made of them.
    ///   - Gather (GolGather s, you walk at GolMoveGather): every blood stack (Blood Blast's) and bleed stack on an enemy within
    ///     GolGatherRadius is torn off one at a time and becomes a coat (GolRipDamage to it). From GolPayFrom s the coats the stacks
    ///     didn't cover are paid from your health, GolCoatCost of max health each, up to GolCoatsMax (a cost you can't pay, at 1 HP,
    ///     adds nothing). Every enemy goes for you from the cast, as Stone Colossus does.
    ///   - Form: a shove round you; each coat is GolCoatArmor of your max health in blood armour that takes every hit before your
    ///     health (GolSoak, from Damage). GolTime s (mastered GolTimeMastered), at GolMove speed.
    ///   - Fire, Golem Fist (the weapon is put away): a hook, a backhand, then a Slam, each landing GolFistLand or GolSlamLand s after it starts
    ///     (`GolemStrike`), the way you aim by then. A fist hits GolFistDamage in a GolFistHalf cone out to GolFistReach; the Slam GolSlamDamage to everything within GolSlamRadius, stunning GolSlamStun. Every hit adds a blood stack.
    ///   - Alt, Hurl Clot (GolClotCd): the giant throws its own fist (a coat) up to GolClotRange: GolClotDamage within GolClotRadius where it
    ///     lands and a Gore Mortar pool (ZoneKind.BloodPool) for GolClotPool s.
    ///   - An enemy the golem kills grows a coat back (up to GolCoatsMax).
    ///   - Collapse (time, armour gone, down, the wave over, or the slot changed): each coat left bursts for GolBurstDamage (mastered
    ///     GolBurstMastered) within GolBurstRadius, gives you back GolBurstHeal of your max health and allies in it GolBurstAllyHeal of theirs.
    /// All damage scales by your damage. Replicated: Player.GolT (time left, 0 = off), GolAge (since the cast), GolCoats (armour in coats,
    /// fractional; the gather's count before it forms) and GolPunch (the punch number plus how far it is, 0..1, over GolSwing s).
    /// FxKind.GolemFx is everything it puts in the arena: its kind and whose it is in Radius (`GolFx`, `GolFxKind`, `GolFxIs`).
    /// The look: Game/Views/Models/BloodGolemMoves.cs; from above and with Visual effects off: Game/BloodGolemLook.cs.
    public partial class Game
    {
        public const float GolGather = 2f, GolTime = 10f, GolTimeMastered = 13f;
        public const int GolCoatsMax = 12;
        public const float GolGatherRadius = 300f, GolRipDamage = 6f, GolRipFrom = 0.1f, GolRipSpan = 0.9f, GolRipGap = 0.15f;
        public const float GolPayFrom = 1.1f, GolPaySpan = 0.8f, GolCoatCost = 0.025f, GolCoatArmor = 0.08f;
        public const float GolMoveGather = 0.5f, GolMove = 0.75f;
        public const float GolFormRadius = 150f, GolFormKnock = 120f;
        public const float GolFistDamage = 45f, GolFistReach = 120f, GolFistHalf = 50f * MathX.Pi / 180f, GolFistKnock = 40f;
        public const float GolSlamDamage = 70f, GolSlamRadius = 120f, GolSlamAhead = 30f, GolSlamStun = 0.5f, GolSlamKnock = 70f;
        public const float GolPunchEvery = 0.42f, GolSlamEvery = 0.6f, GolFistLand = 0.16f, GolSlamLand = 0.28f;
        public const float GolClotCd = 2f, GolClotRange = 400f, GolClotFlight = 0.5f, GolClotLeaves = 0.12f, GolClotDamage = 60f, GolClotRadius = 80f, GolClotPool = 4f;
        public const float GolBurstDamage = 20f, GolBurstMastered = 30f, GolBurstRadius = 180f, GolBurstHeal = 0.02f, GolBurstAllyHeal = 0.01f;
        public const float GolFxShed = 0f, GolFxCollapse = 1f, GolFxClot = 2f, GolFxHook = 3f, GolFxBack = 4f, GolFxSlam = 5f, GolFxForm = 6f, GolFxLand = 7f, GolFxGather = 8f, GolFxRip = 9f;  // FxKind.GolemFx's kinds (Radius)
        public const float GolShedDur = 0.9f, GolCollapseDur = 1.7f, GolClotTail = 0.35f, GolFistDur = 0.7f, GolSlamDur = 1.9f, GolFormDur = 0.9f, GolLandDur = 1.2f, GolRipDur = 0.75f;

        /// An effect's Radius: its kind, and whose it is (GolFxIs).
        static float GolFx(float kind, Player p) => kind + 0.01f * (p.Id % 32);
        public static int GolFxKind(Effect fx) => (int)Math.Round(fx.Radius);
        public static bool GolFxIs(Effect fx, Player p) => (int)Math.Round((fx.Radius - GolFxKind(fx)) * 100f) == p.Id % 32;

        public static readonly Rgba GolRed = new Rgba(0.62f, 0.06f, 0.12f);

        /// Blood Golem's entry: key 2 of the tank Hemomancer's Ultimate row. Upgrades.Abilities gathers it.
        internal static readonly AbilityDef[] GolemUltimates =
        {
            new AbilityDef
            {
                Id = AbilityId.BloodGolem, Kit = Kit.Hemomancer, Role = Role.Tank, Choice = AbilityDef.Ult, UltKey = 2,
                Name = "Blood Golem", Cooldown = 80f,
                Desc = "Tear the blood off enemies and your own veins into coats, then fight as a giant made of them, risen out of your own pool.",
                Capstone = "Lasts 13 s and each coat left bursts for 30.",
                Bot = b => b.Crowd >= JuggBotCrowd && b.Me.Hp > b.Me.MaxHp * 0.4f,
            },
        };

        /// Gathering or standing as the golem.
        public static bool GolOn(Player p) => p.GolT > 0f && !p.Downed;
        /// Formed: past the gather.
        public static bool GolStanding(Player p) => GolOn(p) && p.GolAge >= GolGather;

        /// Your speed share while it's on (Player.Speed).
        public static float GolSpeed(Player p) => p.GolT <= 0f ? 1f : p.GolAge < GolGather ? GolMoveGather : GolMove;

        /// The punch number (from 1) and its swing 0..1 from the replicated GolPunch; a Slam is every third.
        public static int GolPunchNo(Player p) => (int)Math.Floor(p.GolPunch);
        public static bool GolIsSlam(int no) => no > 0 && no % 3 == 0;
        /// How long a punch runs, back to rest (the next starts over it).
        public static float GolSwing(int no) => GolIsSlam(no) ? 0.8f : 0.6f;

        struct GolRip { public int Owner, Enemy; public float At; }
        struct GolClot { public int Owner; public V2 At; public float T, Dmg; }
        readonly List<GolRip> golRips = new List<GolRip>();
        readonly List<GolClot> golClots = new List<GolClot>();
        float golLocalCd;  // your own game: until Hurl Clot can go again

        void CastGolem(Player p, bool mastered)
        {
            p.GolT = GolGather + (mastered ? GolTimeMastered : GolTime);
            p.GolAge = 0f;
            p.GolCoats = 0f;
            p.GolPunch = 0f;
            p.GolArmor = 0f;
            p.GolPer = Math.Max(1f, p.MaxHp * GolCoatArmor);
            p.GolStep = 0;
            p.GolPunchCd = 0f;
            p.GolSwingT = p.GolLandT = -1f;
            p.GolClotCd = 0f;
            p.GolNeed = -1;
            p.GolPaid = 0f;
            p.GolShown = 0;
            p.GolMastered = mastered;
            p.GolUp = true;
            p.UltT = p.GolT;
            foreach (var e in Enemies.Values)  // the taunt, as Stone Colossus
            {
                e.TargetId = p.Id;
                e.RetargetT = Math.Max(e.RetargetT, 1f);
            }
            // every stack in reach is torn off in turn over GolRipSpan s
            var ids = new List<int>();
            foreach (var e in AllFoes(by: p.Id))
            {
                if (e.Pos.FartherOrAt(p.Pos, GolGatherRadius + e.Radius))
                    continue;
                int n = e.BlastStacks + e.BleedStacks;
                for (int i = 0; i < n; i++)
                    ids.Add(e.Id);
            }
            int take = Math.Min(GolCoatsMax, ids.Count);
            float gap = take > 0 ? Math.Min(GolRipGap, GolRipSpan / take) : 0f;
            for (int i = 0; i < take; i++)
                golRips.Add(new GolRip { Owner = p.Id, Enemy = ids[i], At = GolRipFrom + gap * i });
            BroadcastFx(FxKind.GolemFx, p.Pos, GolRed, GolFx(GolFxGather, p), 0.5f, Sfx.BloodGolemGather);
        }

        /// From Damage: the blood armour takes what it can; returns what is left for shields and health.
        float GolSoak(Player p, float amount)
        {
            if (!GolStanding(p) || p.GolArmor <= 0f || amount <= 0f)
                return amount;
            float soak = Math.Min(p.GolArmor, amount);
            p.GolArmor -= soak;
            p.GolCoats = p.GolArmor / p.GolPer;
            return amount - soak;
        }

        /// The golem bursts (time, armour gone, down, the wave over, the slot changed).
        void EndGolem(Player p)
        {
            if (!p.GolUp)
                return;
            p.GolUp = false;
            int left = p.GolAge >= GolGather && !p.Downed ? (int)Math.Ceiling(p.GolArmor / p.GolPer - 1e-3f) : 0;
            left = Math.Max(0, Math.Min(GolCoatsMax, left));
            p.GolT = 0f;
            p.GolArmor = 0f;
            p.GolCoats = 0f;
            p.GolPunch = 0f;
            p.GolBurst = left;
            golRips.RemoveAll(r => r.Owner == p.Id);
            if (p.Slots[Upgrades.UltSlot].Id == AbilityId.BloodGolem)
                p.UltT = 0f;
            if (left > 0)
            {
                float dmg = (p.GolMastered ? GolBurstMastered : GolBurstDamage) * left * p.Stats.DmgMult;
                foreach (var e in AllFoes(by: p.Id))
                {
                    if (e.Pos.FartherOrAt(p.Pos, GolBurstRadius + e.Radius))
                        continue;
                    PushFoe(e, AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim)) * 60f);
                    HurtEnemy(e, dmg, p.Id);
                }
                Heal(p, p.MaxHp * GolBurstHeal * left, p, "Blood Golem");
                foreach (var a in Players.Values)
                    if (a != p && !a.Downed && a.Pos.CloserThan(p.Pos, GolBurstRadius))
                        Heal(a, a.MaxHp * GolBurstAllyHeal * left, p, "Blood Golem");
            }
            BroadcastFx(FxKind.GolemFx, p.Pos, new V2(left, p.Id), GolRed, GolFx(GolFxCollapse, p), GolCollapseDur, Sfx.BloodGolemCollapse);
        }

        /// Host, every tick: the gather, the form, the swings, shedding, the clots, the end.
        void TickGolem(float dt)
        {
            foreach (var p in Players.Values)
            {
                if (!p.GolUp)
                    continue;
                p.GolT = Math.Max(0f, p.GolT - dt);
                float was = p.GolAge;
                p.GolAge += dt;
                p.GolPunchCd -= dt;
                p.GolClotCd -= dt;
                if (p.GolT <= 0f || p.Downed || !AbilitiesRun || p.Slots[Upgrades.UltSlot].Id != AbilityId.BloodGolem || (p.GolAge >= GolGather && was >= GolGather && p.GolArmor <= 0f))
                {
                    EndGolem(p);
                    continue;
                }
                if (p.GolAge < GolGather)
                {
                    TickGather(p);
                    continue;
                }
                if (was < GolGather)
                {
                    FormGolem(p);
                    if (p.GolArmor <= 0f)
                    {
                        EndGolem(p);
                        continue;
                    }
                }
                // the swing's clock, for the look
                if (p.GolSwingT >= 0f)
                {
                    p.GolSwingT += dt;
                    if (p.GolSwingT >= GolSwing(p.GolStep))
                        p.GolSwingT = -1f;
                }
                p.GolPunch = p.GolStep + (p.GolSwingT >= 0f ? Math.Min(0.999f, p.GolSwingT / GolSwing(p.GolStep)) : 0f);
                if (p.GolLandT >= 0f)
                {
                    p.GolLandT -= dt;
                    if (p.GolLandT < 0f)
                        GolemStrike(p);
                }
                // shedding: a chunk falls for every coat lost
                int shown = (int)Math.Ceiling(p.GolArmor / p.GolPer - 1e-3f);
                for (int i = shown; i < p.GolShown; i++)
                    BroadcastFx(FxKind.GolemFx, p.Pos, p.Pos + V2.FromAngle(RandAngle()), GolRed, GolFx(GolFxShed, p), GolShedDur, Sfx.BloodGolemSplat);
                p.GolShown = shown;
            }
            TickClots(dt);
        }

        void TickGather(Player p)
        {
            for (int i = golRips.Count - 1; i >= 0; i--)
            {
                var r = golRips[i];
                if (r.Owner != p.Id || r.At > p.GolAge)
                    continue;
                golRips.RemoveAt(i);
                if (!Enemies.TryGetValue(r.Enemy, out Enemy e) || e.Hp <= 0f || p.GolCoats >= GolCoatsMax)
                    continue;
                if (e.BlastStacks > 0)
                    e.BlastStacks--;
                else if (e.BleedStacks > 0)
                    e.BleedStacks--;
                else
                    continue;
                p.GolCoats++;
                p.GolRipped++;
                BroadcastFx(FxKind.GolemFx, e.Pos, p.Pos, GolRed, GolFx(GolFxRip, p), GolRipDur, Sfx.None);
                HurtEnemy(e, GolRipDamage * p.Stats.DmgMult, p.Id);
            }
            if (p.GolAge < GolPayFrom)
                return;
            if (p.GolNeed < 0)
                p.GolNeed = GolCoatsMax - (int)p.GolCoats;
            int due = p.GolNeed <= 0 ? 0 : Math.Min(p.GolNeed, 1 + (int)((p.GolAge - GolPayFrom) / (GolPaySpan / p.GolNeed)));
            while (p.GolPaid < due && p.GolCoats < GolCoatsMax)
            {
                p.GolPaid++;
                float cost = p.MaxHp * GolCoatCost, paid = PayHealth(p, cost, "Blood Golem");
                if (paid >= 1f)
                    BroadcastFx(FxKind.Bleed, p.Pos, new V2(p.Id, 0f), GolRed, paid, 0.55f, Sfx.None);
                if (paid >= cost * 0.5f)
                    p.GolCoats++;
            }
        }

        void FormGolem(Player p)
        {
            golRips.RemoveAll(r => r.Owner == p.Id);
            p.GolArmor = p.GolCoats * p.GolPer;
            p.GolShown = (int)p.GolCoats;
            foreach (var e in AllFoes(by: p.Id))
                if (e.Pos.CloserThan(p.Pos, GolFormRadius + e.Radius))
                    PushFoe(e, AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim)) * GolFormKnock);
            BroadcastFx(FxKind.GolemFx, p.Pos, p.Pos + V2.FromAngle(p.Aim), GolRed, GolFx(GolFxForm, p), GolFormDur, Sfx.BloodGolemForm);
        }

        /// TickPlayers' fire branch while it's on: Fire punches (the weapon is put away; nothing during the gather).
        void GolemTrigger(Player p)
        {
            if (!GolStanding(p) || !p.Firing || p.ParryActive || p.StunT > 0f || p.GolPunchCd > 0f || State == MatchState.GameOver)
                return;
            p.GolStep++;
            p.GolSwingT = 0f;
            p.GolPunchCd = GolIsSlam(p.GolStep) ? GolSlamEvery : GolPunchEvery;
            p.GolLandT = GolIsSlam(p.GolStep) ? GolSlamLand : GolFistLand;
        }

        /// The punch lands.
        void GolemStrike(Player p)
        {
            float dmg = p.Stats.DmgMult;
            if (GolIsSlam(p.GolStep))
            {
                p.GolSlams++;
                V2 at = p.Pos + V2.FromAngle(p.Aim) * GolSlamAhead;
                foreach (var e in AllFoes(by: p.Id))
                {
                    if (e.Pos.FartherOrAt(at, GolSlamRadius + e.Radius))
                        continue;
                    PushFoe(e, AwayFrom(e.Pos, at, V2.FromAngle(p.Aim)) * GolSlamKnock);
                    if (!Heavy(e))
                        Stun(e, GolSlamStun);
                    GolHit(p, e, GolSlamDamage * dmg);
                }
                BroadcastFx(FxKind.GolemFx, p.Pos, p.Pos + V2.FromAngle(p.Aim), GolRed, GolFx(GolFxSlam, p), GolSlamDur, Sfx.BloodGolemSlam);
                return;
            }
            p.GolPunches++;
            foreach (var e in AllFoes(by: p.Id))
            {
                V2 d = e.Pos - p.Pos;
                if (d.Length > GolFistReach + e.Radius || Math.Abs(MathX.WrapPi(d.Angle - p.Aim)) > GolFistHalf && d.Length > e.Radius + 10f)
                    continue;
                PushFoe(e, AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim)) * GolFistKnock);
                GolHit(p, e, GolFistDamage * dmg);
            }
            BroadcastFx(FxKind.GolemFx, p.Pos, p.Pos + V2.FromAngle(p.Aim), GolRed, GolFx(p.GolStep % 3 == 1 ? GolFxHook : GolFxBack, p), GolFistDur, Sfx.BloodGolemFist);
        }

        /// A golem hit: the damage and a blood stack (Blood Blast's, owned by you).
        void GolHit(Player p, Enemy e, float dmg)
        {
            if (e.Hp > 0f)
            {
                e.BlastOwner = p.Id;
                if (e.BlastStacks < BlastStackCap(p))
                    e.BlastStacks++;
            }
            HurtEnemy(e, dmg, p.Id);
        }

        /// Host, an enemy died (HemomancerKit.OnKill): the golem that killed it grows a coat back.
        void GolemKill(Enemy e)
        {
            var p = PlayerOrNull(e.LastHitBy);
            if (p == null || !GolStanding(p) || !p.GolUp)
                return;
            p.GolArmor = Math.Min(GolCoatsMax * p.GolPer, p.GolArmor + p.GolPer);
            p.GolCoats = p.GolArmor / p.GolPer;
            p.GolShown = Math.Max(p.GolShown, (int)Math.Ceiling(p.GolCoats - 1e-3f));
            p.GolKills++;
        }

        /// The smart bot inside the Blood Golem (from AltRule, BotWeaponAlt.cs): Hurl Clot at what it's fighting when it's
        /// in throwing range, while there's a coat to spare.
        bool GolemClotBotAlt(AltView v)
        {
            var me = v.Me;
            var e = v.ShootAt ?? v.Target;
            if (e == null || golLocalCd > 0f || me.GolCoats <= 1.5f || !GolStanding(me) || e.Pos.FartherThan(me.Pos, GolClotRange * 0.9f))
                return false;
            return Tap(true, GolClotCd);
        }

        /// Your own game: Alt while it's on. True whenever it's on (the weapon's own Alt is put away too).
        bool LocalGolemClot(Player me, V2 aimAt, bool pressed, float dt)
        {
            golLocalCd = Math.Max(0f, golLocalCd - dt);
            if (!GolOn(me))
                return false;
            if (!pressed || !GolStanding(me) || golLocalCd > 0f || me.GolCoats <= 1f || me.StunT > 0f)
                return true;
            golLocalCd = GolClotCd;
            if (IsHost)
                HostClot(me, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.Clot);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// Host: Hurl Clot (Msg.WeaponDash WeaponAlt.Clot, or the host's own game). A coat comes off and flies to `target`.
        void HostClot(Player p, V2 target)
        {
            if (!GolStanding(p) || p.GolClotCd > 0f || p.GolArmor <= p.GolPer || State == MatchState.GameOver)
                return;
            p.GolClotCd = GolClotCd - 0.1f;  // (a little slack for the round trip)
            p.GolArmor -= p.GolPer;
            p.GolCoats = p.GolArmor / p.GolPer;
            p.GolShown = (int)Math.Ceiling(p.GolCoats - 1e-3f);  // (the clot is the chunk: no shed too)
            V2 d = target - p.Pos;
            if (d.Length > GolClotRange)
                target = p.Pos + d.Normalized() * GolClotRange;
            V2 from = p.Pos + V2.FromAngle(p.Aim) * 30f;
            golClots.Add(new GolClot { Owner = p.Id, At = target, T = GolClotFlight, Dmg = GolClotDamage * p.Stats.DmgMult });
            BroadcastFx(FxKind.GolemFx, from, target, GolRed, GolFx(GolFxClot, p), GolClotFlight + GolClotTail, Sfx.BloodGolemHurl);
        }

        void TickClots(float dt)
        {
            for (int i = golClots.Count - 1; i >= 0; i--)
            {
                var c = golClots[i];
                c.T -= dt;
                if (c.T > 0f)
                {
                    golClots[i] = c;
                    continue;
                }
                golClots.RemoveAt(i);
                var p = PlayerOrNull(c.Owner);
                foreach (var e in AllFoes(by: c.Owner))
                    if (e.Pos.CloserThan(c.At, GolClotRadius + e.Radius))
                    {
                        if (p != null)
                            GolHit(p, e, c.Dmg);
                        else
                            HurtEnemy(e, c.Dmg, c.Owner);
                    }
                if (p != null)
                    AddZone(ZoneKind.BloodPool, p, c.At, GolClotRadius, GolClotPool);
                BroadcastFx(FxKind.GolemFx, c.At, GolRed, p != null ? GolFx(GolFxLand, p) : GolFxLand, GolLandDur, Sfx.BloodGolemSplat);
            }
        }

        // --- Network: the player's Blood Golem fields (SyncPlayer) ---

        void SyncBloodGolem(NetSync s, Player p)
        {
            s.Float(ref p.GolT);
            s.Float(ref p.GolAge);
            s.Float(ref p.GolCoats);
            s.Float(ref p.GolPunch);
        }
    }
}
