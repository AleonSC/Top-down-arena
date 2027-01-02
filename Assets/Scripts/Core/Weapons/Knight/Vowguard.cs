using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Vowguard (Healer Knight, the fourth weapon: Choice 3; Docs/Vowguard.md): an arming sword and a heater shield with
    /// two stances, each playing a chain of up to ten steps the player builds from that stance's moves (VowguardMotion.cs; the
    /// lobby's chain editor, Game/VowguardUi.cs).
    ///   - Valor (stance 0): the sword forward, full speed. Links light Faith, one per enemy they hit.
    ///   - Sanctuary (stance 1): the shield up front, VgSanctSlow speed; small enemy shots in a VgSanctHalf * 2 arc in front are
    ///     always stopped (not red aimed shots), each lighting Faith.
    ///   - Fire plays the next step of the stance you're in; a press counts once VgNext of a step has played; the chain starts
    ///     over VgChainWindow after a step ends without one, and after its last step. Hold Fire and it plays on.
    ///   - A finisher spends all Faith (up to VgFaithMax): +VgFaithDmg damage on its last hit and +VgFaithHeal on each heal, a Faith.
    ///   - Alt (the weapon-action key, Msg.WeaponDash WeaponAlt.VgStance) switches stance: each keeps its own place (Player.VgAtV,
    ///     VgAtS); the step playing stops. Slam and Snap, each every VgAltCd s: into Sanctuary the shield slams down (small shots
    ///     pop, foes are shoved); into Valor it flies out and snaps back. While one cools down, the switch is plain: into Valor
    ///     the rim shoves what's on you.
    ///   - Shield Toss: the shield bounces through foes, then to the most hurt ally, then home (VgToss, FxKind.VgToss a leg).
    ///   - Rampart: a wall of light (VgWall, FxKind.VgWall) that stops shots coming in and heals the allies behind it.
    ///   - Raising the parry starts both chains over (ResetVgChain). With the Steadfast Faith card a perfect parry fills Faith (ArmVgFaith).
    ///   - Extra projectiles: every step hits harder and heals more (VgExtraBonus each).
    /// Each step is one effect (FxKind.VgStep: Pos the knight, Pos2 along the aim, Radius = id * 100 + the move, Dur = the move
    /// + VgFxTail), drawn from its age (Game/VowguardLook.cs); the switch's Slam and Snap are steps too.
    public partial class Game
    {
        /// Its entry (KnightWeapons, Knight.cs): its numbers, its place in the lobby and its text.
        static WeaponDef VowguardDef() => new WeaponDef
        {
            Damage = 16f, FireInterval = 0.3f, Reach = 115f, BotRange = 100f,
            Id = WeaponId.Vowguard, Kit = Kit.Knight, Role = Role.Healer, Choice = 3, Melee = true,
            BotAlt = VowguardBotAlt,
            Name = "Vowguard",
            Desc = "Primary Fire: A sword and shield with two stances and chains you build in the lobby.\n\nAlternative Fire: Switch stance, with a Slam into Sanctuary or a Snap back to Valor.",
            ExtraDesc = "+15% damage and healing on every step",
        };

        /// Its upgrade card (KnightCards, Knight.cs).
        static UpgradeDef VowguardCard() => new UpgradeDef { Kind = CardKind.WeaponMod, ShieldCard = true, Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Vowguard }, MaxStacks = 1, Name = "Steadfast Faith", Desc = "A perfect parry fills the Vowguard's Faith",
            Apply = s => s.SteadfastFaith = true };

        /// WeaponDef.BotAlt: Sanctuary (the shield up front) while small shots are coming in, Valor (the sword) once they
        /// stop. Not more than about once a second.
        static bool VowguardBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            if (late)
                return false;
            int want = v.Incoming >= 2 ? 1 : v.Incoming == 0 ? 0 : v.Me.VgStance;
            return g.Tap(want != v.Me.VgStance, 1.1f);
        }

        public const float VgSanctSlow = 0.8f, VgSanctHalf = 50f * MathX.Pi / 180f, VgGuardGap = 12f, VgSwitchCd = 0.25f;
        public const float VgNext = 0.75f, VgChainWindow = 0.8f, VgFxTail = 0.25f, VgExtraBonus = 0.15f;
        public const int VgFaithMax = 6;
        public const float VgFaithDmg = 3f, VgFaithHeal = 2f, VgShoveDmg = 6f, VgShoveReach = 50f, VgShoveKnock = 40f, VgBlockSoundGap = 0.08f;
        public const float VgBaseDamage = 16f;  // the moves' damage is written against this (the weapon's Damage)
        // Slam and Snap
        public const float VgAltCd = 6f, VgSlamR = 120f, VgSlamPush = 70f, VgSnapReach = 220f, VgSnapWidth = 22f, VgSnapDmg = 20f;
        public static readonly Rgba VgGold = new Rgba(1f, 0.81f, 0.35f), VgJade = new Rgba(0.5f, 0.89f, 0.75f), VgWardBlue = new Rgba(0.75f, 0.89f, 1f);
        public static readonly string[] VgStanceNames = { "Valor", "Sanctuary" };

        float vgSwitchLocalCd;               // your own game: until the key switches again
        float vgSlamLocalCd, vgSnapLocalCd;  // your own game: until Slam, Snap, are ready again (the ring round you)

        /// The step a stance's chain plays next.
        public static int VgAt(Player p, int stance) => stance == 0 ? p.VgAtV : p.VgAtS;

        /// `p`'s chain in a stance (their lobby pick, sent with the run's start; the default if none).
        public static VgMove[] VgChainOf(Player p, int stance) => VowguardMotion.Chain(p.VgChain, stance);

        /// The move playing for `p` and how far through it is (0-1), from the host's clock; null when none is.
        public static VowguardMotion.Move VgPlaying(Player p, out float u)
        {
            u = 0f;
            var m = VowguardMotion.Of(p.VgMoveId);
            if (m == null || p.VgDur <= 0f || p.VgT >= p.VgDur)
                return null;
            u = p.VgT / p.VgDur;
            return m;
        }

        enum VgDue : byte { Heal, Toss, Ward, Wall, Slam }

        class VgEvent
        {
            public int Owner;
            public float Wait;
            public VgDue Kind;
            public VowguardMotion.Heal Heal;
            public float Bonus;               // the Faith spent, added to each heal
            public float Mult = 1f;           // the extra projectiles' bonus
            public float Dmg, Aim;
        }

        /// A thrown shield on its way: foes, then a hurt ally, then home.
        class VgToss
        {
            public int Owner;
            public V2 At, To;
            public float Left, Dmg, Heal;
            public int Phase, Hops, Foe, Ally;   // Phase 0: to a foe, 1: to the ally, 2: home
            public bool HealSelf;
            public readonly List<int> Struck = new List<int>();
        }

        class VgWall
        {
            public int Owner;
            public V2 Pos;
            public float Aim, Life;
        }

        readonly List<VgEvent> vgEvents = new List<VgEvent>();
        readonly List<VgToss> vgTosses = new List<VgToss>();
        readonly List<VgWall> vgWalls = new List<VgWall>();

        /// Host: a move starts: its clock, and the effect every screen draws it from.
        void VgStart(Player p, VowguardMotion.Move m, float aim, float dur)
        {
            p.VgMoveId = (byte)m.Id;
            p.VgCount++;
            p.VgT = 0f;
            p.VgDur = dur;
            p.VgIdle = 0f;
            BroadcastFx(FxKind.VgStep, p.Pos, p.Pos + V2.FromAngle(aim) * MeleeReach(p, p.Weapon.Reach), m.Stance == 0 ? VgGold : VgJade, p.Id * 100 + (int)m.Id, dur + VgFxTail, m.Sound);
        }

        /// Host: one press of the primary with the Vowguard (from FireKnightWeapon): the next step of the stance you're in.
        void FireVowguard(Player p, float aim, float dmg, int extra)
        {
            int st = p.VgStance;
            var chain = VgChainOf(p, st);
            int idx = VgAt(p, st) % chain.Length;
            var m = VowguardMotion.Of(chain[idx]);
            if (st == 0) p.VgAtV = (byte)((idx + 1) % chain.Length);
            else p.VgAtS = (byte)((idx + 1) % chain.Length);
            float rate = Math.Max(0.2f, FireRate(p));
            float dur = m.Dur / rate;
            p.FireCd = dur * VgNext;
            float mult = 1f + VgExtraBonus * extra;  // (each extra projectile: every step harder)
            float faith = m.Fin ? p.VgFaith : 0f;
            if (m.Fin)
                p.VgFaith = 0;
            float scale = p.Weapon.Damage * dmg / VgBaseDamage;
            VgStart(p, m, aim, dur);
            for (int i = 0; i < m.Hits.Length; i++)
            {
                var h = m.Hits[i];
                float d = h.Dmg * scale * mult + (i == m.Hits.Length - 1 ? VgFaithDmg * faith * scale : 0f);
                Swing s;
                if (h.K == VowguardMotion.Shape.Lane)
                {
                    s = NewSwing(p, aim, h.Reach, 0f, d);
                    s.HalfWidth = h.Width;
                    s.Thrust = true;
                }
                else
                    s = NewSwing(p, aim, h.Reach, h.Half * 2f, d);
                s.Delay = h.T * dur;
                s.NoFx = true;  // the step's own effect draws it
                s.Vg = (byte)(st == 0 && !m.Fin ? 1 : 2);
                s.Heavy = m.Fin || m.Launch;
                if (m.Launch)
                    s.Launch = LaunchAir;
                QueueSwing(s);
            }
            foreach (var h in m.Heals)
                vgEvents.Add(new VgEvent { Owner = p.Id, Kind = VgDue.Heal, Wait = h.T * dur, Heal = h, Bonus = VgFaithHeal * faith, Mult = mult, Aim = aim });
            if (m.TossT >= 0f)
                vgEvents.Add(new VgEvent { Owner = p.Id, Kind = VgDue.Toss, Wait = m.TossT * dur, Dmg = VowguardMotion.TossDmg * scale * mult, Mult = mult, Aim = aim });
            if (m.WardT >= 0f)
                vgEvents.Add(new VgEvent { Owner = p.Id, Kind = VgDue.Ward, Wait = m.WardT * dur });
            if (m.WallT >= 0f)
                vgEvents.Add(new VgEvent { Owner = p.Id, Kind = VgDue.Wall, Wait = m.WallT * dur, Bonus = VgFaithHeal * faith, Aim = aim });
        }

        // --- Shield Toss -------------------------------------------------------------------------------------------

        /// The shield's next leg: a foe it hasn't struck, else the most hurt ally, else home.
        void VgTossNext(Player p, VgToss t, float aim)
        {
            Enemy foe = null;
            if (t.Phase == 0 && t.Hops > 0)
            {
                bool first = t.Struck.Count == 0;  // (the first goes where you aim)
                foe = NearestEnemy(t.At, x => x.SpawnT <= 0f && !t.Struck.Contains(x.Id) && (!first || AngleTo(p.Pos, x.Pos, aim) < 1.2f),
                    first ? VowguardMotion.TossRange : VowguardMotion.TossHopRange, p.Id);
            }
            if (foe != null)
            {
                t.Hops--;
                t.Foe = foe.Id;
                t.To = foe.Pos;
            }
            else
            {
                if (t.Phase == 0)
                {
                    var q = MostHurt(p);
                    t.Phase = q != null && q != p ? 1 : 2;
                    t.Ally = q != null ? q.Id : 0;
                    t.HealSelf = q == p;  // (nobody else is hurt: the shield mends you as it comes back)
                    t.To = t.Phase == 1 ? q.Pos : p.Pos;
                }
                else
                {
                    t.Phase = 2;
                    t.To = p.Pos;
                }
            }
            t.Left = Math.Max(VowguardMotion.TossMinHop, t.At.DistanceTo(t.To) / VowguardMotion.TossSpeed);
            BroadcastFx(FxKind.VgToss, t.At, t.To, VgGold, p.Id * 10 + t.Phase, t.Left, Sfx.None);
        }

        /// The leg is flown: what it does where it lands. False once it's home.
        bool VgTossArrive(Player p, VgToss t)
        {
            t.At = t.To;
            if (t.Phase == 0)
            {
                Enemy hit = null;
                foreach (var e in AllFoes(by: p.Id))
                    if (e.Id == t.Foe)
                    {
                        hit = e;
                        break;
                    }
                t.Struck.Add(t.Foe);
                if (hit != null)
                {
                    t.At = hit.Pos;
                    WeaponHurt(hit, t.Dmg, p.Id);
                    AddFx(FxKind.Spark, t.At, VgGold, 14f, 0.22f);
                    BroadcastSound(Sfx.Clang);
                    p.VgFaith = (byte)Math.Min(VgFaithMax, p.VgFaith + 1);  // (a link: a Faith a foe)
                }
            }
            else if (t.Phase == 1)
            {
                Player q;
                if (Players.TryGetValue(t.Ally, out q) && !q.Downed)
                {
                    t.At = q.Pos;
                    Heal(q, t.Heal, p);
                    LightMark(q, 1, 0f, false);
                }
            }
            else
            {
                if (t.HealSelf)
                    Heal(p, t.Heal, p);
                return false;
            }
            VgTossNext(p, t, 0f);
            return true;
        }

        // --- Rampart -----------------------------------------------------------------------------------------------

        /// The wall goes up (one a knight): allies behind it take the Faith spent at once, then heal while it stands.
        void VgRaiseWall(Player p, float aim, float heal)
        {
            vgWalls.RemoveAll(w => w.Owner == p.Id);
            var wall = new VgWall { Owner = p.Id, Pos = p.Pos, Aim = aim, Life = VowguardMotion.WallLife };
            vgWalls.Add(wall);
            BroadcastFx(FxKind.VgWall, p.Pos, p.Pos + V2.FromAngle(aim) * VowguardMotion.WallR, VgGold, p.Id, VowguardMotion.WallLife, Sfx.None);
            if (heal > 0f)
                foreach (var q in Players.Values)
                    if (!q.Downed && !q.Pos.FartherThan(p.Pos, VowguardMotion.WallR + q.Def.BodyR))
                        Heal(q, heal, p);
        }

        /// Host, from the enemy-bullet loop: a shot coming in through a wall of light stops on it.
        bool VgWallStops(Bullet b)
        {
            foreach (var w in vgWalls)
            {
                V2 rel = b.Pos - w.Pos, was = rel - b.Vel * tickDt;
                float r = VowguardMotion.WallR;
                if (rel.LengthSq >= (r + b.Radius) * (r + b.Radius) || was.LengthSq < (r - b.Radius) * (r - b.Radius) || b.Vel.X * rel.X + b.Vel.Y * rel.Y >= 0f)
                    continue;  // (only one crossing its line inward: a shot fired behind it flies on)
                if (Math.Abs(MathX.WrapPi(was.Angle - w.Aim)) > VowguardMotion.WallHalf)
                    continue;
                AddFx(FxKind.Spark, b.Pos, VgGold, 10f, 0.22f);
                return true;
            }
            return false;
        }

        /// From LandSwing: a Valor link that hit lights a Faith per enemy.
        void VgLanded(Player p, Swing s, int hits)
        {
            if (s.Vg == 1)
                p.VgFaith = (byte)Math.Min(VgFaithMax, p.VgFaith + hits);
        }

        /// A perfect parry fills Faith (from ParryHit).
        void ArmVgFaith(Player p)
        {
            if (p.Weapon.Id == WeaponId.Vowguard && p.Stats.SteadfastFaith)  // (only with the Steadfast Faith card)
                p.VgFaith = VgFaithMax;
        }

        /// Half the guard's width for `p` now (radians; 0: no guard): Sanctuary's.
        public static float VgGuardHalf(Player p) => p.VgStance == 1 ? VgSanctHalf : 0f;

        public static float VgGuardRadius(Player p) => p.Def.BodyR + VgGuardGap;

        /// Host, from the bullet loop: an enemy shot meeting the Vowguard's shield from the front stops there (small shots only).
        bool VgBlocks(Player p, Bullet b)
        {
            if (p.Weapon.Id != WeaponId.Vowguard || p.Downed || p.SwallowT > 0f || Defs.Unblockable(b.Kind))
                return false;
            float half = VgGuardHalf(p);
            if (half <= 0f)
                return false;
            float r = VgGuardRadius(p) + b.Radius;
            V2 rel = b.Pos - p.Pos;
            if (rel.LengthSq >= r * r || b.Vel.X * rel.X + b.Vel.Y * rel.Y >= 0f)
                return false;
            return AngleTo(p.Pos, b.Pos, p.Aim) < half;
        }

        /// A shot stopped on the shield: a spark and a Faith.
        void VgBlockHit(Player p, Bullet b)
        {
            V2 rel = b.Pos - p.Pos;
            V2 at = p.Pos + (rel.IsZero ? V2.FromAngle(p.Aim) : rel.Normalized()) * VgGuardRadius(p);
            bool sound = p.VgBlockT <= 0f;
            if (sound)
                p.VgBlockT = VgBlockSoundGap;
            BroadcastFx(FxKind.Spark, at, VgJade, 10f, 0.22f, sound ? Sfx.Clang : Sfx.None);
            p.VgFaith = (byte)Math.Min(VgFaithMax, p.VgFaith + 1);
        }

        /// The ally (or you, alone) missing the largest share of their health; null when nobody is hurt.
        Player MostHurt(Player p)
        {
            Player best = null;
            float bestF = 0.999f;
            foreach (var q in Players.Values)
            {
                if (q.Downed || q.MaxHp <= 0f)
                    continue;
                float f = q.Hp / q.MaxHp;
                if (f < bestF || (best == p && f <= bestF))
                {
                    bestF = f;
                    best = q;
                }
            }
            return best;
        }

        /// Raising the parry starts both chains over; a step still winding up never lands.
        void ResetVgChain(Player p)
        {
            p.VgAtV = p.VgAtS = 0;
            p.FireCd = 0f;
            p.TapQueued = false;
            p.VgT = 99f;
            CancelVgStep(p);
        }

        void CancelVgStep(Player p)
        {
            pendingSwings.RemoveAll(s => s.Owner == p.Id && s.Vg > 0 && s.Delay > 0f);
            vgEvents.RemoveAll(e => e.Owner == p.Id);
            vgTosses.RemoveAll(t => t.Owner == p.Id);  // (the shield is back in your hand)
        }

        /// Host: the weapon-action key with the Vowguard: Valor to Sanctuary and back (Slam and Snap). Both chains keep their place.
        void HostVgSwitch(Player p)
        {
            if (p.Weapon.Id != WeaponId.Vowguard || p.Downed || p.StunT > 0f || p.SwallowT > 0f || p.VgSwitchCd > 0f || State == MatchState.GameOver)
                return;
            p.VgSwitchCd = VgSwitchCd - 0.05f;  // (slack for a guest's trip, which keeps the real cooldown)
            p.VgStance = (byte)(p.VgStance ^ 1);
            p.FireCd = 0f;
            p.TapQueued = false;
            p.VgT = 99f;
            CancelVgStep(p);
            if (p.VgStance == 1 && p.VgSlamCd <= 0f)
            {
                p.VgSlamCd = VgAltCd - 0.05f;
                var m = VowguardMotion.Of(VgMove.Slam);
                VgStart(p, m, p.Aim, m.Dur);
                vgEvents.Add(new VgEvent { Owner = p.Id, Kind = VgDue.Slam, Wait = 0.27f * m.Dur });
                return;
            }
            if (p.VgStance == 0 && p.VgSnapCd <= 0f)
            {
                p.VgSnapCd = VgAltCd - 0.05f;
                var m = VowguardMotion.Of(VgMove.Snap);
                VgStart(p, m, p.Aim, m.Dur);
                var snap = NewSwing(p, p.Aim, VgSnapReach, 0f, VgSnapDmg * p.Weapon.Damage * p.Stats.DmgMult / VgBaseDamage);
                snap.HalfWidth = VgSnapWidth;
                snap.Thrust = true;
                snap.Delay = 0.36f * m.Dur;
                snap.NoFx = true;
                snap.Silent = true;
                snap.Heavy = true;
                snap.Vg = 2;
                QueueSwing(snap);
                return;
            }
            if (p.VgStance == 0)
            {
                // Into Valor with Snap still cooling: the rim shoves whatever is on you.
                var s = NewSwing(p, p.Aim, VgShoveReach, 360f, VgShoveDmg * p.Stats.DmgMult);
                s.Circle = VgShoveReach;
                s.CircleAt = 0f;
                s.Knock = VgShoveKnock;
                s.NoFx = true;
                s.Silent = true;
                s.Vg = 2;
                QueueSwing(s);
            }
            BroadcastFx(FxKind.Ring, p.Pos, p.VgStance == 0 ? VgGold : VgJade, 40f, 0.3f, p.VgStance == 0 ? Sfx.VowCut : Sfx.VowGuard);
        }

        /// Host, every tick: steps' clocks, the chain's window, the switch's cooldowns, what's due, thrown shields and walls.
        void TickVowguard(float dt)
        {
            foreach (var p in Players.Values)
            {
                if (p.Weapon.Id != WeaponId.Vowguard)
                {
                    if (p.VgStance != 0 || p.VgAtV != 0 || p.VgAtS != 0 || p.VgFaith != 0)
                    {
                        p.VgStance = 0;
                        p.VgAtV = p.VgAtS = 0;
                        p.VgFaith = 0;
                    }
                    continue;
                }
                p.VgSwitchCd = Math.Max(0f, p.VgSwitchCd - dt);
                p.VgSlamCd = Math.Max(0f, p.VgSlamCd - dt);
                p.VgSnapCd = Math.Max(0f, p.VgSnapCd - dt);
                p.VgBlockT = Math.Max(0f, p.VgBlockT - dt);
                bool was = p.VgT < p.VgDur;
                p.VgT = Math.Min(p.VgT + dt, 99f);
                if (p.VgT >= p.VgDur)
                {
                    if (was)
                        p.VgIdle = 0f;
                    p.VgIdle += dt;
                    if (p.VgIdle > VgChainWindow)
                    {
                        if (p.VgStance == 0) p.VgAtV = 0;
                        else p.VgAtS = 0;
                    }
                }
                if (p.Downed)
                {
                    p.VgT = 99f;
                    CancelVgStep(p);
                }
            }
            for (int i = vgEvents.Count - 1; i >= 0; i--)
            {
                var e = vgEvents[i];
                if ((e.Wait -= dt) > 0f)
                    continue;
                vgEvents.RemoveAt(i);
                Player p;
                if (!Players.TryGetValue(e.Owner, out p) || p.Downed || p.Weapon.Id != WeaponId.Vowguard)
                    continue;
                switch (e.Kind)
                {
                    case VgDue.Toss:
                        var toss = new VgToss { Owner = p.Id, At = p.Pos, Hops = VowguardMotion.TossHops, Dmg = e.Dmg, Heal = VowguardMotion.TossHeal * e.Mult };
                        vgTosses.Add(toss);
                        VgTossNext(p, toss, e.Aim);
                        break;
                    case VgDue.Ward:
                        foreach (var q in Players.Values)
                            if (!q.Downed && !q.Pos.FartherThan(p.Pos, VowguardMotion.HaloR + q.Def.BodyR))
                            {
                                Ward(q, VowguardMotion.WardAmt);
                                LightMark(q, 2, 0f, false);
                            }
                        Knockback(p.Pos, VowguardMotion.HaloR, VowguardMotion.HaloPush, 0f);
                        break;
                    case VgDue.Wall:
                        VgRaiseWall(p, e.Aim, e.Bonus);
                        break;
                    case VgDue.Slam:
                        CutBulletsInCircle(p.Pos, VgSlamR);
                        Knockback(p.Pos, VgSlamR, VgSlamPush, 0f);
                        break;
                    default:
                        VgHeal(p, e);
                        break;
                }
            }
            for (int i = vgTosses.Count - 1; i >= 0; i--)
            {
                var t = vgTosses[i];
                if ((t.Left -= dt) > 0f)
                    continue;
                Player p;
                if (!Players.TryGetValue(t.Owner, out p) || p.Downed || p.Weapon.Id != WeaponId.Vowguard || !VgTossArrive(p, t))
                    vgTosses.Remove(t);
            }
            for (int i = vgWalls.Count - 1; i >= 0; i--)
            {
                var w = vgWalls[i];
                if ((w.Life -= dt) <= 0f)
                {
                    vgWalls.RemoveAt(i);
                    continue;
                }
                Player owner;
                Players.TryGetValue(w.Owner, out owner);
                foreach (var q in Players.Values)
                    if (!q.Downed && !q.Pos.FartherThan(w.Pos, VowguardMotion.WallR + q.Def.BodyR))
                        Heal(q, VowguardMotion.WallHeal * dt, owner);
            }
        }

        /// One of a step's heals landing: round you, or down the lane you aimed.
        void VgHeal(Player p, VgEvent e)
        {
            var h = e.Heal;
            float amt = h.Amt * e.Mult + e.Bonus;
            V2 dir = V2.FromAngle(e.Aim);
            foreach (var q in Players.Values)
            {
                if (q.Downed)
                    continue;
                V2 rel = q.Pos - p.Pos;
                if (h.K == VowguardMotion.HealKind.Lane)
                {
                    float along = Dot(rel, dir);
                    if (q.Id == p.Id || along < 0f || along > h.R + q.Def.BodyR || Math.Abs(Dot(rel, dir.Orthogonal())) > h.Width + q.Def.BodyR)
                        continue;
                }
                else if (q.Pos.FartherThan(p.Pos, h.R + q.Def.BodyR))
                    continue;
                Heal(q, amt, p);
                if (q.Id != p.Id)
                    LightMark(q, 1, 0f, false);
            }
        }

        /// Your own game, every tick: the stance switch on the weapon-action key, and Slam and Snap's cooldowns (the ring round
        /// you). Returns true while the Vowguard is out (nothing else uses the key then).
        bool LocalVowguard(Player me, V2 aimAt, bool pressed, float dt)
        {
            vgSwitchLocalCd = Math.Max(0f, vgSwitchLocalCd - dt);
            vgSlamLocalCd = Math.Max(0f, vgSlamLocalCd - dt);
            vgSnapLocalCd = Math.Max(0f, vgSnapLocalCd - dt);
            if (me.Weapon.Id != WeaponId.Vowguard)
                return false;
            if (!pressed || vgSwitchLocalCd > 0f || me.Downed || me.StunT > 0f)
                return true;
            vgSwitchLocalCd = VgSwitchCd;
            if (me.VgStance == 0)
            {
                if (vgSlamLocalCd <= 0f) vgSlamLocalCd = VgAltCd;
            }
            else if (vgSnapLocalCd <= 0f)
                vgSnapLocalCd = VgAltCd;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.VgStance, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.VgStance);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// Your own game: until the switch's next move (Slam or Snap) is ready, s.
        public float VgAltLocalCd(Player me) => me.VgStance == 0 ? vgSlamLocalCd : vgSnapLocalCd;

        // --- Network: the player's Vowguard fields (SyncPlayer) ---

        void SyncVowguard(NetSync s, Player p)
        {
            s.Byte(ref p.VgStance);  // the Vowguard
            s.Byte(ref p.VgAtV);
            s.Byte(ref p.VgAtS);
            s.Byte(ref p.VgMoveId);
            s.Byte(ref p.VgCount);
            s.Byte(ref p.VgFaith);
        }
    }
}
