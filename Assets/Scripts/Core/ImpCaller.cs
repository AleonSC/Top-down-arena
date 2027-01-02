using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Imp Caller (Docs/ImpCallerRework.md). An imp a second, up to CompanionCount, waits behind you (TickMinions tops them up).
    ///   Clingers (Fire)    a tap throws one at the enemy nearest your cursor (PickGoal). It lands on its back (ImpLandDamage), then bites
    ///                      (ImpBiteDps) for ImpClingTime, and runs home to you. If its enemy dies it jumps on another within ImpHopRange.
    ///                      A light enemy with one on it staggers about and aims at nothing (`Enemy.ClungT`, ClungTarget).
    ///                      Held ImpSnapHold: you snap your fingers and every imp that clings goes off, one enemy after the other (the nearest
    ///                      first): the Imp's Damage each, ImpSnapMore more for each other one on the same enemy. None clinging: it throws one.
    ///   Ring Dance (Alt)   held, RingDanceMax at most: the waiting imps dance round you, bat enemy shots back out and hurt what touches the
    ///                      ring (RingDanceDps). Let go: each flies at one of the nearest enemies and goes off. RingDanceCd from then.
    /// Light enemies are thrown by a blast; heavies, mini-bosses and bosses only take the damage.
    /// What an imp is doing is `Minion.Stacks` (ImpWaiting...), and `LinkTo` the enemy it's on or after (dancing: the dance's time in ms), both
    /// in the snapshot, so every screen draws it from there. Look: Game/ImpCallerLook.cs; the body: SummonerMoves.cs.
    public partial class Game
    {
        /// Its entry (SummonerWeapons, Summoner.cs): its numbers, its place in the lobby and its text.
        static WeaponDef ImpCallerDef() => new WeaponDef
        {
            FireInterval = 0.35f, CompanionCount = 5, BotRange = 380f,
            Id = WeaponId.ImpCaller, Charge = true, BotAltHold = true, Kit = Kit.Summoner, Role = Role.Dps, Choice = 2, Companion = MinionKind.Imp, CompanionRespawn = 1f,
            BotAlt = ImpCallerBotAlt,
            Range = (g, p, w, x) => ImpReach * PierceReach(p),
            Mods = WeaponMods.Say(ModId.Homing, "imps pick an enemy 50% farther from your cursor per stack, and one sent at empty ground turns onto an enemy near it. 5% less damage per stack"),
            Name = "Imp Caller",
            Desc = "Primary Fire: Clingers. Tap to throw an imp on an enemy's back: it bites and sends them staggering. Hold to snap your fingers: every clinging imp explodes, harder the more share an enemy.\n\nAlternative Fire: Ring Dance. Hold: your waiting imps dance around you and bat shots away. Let go: each flies at an enemy and explodes.",
            ExtraDesc = "+1 Imp, and they arrive 50% faster",
        };

        /// Its upgrade card (SummonerCards, Summoner.cs).
        static UpgradeDef ImpCallerCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.ImpCaller }, MaxStacks = 2, Name = "Imp Horde", Desc = "Hold 1 more imp, and they come 20% faster",
            Apply = s => { s.ImpExtra += 1; s.ImpRateMult += 0.2f; } };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef ImpMinion() => new MinionDef { Name = "Imp", Radius = 8f, Sides = 3, Color = new Rgba(0.86f, 0.22f, 0.56f), Move = MinionMove.Chase, Speed = 240f,
            Attack = MinionAttack.Explode, Damage = 45f, Range = 55f };

        public const int ImpWaiting = 0, ImpThrown = 1, ImpClinging = 2, ImpLit = 3, ImpDancing = 4, ImpFlung = 5, ImpBack = 6;
        public const float ImpReach = 600f, ImpSpeed = 640f, ImpOutMax = 2.5f, ImpThrowGap = 0.15f;  // (ImpThrowGap: s between throws)
        public const float ImpLandDamage = 10f, ImpBiteDps = 12f, ImpBiteEvery = 0.25f, ImpClingTime = 4f, ImpHopRange = 160f, ImpLostRange = 90f;
        public const float ImpSnapHold = 0.45f, ImpSnapMore = 0.25f, ImpSnapWider = 6f;  // s to hold Fire; more damage for each other imp on it; px wider
        public const float ImpFuse = 0.1f, ImpFuseEach = 0.08f, ImpFuseMax = 0.5f, ImpBurstFxT = 1.1f;
        public const float ImpThrowAir = 0.45f, ImpThrowBack = 40f;  // what a blast does to light enemies
        public const float RingDanceR = 44f, RingDanceTouch = 10f, RingDanceMax = 3f, RingDanceCd = 8f, RingDanceDps = 20f, RingDanceEvery = 0.25f, RingDanceBounce = 9f;
        public const float RingDanceForm = 0.25f, RingDanceFling = 420f;  // s they take to form the ring; px they fly at when you let go
        public static readonly Rgba RingDanceColor = new Rgba(1f, 0.45f, 0.25f);

        static float ImpPower(Player p) => p.Stats.DmgMult * p.Stats.MinionDmgMult * HomingCost(p);  // (Homing Rounds trade damage for forgiveness)

        static Rgba ImpColor => Kits.Get(MinionKind.Imp).Color;

        /// How far round the ring has turned `t` s into the dance: faster and faster.
        public static float RingDanceSpin(float t) => 1.1f + 2.2f * t + 2.2f * t * t;

        bool OwnImp(Minion m, Player p) => m.Kind == MinionKind.Imp && m.Owner == p.Id && m.Companion;

        /// An Imp Caller's imp that's thrown, clings or dances: it's drawn where its enemy or you are, not along the floor.
        public bool ImpFlies(Minion m) => m.Kind == MinionKind.Imp && m.Stacks != ImpWaiting && m.Stacks != ImpBack;

        int ImpsIn(Player p, int state)
        {
            int n = 0;
            foreach (var m in Minions.Values)
                if (m.Kind == MinionKind.Imp && m.Owner == p.Id && m.Stacks == state)
                    n++;
            return n;
        }

        /// A player's imps dance round them now (any screen).
        public bool RingDancing(Player p) => p.Weapon != null && p.Weapon.Id == WeaponId.ImpCaller && ImpsIn(p, ImpDancing) > 0;

        // --- your own game -----------------------------------------------------------------------------------------------------

        float ringDanceCdLocal, ringDanceLocal = -1f;  // the cooldown on your screen; how long you've held it (-1: not)

        bool LocalRingDance(Player me, V2 aimAt, bool held, bool pressed, float dt)
        {
            ringDanceCdLocal = Math.Max(0f, ringDanceCdLocal - dt);
            if (ringDanceLocal >= 0f)
            {
                ringDanceLocal += dt;
                bool gone = me.Weapon.Id != WeaponId.ImpCaller;
                if (held && !gone && !me.Downed && ringDanceLocal < RingDanceMax)
                    return true;
                ringDanceLocal = -1f;
                ringDanceCdLocal = RingDanceCd;
                return !gone && SendSummonerAlt(WeaponAlt.RingDanceOff, aimAt);
            }
            if (me.Weapon.Id != WeaponId.ImpCaller || !pressed || ringDanceCdLocal > 0f || ImpsIn(me, ImpWaiting) == 0)
                return false;  // (no imp waiting by you: nothing happens)
            ringDanceLocal = 0f;
            return SendSummonerAlt(WeaponAlt.RingDance, aimAt);
        }

        // --- host: the throw and the snap ------------------------------------------------------------------------------------------

        /// Fire was let go (or held to the end: LocalBow).
        void FireImpCaller(Player p, float charge)
        {
            if (charge >= 0.95f && SnapImps(p))
                return;
            Minion imp = null;
            foreach (var m in Minions.Values)  // the one that has waited longest
                if (OwnImp(m, p) && m.Stacks == ImpWaiting && (imp == null || m.Id < imp.Id))
                    imp = m;
            if (imp == null)
                return;
            PickGoal(p, imp, ImpReach * PierceReach(p));
            imp.Cd = 0f;
            imp.Pos = p.Pos + V2.FromAngle(p.Aim) * p.Def.BodyR;
            SetImp(imp, ImpThrown, imp.GoalEnemy);
            p.Run.ShotsFired++;
            BroadcastSound(Sfx.ImpSend);
        }

        static void SetImp(Minion m, int state, int link = 0)
        {
            m.Stacks = state;
            m.LinkTo = link;
            m.SentT = 0f;
            m.Hold = 0f;
            m.Seat = 0;
        }

        /// Every imp of theirs that clings is lit. False: none does.
        bool SnapImps(Player p)
        {
            var on = new List<Minion>();
            foreach (var m in Minions.Values)
                if (OwnImp(m, p) && m.Stacks == ImpClinging)
                    on.Add(m);
            if (on.Count == 0)
                return false;
            on.Sort((a, b) => a.LinkTo == b.LinkTo ? a.Id.CompareTo(b.Id) : a.Pos.DistanceSq(p.Pos) != b.Pos.DistanceSq(p.Pos) ? a.Pos.DistanceSq(p.Pos).CompareTo(b.Pos.DistanceSq(p.Pos)) : a.LinkTo.CompareTo(b.LinkTo));
            int nth = -1, last = 0;
            foreach (var m in on)
            {
                if (nth < 0 || m.LinkTo != last)
                    nth++;
                last = m.LinkTo;
                SetImp(m, ImpLit, m.LinkTo);
                m.Hold = Math.Min(ImpFuseMax, ImpFuse + ImpFuseEach * nth);
            }
            BroadcastFx(FxKind.ImpSnap, p.Pos, new V2(p.Id, nth + 1), RingDanceColor, 0f, ImpFuseMax, Sfx.ImpSnap);
            return true;
        }

        // --- host: the imps, each tick ---------------------------------------------------------------------------------------------

        /// Where its place behind you is.
        V2 ImpSeat(Minion m, Player p)
        {
            if (m.Seat == 0)
            {
                long taken = 0;
                foreach (var o in Minions.Values)
                    if (OwnImp(o, p) && o.Seat > 0)
                        taken |= 1L << o.Seat;
                m.Seat = 1;
                while (m.Seat < 40 && (taken & 1L << m.Seat) != 0)
                    m.Seat++;
            }
            int k = m.Seat - 1, row = k / 5;
            k -= row * 5;
            return p.Pos + V2.FromAngle(p.Aim + MathX.Pi + (k - 2) * 0.62f) * ((k % 2 == 0 ? 42f : 56f) + 30f * row);
        }

        /// One imp of an Imp Caller (TickMinions, in place of the usual moves).
        void MoveImp(Minion m, Player owner, float dt)
        {
            m.SentT += dt;
            switch (m.Stacks)
            {
                case ImpWaiting:
                case ImpBack:
                {
                    bool back = m.Stacks == ImpBack;
                    V2 to = ImpSeat(m, owner) - m.Pos;
                    m.Pos += to.LimitLength(m.Def.Speed * (back ? 1.7f : 1f) * dt);
                    m.Aim = back && to.Length > 24f ? to.Angle : owner.Aim;
                    if (back && to.Length < 16f)
                        m.Stacks = ImpWaiting;
                    break;
                }
                case ImpThrown: FlyImp(m, owner, dt); break;
                case ImpClinging: ClingImp(m, owner, dt); break;
                case ImpLit:
                {
                    Enemy e;
                    if (TryFoe(m.LinkTo, out e))
                        m.Pos = e.Pos;
                    m.Hold -= dt;
                    break;
                }
                case ImpFlung:
                {
                    Enemy e = ImpPrey(m);
                    if (e == null && (e = NearestEnemy(m.Pos, Targetable, ImpHopRange, owner.Id)) != null)
                        m.LinkTo = e.Id;
                    V2 to = e != null ? e.Pos - m.Pos : V2.Zero;
                    if (e == null || to.Length <= e.Radius + m.Def.Radius + ImpSpeed * dt || m.SentT > ImpOutMax)
                    {
                        m.Hold = -1f;  // there, or nothing left to fly at: TickImps sets it off
                        break;
                    }
                    m.Aim = to.Angle;
                    m.Pos += to.Normalized() * ImpSpeed * dt;
                    break;
                }
            }
            m.Pos = ClampToArena(m.Pos, m.Def.Radius);
        }

        /// The enemy it's on or after, while it can be.
        Enemy ImpPrey(Minion m)
        {
            Enemy e;
            return m.LinkTo != 0 && TryFoe(m.LinkTo, out e) && Targetable(e) && e.Hp > 0f ? e : null;
        }

        void FlyImp(Minion m, Player owner, float dt)
        {
            Enemy e = ImpPrey(m), hit = null;
            if (e == null && owner.Stats.Homing > 0f)
                e = NearestEnemy(m.Pos, Targetable, HomingRange, owner.Id);  // Homing Rounds: onto one close by
            m.LinkTo = e != null ? e.Id : 0;
            if (e != null)
                m.Goal = e.Pos;
            V2 to = m.Goal - m.Pos;
            if (to.Length > 1f)
                m.Aim = to.Angle;
            m.Pos += to.LimitLength(ImpSpeed * dt);
            foreach (var o in AllFoes(by: owner.Id))  // its enemy, or thrown at the floor, whatever it meets
                if ((e == null || o == e) && Targetable(o) && o.Pos.CloserThan(m.Pos, o.Radius + m.Def.Radius + 4f))
                {
                    hit = o;
                    break;
                }
            if (hit != null)
            {
                LatchImp(m, owner, hit);
                return;
            }
            if (to.Length > ImpSpeed * dt + 2f && m.SentT < ImpOutMax)
                return;
            e = NearestEnemy(m.Pos, Targetable, ImpLostRange, owner.Id);  // landed on the floor: at one near by, or home
            if (e != null && m.SentT < ImpOutMax)
                m.LinkTo = e.Id;
            else
                SetImp(m, ImpBack);
        }

        void LatchImp(Minion m, Player owner, Enemy e)
        {
            float left = m.Cd > 0f ? m.Cd : ImpClingTime, dmg = ImpLandDamage * ImpPower(owner);
            SetImp(m, ImpClinging, e.Id);
            m.Cd = left;
            m.Ang = 0f;
            m.Pos = e.Pos;
            WeaponHurt(e, dmg, owner.Id);
            ModHit(e, owner.Id, dmg, Defs.FireShot, default(V2));
            owner.Run.ShotsHit++;
            BroadcastSound(Sfx.ImpLatch);
        }

        void ClingImp(Minion m, Player owner, float dt)
        {
            Enemy e = ImpPrey(m);
            m.Cd -= dt;
            if (m.Cd <= 0f)
            {
                SetImp(m, ImpBack);  // had enough: home
                return;
            }
            if (e == null)
            {
                float left = m.Cd;
                e = NearestEnemy(m.Pos, Targetable, ImpHopRange, owner.Id);
                SetImp(m, e != null ? ImpThrown : ImpBack, e != null ? e.Id : 0);
                m.Cd = left;
                m.Goal = e != null ? e.Pos : m.Pos;
                return;
            }
            m.Pos = e.Pos;
            m.Aim = e.Facing;
            if (Staggers(e))
                e.ClungT = 0.15f;
            m.Ang += dt;
            if (m.Ang < ImpBiteEvery)
                return;
            m.Ang -= ImpBiteEvery;
            WeaponHurt(e, ImpBiteDps * ImpBiteEvery * ImpPower(owner), owner.Id);
        }

        /// A light enemy: an imp on its back sends it staggering, a blast throws it.
        static bool Staggers(Enemy e) => !Heavy(e) && !e.Def.Mini && e.Stand == null && e.Def.Speed > 0f;

        /// Where an enemy with an imp on its back thinks you are: a spot that goes round and round it.
        V2 ClungTarget(Enemy e, V2 tpos)
        {
            if (e.ClungT <= 0f)
                return tpos;
            float a = e.T * 2.6f + e.Id * 1.7f + 1.1f * (float)Math.Sin(e.T * 4.3f + e.Id);
            return e.Pos + V2.FromAngle(a) * 140f;
        }

        /// After the minions have moved (TickSummonerAlts): the dances, then what goes off.
        void TickImps(float dt)
        {
            foreach (var p in Players.Values)
                if (p.RingDanceT > 0f)
                    TickRingDance(p, dt);
            impsGo.Clear();
            foreach (var m in Minions.Values)
                if (m.Kind == MinionKind.Imp && m.Hold <= 0f && (m.Stacks == ImpLit || m.Stacks == ImpFlung && m.Hold < 0f))
                    impsGo.Add(m);
            foreach (var m in impsGo)
            {
                Player p;
                if (!Minions.ContainsKey(m.Id) || !Players.TryGetValue(m.Owner, out p))
                    continue;  // (went off with another on the same enemy)
                int n = 0;
                foreach (var o in impsGo)
                    if (o == m || m.Stacks == ImpLit && o.Stacks == ImpLit && o.Owner == m.Owner && o.LinkTo == m.LinkTo)
                    {
                        n++;
                        Minions.Remove(o.Id);
                    }
                BurstImps(p, m.Pos, n, m.LinkTo);
            }
        }

        readonly List<Minion> impsGo = new List<Minion>();

        /// `n` imps go off at `at`, on `on`'s back (or at it).
        void BurstImps(Player p, V2 at, int n, int on)
        {
            var d = Kits.Get(MinionKind.Imp);
            float r = d.Range + ImpSnapWider * (n - 1), dmg = d.Damage * n * (1f + ImpSnapMore * (n - 1)) * ImpPower(p);
            foreach (var e in FoesInCircle(at, r, by: p.Id))
            {
                WeaponHurt(e, dmg, p.Id);
                ModHit(e, p.Id, dmg, Defs.FireShot, default(V2));
                V2 from = e.Id == on ? p.Pos : at;
                RockFrom(e, from, ImpThrowBack);  // (only the ones too heavy to throw)
                if (!Staggers(e))
                    continue;
                if (e.Id == on)
                    Launch(e, ImpThrowAir);
                ShoveFrom(e, from, ImpThrowBack);
            }
            BroadcastFx(FxKind.ImpBurst, at, new V2(n, on), ImpColor, r, ImpBurstFxT, Sfx.ImpBurst);
        }

        // --- host: the Ring Dance --------------------------------------------------------------------------------------------------

        void HostRingDance(Player p, bool on)
        {
            if (!on)
            {
                if (p.RingDanceT > 0f)
                    EndRingDance(p);
                return;
            }
            if (p.RingDanceT > 0f || hostClock < p.RingDanceReadyAt || ImpsIn(p, ImpWaiting) == 0)
                return;  // (no imp waiting: nothing happens, and the cooldown isn't spent)
            p.RingDanceT = 0.001f;
            p.RingDanceHitT = RingDanceForm;
            BroadcastSound(Sfx.RingDance);
        }

        List<Minion> RingOf(Player p)
        {
            var ring = new List<Minion>();
            foreach (var m in Minions.Values)
                if (OwnImp(m, p) && m.Stacks == ImpDancing)
                    ring.Add(m);
            ring.Sort((a, b) => a.Id.CompareTo(b.Id));
            return ring;
        }

        void TickRingDance(Player p, float dt)
        {
            p.RingDanceT += dt;
            foreach (var m in Minions.Values)  // those that come meanwhile join in
                if (OwnImp(m, p) && m.Stacks == ImpWaiting)
                    SetImp(m, ImpDancing);
            var ring = RingOf(p);
            if (ring.Count == 0 || p.Weapon.Id != WeaponId.ImpCaller || p.Downed || p.StunT > 0f || p.RingDanceT >= RingDanceMax || State == MatchState.GameOver)
            {
                EndRingDance(p);
                return;
            }
            float spin = RingDanceSpin(p.RingDanceT);
            for (int i = 0; i < ring.Count; i++)
            {
                var m = ring[i];
                float a = spin + i * MathX.Tau / ring.Count;
                V2 at = p.Pos + V2.FromAngle(a) * RingDanceR;
                m.Pos = ClampToArena(p.RingDanceT < RingDanceForm || m.SentT < RingDanceForm ? m.Pos + (at - m.Pos).LimitLength(700f * dt) : at, m.Def.Radius);
                m.Aim = a + MathX.Pi;  // (facing in, hand in hand)
                m.LinkTo = (int)(p.RingDanceT * 1000f);
            }
            if (p.RingDanceT < RingDanceForm)
                return;
            if (DeflectInCircle(p, p.Pos, RingDanceR + RingDanceTouch, Defs.FireShot) > 0)
                BroadcastSound(Sfx.RingDanceBat);
            p.RingDanceHitT -= dt;
            if (p.RingDanceHitT > 0f)
                return;
            p.RingDanceHitT += RingDanceEvery;
            foreach (var e in FoesInCircle(p.Pos, RingDanceR + RingDanceTouch, by: p.Id))
            {
                WeaponHurt(e, RingDanceDps * RingDanceEvery * ImpPower(p), p.Id);
                RockFrom(e, p.Pos, RingDanceBounce);
                if (Staggers(e))
                    ShoveFrom(e, p.Pos, RingDanceBounce);
            }
        }

        /// Let go, or the time is up: each flies at one of the nearest enemies.
        void EndRingDance(Player p)
        {
            p.RingDanceT = 0f;
            p.RingDanceReadyAt = hostClock + RingDanceCd;
            var ring = RingOf(p);
            var foes = new List<Enemy>();
            foreach (var e in AllFoes(by: p.Id))
                if (Targetable(e) && e.Pos.CloserThan(p.Pos, RingDanceFling + e.Radius))
                    foes.Add(e);
            foes.Sort((a, b) => a.Pos.DistanceSq(p.Pos).CompareTo(b.Pos.DistanceSq(p.Pos)));
            int n = ring.Count;
            for (int i = 0; i < n; i++)
            {
                if (foes.Count == 0)
                {
                    SetImp(ring[i], ImpBack);
                    continue;
                }
                var e = foes[i % foes.Count];
                float way = (e.Pos - p.Pos).Angle, best = 9f;
                Minion pick = null;
                foreach (var m in ring)  // the dancer nearest to that side
                {
                    float off = Math.Abs(MathX.WrapPi((m.Pos - p.Pos).Angle - way));
                    if (m.Stacks == ImpDancing && off < best)
                    {
                        best = off;
                        pick = m;
                    }
                }
                SetImp(pick, ImpFlung, e.Id);
            }
            if (n > 0)
                BroadcastFx(FxKind.RingDanceEnd, p.Pos, new V2(p.Id, n), RingDanceColor, RingDanceR, 0.4f, foes.Count > 0 ? Sfx.ImpSend : Sfx.None);
        }

        // --- Bots --------------------------------------------------------------------------------------------------------------------

        /// A bot's trigger: taps while an imp waits; holds for the snap once four cling, or there's nothing left to throw at.
        bool BotImpFire(Player me, bool firing)
        {
            int on = ImpsIn(me, ImpClinging);
            if (on >= 4 || on > 0 && !firing)
                return true;
            return firing && ImpsIn(me, ImpWaiting) > 0 && bowDraw < BowMinDraw;
        }

        /// The Ring Dance when they crowd in close or shots rain on it; let go once they've backed off.
        static bool ImpCallerBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            int close = g.EnemiesNear(v.Me.Pos, RingDanceR + 80f);
            if (g.botAltWas)
                return g.ringDanceLocal >= 0f && (g.ringDanceLocal < 0.7f || close > 0 || v.Incoming > 0);
            return g.ringDanceCdLocal <= 0f && g.ImpsIn(v.Me, ImpWaiting) >= 2 && g.Tap(close >= 2 || v.Incoming >= 4, 1f);
        }
    }

    public partial class Player
    {
        public float RingDanceT, RingDanceHitT, RingDanceReadyAt;  // host: how long the ring has danced (0: it doesn't), to its next hit, when it's ready again (ImpCaller.cs)
    }

    public partial class Enemy
    {
        public float ClungT;  // host: an imp is on its back (over 0), and it staggers about (ImpCaller.cs)
    }
}
