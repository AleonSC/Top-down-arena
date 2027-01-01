using System;
using System.Collections.Generic;

namespace Arena
{
    /// Living Bolt: the DPS Elementalist's second ultimate (lobby key 1 of the Ultimate row; Bullet Rain stays the default). You are ball lightning
    /// (Docs/LivingBoltRework.md: the owner's pick, "Ball Lightning").
    ///   - Channel (BoltChannel s): arcs gather onto you; you can't move or attack. Then the sky hits you and you curl up into the ball.
    ///   - The ball (BoltTime s): your weapon is put away and you roll at your own pace. Fire HELD ricochets you from enemy to enemy among those within
    ///     BoltSeek px of your cursor and BoltRange px of you, a new one every BoltHop s, always the one you've left alone the longest (BoltTarget). Only one
    ///     there: you bounce off the floor beside it and back (BoltRebound s a leg). A CLICK with nobody at your cursor zips you to it (walls and props stop
    ///     you short, as the Blink). You can't be hurt on the way (BoltInvuln s a hop).
    ///   - Shock: every enemy within BoltWidth px of a hop's path (plus its size) takes BoltDamage and a BoltStun s stun (heavies and bosses: the damage only)
    ///     as you pass it, at most once in BoltHitGap s. It's lightning: wet enemies arc on (WetArcs). Each hit grows you (Player.BoltHits, up to BoltGrown).
    ///   - The end (BoltRise s, when the time is up or your ultimate's key is pressed again: BoltPress): you rise, slow, dragging in everyone within BoltPullR px,
    ///     then slam: BoltSlamDamage and BoltSlamPerHit a hit within BoltSlamRadius px, thrown out and up (Launch.cs); the big ones are rocked back. You break into
    ///     BoltSmall small balls that fly on for BoltSmallTime s, BoltSmallDamage each to whoever they touch.
    ///     Going down, the wave ending or the slot changing ends it at once, with no slam.
    /// All damage scales by your damage. Mastered: BoltTimeMastered s, and BoltSmallMastered small balls.
    /// Like the Blink, your own game picks the target and moves you (LocalLivingBolt, eased over BoltTravel s) and sends Msg.WeaponDash (WeaponAlt.Bolt) to the
    /// host, which shocks along the path from where it last had you (HostBoltDash).
    /// Replicated: Player.BoltT (time left, the channel included; 0 = off), BoltAge (seconds since the cast) and BoltHits. FxKind.LivingBolt is one hop,
    /// FxKind.LivingBoltSlam the end. Drawn by Game/LivingBoltLook.cs (the 3D view: Game/Views/Models/BallLightning.cs).
    public partial class Game
    {
        public const float BoltChannel = 0.5f, BoltTime = 10f, BoltTimeMastered = 13f;
        public const float BoltRange = 260f, BoltSeek = 150f, BoltLock = 0.12f, BoltInvuln = 0.16f, BoltMinDash = 12f;
        public const float BoltHop = 0.14f, BoltRebound = 0.1f, BoltReboundOut = 70f, BoltBeside = 14f;  // enemy to enemy; one leg off a lone one, and how far past its edge; where a strike stops short of it
        public const float BoltWidth = 30f, BoltDamage = 30f, BoltStun = 0.3f, BoltHitGap = 0.13f;
        public const int BoltGrown = 20;           // hits until it's as big, and its slam as hard, as it gets
        public const float BoltRise = 0.6f, BoltRiseSpeed = 0.5f, BoltPullR = 190f, BoltPull = 210f, BoltPullTo = 34f;  // the end's wind-up; the pull in px a second
        public const float BoltSlamRadius = 148f, BoltSlamDamage = 100f, BoltSlamPerHit = 5f, BoltSlamThrow = 54f, BoltSlamAir = 0.6f;
        public const int BoltSmall = 7, BoltSmallMastered = 12;
        public const float BoltSmallDamage = 25f, BoltSmallTime = 0.85f, BoltSmallFrom = 34f, BoltSmallReach = 190f, BoltSmallWidth = 16f;
        public const float BoltTravel = 0.09f;     // a hop carries you along its path in this long (eased out: fast off the mark)
        public const float BoltDashFx = 0.7f;      // a hop's look: the streak, the strike, the burn it leaves
        public const float BoltSlamFx = 2.2f;      // the slam's
        const float BoltSlack = 80f;               // the host lets a hop run this much past its reach (where it had you lags a little)
        public static readonly Rgba BoltCyan = new Rgba(0.38f, 0.82f, 1f), BoltWhite = new Rgba(0.96f, 0.99f, 1f), BoltGold = new Rgba(1f, 0.79f, 0.29f);

        /// Living Bolt's entry: key 1 of the DPS Elementalist's Ultimate row. Upgrades.Abilities gathers it.
        internal static readonly AbilityDef[] BoltUltimates =
        {
            new AbilityDef
            {
                Id = AbilityId.LivingBolt, Kit = Kit.Elementalist, Role = Role.Dps, Choice = AbilityDef.Ult, UltKey = 1,
                Name = "Living Bolt", Cooldown = 80f,
                Desc = "Become ball lightning for 10 s: hold Fire to ricochet between enemies at your cursor, click to zip there. You grow with every hit, then slam down and break apart. Press again to slam early.",
                Capstone = "Lasts 13 s and breaks into 12 small balls, not 7.",
                Bot = b => b.HaveTarget && b.TargetD < BoltRange + 120f,
            },
        };

        /// On (the channel included).
        public static bool BoltOn(Player p) => p.BoltT > 0f && !p.Downed;
        /// Past the channel: you're the ball.
        public static bool BoltCharged(Player p) => BoltOn(p) && p.BoltAge >= BoltChannel;
        /// The end's wind-up: no more hops.
        public static bool BoltEnding(Player p) => BoltCharged(p) && p.BoltT <= BoltRise;
        /// How far it has grown, 0..1.
        public static float BoltGrowth(Player p) => Math.Min(1f, p.BoltHits / (float)BoltGrown);
        /// Your speed share (Player.Speed): rooted while it channels, slow while it rises.
        public static float BoltSpeed(Player p) => p.BoltT <= 0f ? 1f : p.BoltAge < BoltChannel ? 0f : p.BoltT <= BoltRise ? BoltRiseSpeed : 1f;
        /// The ultimate's key, pressed again while you're the ball: the slam, now.
        public bool BoltPress(Player p, int slot) => p.Slots[slot].Id == AbilityId.LivingBolt && BoltCharged(p) && !BoltEnding(p);

        /// Where a hop toward `aimAt` lands: up to BoltRange along the line to it (along your aim if the cursor is on you),
        /// stopped short by walls and props.
        public V2 BoltLanding(Player p, V2 aimAt)
        {
            V2 off = aimAt - p.Pos;
            if (off.Length < 1f)
                off = V2.FromAngle(p.Aim);
            return TeleportLanding(p.Pos, p.Pos + off.LimitLength(BoltRange), p.Def.BodyR);
        }

        void CastLivingBolt(Player p, bool mastered)
        {
            p.BoltT = BoltChannel + (mastered ? BoltTimeMastered : BoltTime);
            p.BoltAge = 0f;
            p.BoltLockT = 0f;
            p.BoltHits = 0;
            p.BoltMastered = mastered;
            p.BoltUp = true;
            p.UltT = p.BoltT;
            BroadcastFx(FxKind.Ring, p.Pos, BoltCyan, 70f, BoltChannel, Sfx.BoltCharge);
        }

        /// Host: the ultimate's key again (BoltPress).
        void BringBoltDown(Player p)
        {
            p.BoltT = Math.Min(p.BoltT, BoltRise);
            p.UltT = p.BoltT;
        }

        /// It ends: on time with the slam; going down, the wave over or the slot changed without.
        void EndLivingBolt(Player p, bool slam)
        {
            if (!p.BoltUp)
                return;
            p.BoltUp = false;
            p.BoltT = 0f;
            if (p.Slots[Upgrades.UltSlot].Id == AbilityId.LivingBolt)
                p.UltT = 0f;
            if (!slam)
                return;
            p.InvulnT = Math.Max(p.InvulnT, 0.3f);
            float dmg = (BoltSlamDamage + BoltSlamPerHit * Math.Min(BoltGrown, p.BoltHits)) * p.Stats.DmgMult;
            foreach (var e in AllFoes(by: p.Id))
            {
                if (e.Pos.FartherOrAt(p.Pos, BoltSlamRadius + e.Radius))
                    continue;
                HurtEnemy(e, dmg, p.Id);
                WetArcs(e.Pos, e, dmg, p.Id);
                p.BoltSlammed++;
                V2 way = AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim)) * BoltSlamThrow;
                if (StaysDown(e))
                    RockBack(e, way);
                else
                {
                    KnockEnemy(e, way);
                    Launch(e, BoltSlamAir);  // Launch.cs
                }
            }
            PropBlast(p.Pos, BoltSlamRadius, p.Id);
            int n = p.BoltMastered ? BoltSmallMastered : BoltSmall;
            boltSmalls.Add(new BoltSmalls { P = p, From = p.Pos, Count = n, Dmg = BoltSmallDamage * p.Stats.DmgMult });
            BroadcastFx(FxKind.LivingBoltSlam, p.Pos, new V2(p.Id, n), BoltCyan, BoltSlamRadius, BoltSlamFx, Sfx.BoltDischarge);
        }

        // --- What it breaks into ---

        sealed class BoltSmalls { public Player P; public V2 From; public int Count; public float T, Dmg; public readonly HashSet<long> Hit = new HashSet<long>(); }
        readonly List<BoltSmalls> boltSmalls = new List<BoltSmalls>();

        /// Where the `i`th of `n` small balls is, `t` s after the slam at `from` (the look draws them there too).
        public static V2 BoltSmallAt(V2 from, int i, int n, float t)
        {
            float u = 1f - Math.Max(0f, Math.Min(1f, t / (BoltSmallTime + 0.1f)));
            return from + V2.FromAngle(i * MathX.Tau / n + 0.3f + 0.22f * (float)Math.Sin(t * 15f + i)) * (BoltSmallFrom + BoltSmallReach * (1f - u * u * u));
        }

        void TickBoltSmalls(float dt)
        {
            for (int k = boltSmalls.Count - 1; k >= 0; k--)
            {
                var s = boltSmalls[k];
                float was = s.T;
                s.T += dt;
                for (int i = 0; i < s.Count; i++)
                    foreach (var e in FoesInBox(BoltSmallAt(s.From, i, s.Count, was), BoltSmallAt(s.From, i, s.Count, s.T), BoltSmallWidth, by: s.P.Id))
                        if (s.Hit.Add(i * 10000000L + e.Id))  // (each ball hits an enemy once)
                        {
                            HurtEnemy(e, s.Dmg, s.P.Id);
                            WetArcs(e.Pos, e, s.Dmg, s.P.Id);
                            s.P.BoltSmallHits++;
                        }
                if (s.T >= BoltSmallTime)
                    boltSmalls.RemoveAt(k);
            }
        }

        // --- The hops ---

        /// How far along its path a hop is `secs` into its travel, 0..1 (eased out). The look draws the streak's head with it.
        public static float BoltHeadAt(float secs)
        {
            float k = Math.Max(0f, Math.Min(1f, secs / BoltTravel));
            return 1f - (1f - k) * (1f - k);
        }

        /// The seconds into a hop's travel at which its head is `u` (0..1) along the path: BoltHeadAt's inverse.
        public static float BoltTimeAt(float u) => (1f - (float)Math.Sqrt(Math.Max(0f, 1f - Math.Min(1f, u)))) * BoltTravel;

        /// A shock waiting for the streak to reach its enemy (HostBoltDash queues it, TickLivingBolt lands it).
        struct BoltShock { public Player P; public Enemy E; public float Wait, Dmg; }
        readonly List<BoltShock> boltShocks = new List<BoltShock>();
        readonly Dictionary<long, float> boltHitAt = new Dictionary<long, float>();  // by player and enemy, on boltClock
        float boltClock;

        void LandBoltShock(BoltShock s)
        {
            var e = s.E;
            if (e.Hp <= 0f)  // (killed before the streak got there)
                return;
            long key = s.P.Id * 10000000L + e.Id;
            if (boltHitAt.TryGetValue(key, out float at) && boltClock - at < BoltHitGap)
                return;  // (the leg off it, or two hops crossing it at once)
            boltHitAt[key] = boltClock;
            if (!Heavy(e))
                Stun(e, BoltStun);
            HurtEnemy(e, s.Dmg, s.P.Id);
            WetArcs(e.Pos, e, s.Dmg, s.P.Id);
            s.P.BoltShocks++;
            s.P.BoltHits = Math.Min(255, s.P.BoltHits + 1);
        }

        /// Host, every tick: the clocks, the ends, the pull, the small balls.
        void TickLivingBolt(float dt)
        {
            boltClock += dt;
            for (int i = boltShocks.Count - 1; i >= 0; i--)
            {
                var s = boltShocks[i];
                s.Wait -= dt;
                if (s.Wait > 0f)
                {
                    boltShocks[i] = s;
                    continue;
                }
                boltShocks.RemoveAt(i);
                LandBoltShock(s);
            }
            foreach (var p in Players.Values)
            {
                if (!p.BoltUp)
                    continue;
                p.BoltT = Math.Max(0f, p.BoltT - dt);
                p.BoltAge += dt;
                p.BoltLockT = Math.Max(0f, p.BoltLockT - dt);
                if (p.Slots[Upgrades.UltSlot].Id != AbilityId.LivingBolt || p.Downed || !AbilitiesRun)
                    EndLivingBolt(p, false);
                else if (p.BoltT <= 0f)
                    EndLivingBolt(p, true);
                else if (BoltEnding(p))
                    BoltDrags(p, dt);
            }
            TickBoltSmalls(dt);
            if (boltHitAt.Count > 400)
                boltHitAt.Clear();
        }

        /// Risen: everyone near is dragged in under it.
        void BoltDrags(Player p, float dt)
        {
            p.InvulnT = Math.Max(p.InvulnT, 0.1f);
            foreach (var e in AllFoes(by: p.Id))
            {
                if (IsSpawning(e) || e.Hp <= 0f || e.Pos.FartherOrAt(p.Pos, BoltPullR + e.Radius))
                    continue;
                V2 toward = p.Pos - e.Pos;
                float d = toward.Length, stop = BoltPullTo + e.Radius;
                if (StaysDown(e))
                    RockBack(e, toward.Normalized() * (BoltPull * dt));
                else if (d > stop + 0.5f)
                    e.Pos = ClampToArena(e.Pos + toward / d * Math.Min(BoltPull * dt, d - stop), e.Radius);
            }
        }

        /// Host: a hop to `to` (Msg.WeaponDash WeaponAlt.Bolt, or the host's own game). The path runs from where the host has them.
        void HostBoltDash(Player p, V2 to)
        {
            const float Flood = 0.3f;  // s of hops that may arrive at once (a guest's come bunched)
            if (!BoltCharged(p) || BoltEnding(p) || p.BoltLockT > Flood || State == MatchState.GameOver || !to.IsFinite)
                return;
            V2 from = p.Pos;
            V2 path = to - from;
            float len = path.Length;
            if (len > BoltRange + BoltSlack)
            {
                path *= (BoltRange + BoltSlack) / len;
                len = BoltRange + BoltSlack;
            }
            if (len < 1f)
                return;
            to = from + path;
            V2 dir = path / len;
            p.BoltLockT += BoltRebound * 0.8f;
            p.InvulnT = Math.Max(p.InvulnT, BoltInvuln);
            p.BoltDashes++;
            float dmg = BoltDamage * p.Stats.DmgMult;
            foreach (var e in AllFoes(by: p.Id))
            {
                float along = Math.Max(0f, Math.Min(len, (e.Pos - from).Dot(dir)));
                if (e.Pos.FartherThan(from + dir * along, e.Radius + BoltWidth))
                    continue;
                boltShocks.Add(new BoltShock { P = p, E = e, Dmg = dmg, Wait = BoltTimeAt(along / len) });  // as the ball passes it
            }
            BroadcastFx(FxKind.LivingBolt, from, to, BoltCyan, p.Id, BoltDashFx, Sfx.BoltDash);
        }

        float boltLocalCd, boltBuffered;
        bool boltWasFiring, boltOff;                                                     // (boltOff: it's just bounced off a lone one, and comes back)
        int boltHops;
        readonly Dictionary<int, int> boltStruck = new Dictionary<int, int>();           // your own game: the hop that last went for an enemy

        /// Who the next hop goes for: of the enemies at your cursor that you can reach, the one you've left alone the longest (then the nearest to the cursor).
        Enemy BoltTarget(Player me, V2 aimAt, out V2 strike)
        {
            Enemy best = null;
            int bestHop = 0;
            float bestD = 0f;
            strike = me.Pos;
            foreach (var e in Enemies.Values)
            {
                if (!Targetable(e) || e.Hp <= 0f || e.Pos.FartherThan(aimAt, BoltSeek + e.Radius) || e.Pos.FartherThan(me.Pos, BoltRange + e.Radius * 0.6f))
                    continue;
                boltStruck.TryGetValue(e.Id, out int hop);
                float d = e.Pos.DistanceTo(aimAt) - e.Radius;
                if (best != null && (hop > bestHop || hop == bestHop && d >= bestD))
                    continue;
                V2 want = e.Pos + AwayFrom(me.Pos, e.Pos, V2.FromAngle(me.Aim + MathX.Pi)) * (e.Radius + BoltBeside), at = TeleportLanding(me.Pos, want, me.Def.BodyR);
                if (at.FartherThan(e.Pos, e.Radius + BoltWidth))
                    continue;  // (a wall's in the way)
                best = e;
                bestHop = hop;
                bestD = d;
                strike = at;
            }
            return best;
        }

        /// Your own game, each tick: while it's on Fire is the ball's (true: Fire is taken, nothing else shoots). Held, it ricochets; a click with nobody
        /// there zips (one made too soon after the last hop goes as soon as it may).
        bool LocalLivingBolt(Player me, bool firing, V2 aimAt, float dt)
        {
            boltLocalCd -= dt;
            boltBuffered -= dt;
            BoltTravelStep(me, dt);
            if (!BoltOn(me))
            {
                boltWasFiring = boltOff = false;
                boltBuffered = 0f;
                boltStruck.Clear();
                boltHops = 0;
                return false;
            }
            if (firing && !boltWasFiring)
                boltBuffered = BoltLock + 0.05f;
            boltWasFiring = firing;
            if (!firing && boltBuffered <= 0f || !BoltCharged(me) || BoltEnding(me) || boltLocalCd > 0f || me.StunT > 0f || me.ParryActive || State == MatchState.GameOver)
                return true;
            var foe = BoltTarget(me, aimAt, out V2 to);
            float rest = BoltHop;
            if (foe != null && !boltOff && boltHops > 0 && boltStruck.TryGetValue(foe.Id, out int last) && last == boltHops)
            {
                // the one it has just hit, and nobody else: off the floor beside it, a third of the way round, and back
                float round = AwayFrom(me.Pos, foe.Pos, V2.FromAngle(me.Aim)).Angle + 1.9f;
                to = BoltLanding(me, foe.Pos + V2.FromAngle(round) * (foe.Radius + BoltReboundOut));
                boltOff = true;
                rest = BoltRebound;
            }
            else if (foe != null)
            {
                rest = boltOff ? BoltRebound : BoltHop;
                boltStruck[foe.Id] = ++boltHops;
                boltOff = false;
            }
            else if (boltBuffered > 0f || Bot)
            {
                to = BoltLanding(me, aimAt);
                rest = BoltTravel + BoltLock;
                boltOff = false;
                if (to.DistanceTo(me.Pos) < BoltMinDash)
                    return true;
            }
            else
                return true;
            boltBuffered = 0f;
            BoltGo(me, to, rest);
            return true;
        }

        void BoltGo(Player me, V2 to, float rest)
        {
            if (to.DistanceTo(me.Pos) < 2f)
                to = me.Pos + V2.FromAngle(me.Aim) * 2f;  // (already on it: still a hit)
            if (IsHost)
                HostBoltDash(me, to);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.Bolt);
                w.Write(to);
                session.SendToHost(Proto.End(w));
                AddFx(FxKind.LivingBolt, me.Pos, BoltCyan, me.Id, BoltDashFx);  // your own streak at once (the host's copy is skipped: GameNet's Msg.Fx)
                Effects[Effects.Count - 1].Pos2 = to;
                Sounds.Add(Sfx.BoltDash);
            }
            boltFrom = me.Pos;
            boltTo = to;
            boltTravelT = 0f;
            boltLocalCd = rest;
            BoltTravelStep(me, 0f);
        }

        float boltTravelT = -1f;  // seconds into your own hop's travel (-1: not travelling)
        V2 boltFrom, boltTo;

        /// Your own game: the hop carries you along its path (after the move, so it wins over walking).
        void BoltTravelStep(Player me, float dt)
        {
            if (boltTravelT < 0f)
                return;
            if (!BoltOn(me))
            {
                boltTravelT = -1f;
                return;
            }
            boltTravelT += dt;
            me.Pos = V2.Lerp(boltFrom, boltTo, BoltHeadAt(boltTravelT));
            DashT = 0f;
            if (boltTravelT >= BoltTravel)
            {
                me.Pos = boltTo;
                boltTravelT = -1f;
            }
        }

        // --- Network: the player's Living Bolt fields (SyncPlayer) ---

        void SyncLivingBolt(NetSync s, Player p)
        {
            s.Float(ref p.BoltT);  // Living Bolt
            s.Float(ref p.BoltAge);
            s.Byte(ref p.BoltHits);
        }
    }
}
