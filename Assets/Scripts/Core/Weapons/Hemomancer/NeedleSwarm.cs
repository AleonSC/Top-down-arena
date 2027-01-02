using System;
using System.Collections.Generic;

namespace Arena
{
    /// The DPS Hemomancer's Needle Swarm (WeaponId.NeedleSwarm, the 1st weapon; Docs/NeedleSwarm.md, its rework picked from Docs/NeedleSwarmRework.md).
    /// A thick ring of blood needles circles you all the time (Player.NsCount, replicated); every screen flies the needles themselves
    /// (Game/Views/Models/SwarmMoves.cs).
    ///   The swarm: full and free when the weapon comes out. A missing needle is siphoned out of you at NsRate a second for NsCost of
    ///     your max health each (PayHealth), never while you're under NsFloor. An enemy shot coming in through the ring stops on a
    ///     needle and breaks it (NsBlocks, in Combat.cs ShieldsStop; red aimed shots go through). Going down loses the swarm.
    ///   Fire, held, is Murmuration: three needles in four fly out as one flock (Player.NsFlock, replicated) to your cursor, up to the weapon's Reach away,
    ///     and loop back and forth over it, a lap every FlockLap. Everything within FlockRadius of its way takes the weapon's Damage and a bleed
    ///     stack on each pass (the stack that fills its bleed bursts it, NeedleBleed). Let go and it comes home.
    ///   Alt is the Iron Maiden (Msg.WeaponDash, WeaponAlt.IronMaiden, MaidenCd): the whole swarm shuts as a cage round your cursor, every point inward. Who is
    ///     in it at MaidenGrip is held; at MaidenShut the needles go through them (MaidenDmg) and hold them up; at MaidenBack they go back
    ///     through (MaidenDmg again) and throw them out. Heavies and bosses take the damage but aren't moved or held. You can walk meanwhile; Fire waits.
    ///   Under NsThin of a full swarm both hit for less. Extra projectiles: +NsPerExtra needles in the swarm, hitting NsCutPerExtra harder.
    public partial class Game
    {
        /// Its entry (HemomancerWeapons, Hemomancer.cs): its numbers, its place in the lobby and its text.
        static WeaponDef NeedleSwarmDef() => new WeaponDef
        {
            Damage = 30f, FireInterval = Game.FlockLap / 2f, Reach = Game.FlockReach, BotRange = 260f,
            Id = WeaponId.NeedleSwarm, Kit = Kit.Hemomancer, Role = Role.Dps, Choice = 0, Sound = Sfx.SwarmFly,
            BotAlt = NeedleSwarmBotAlt,
            Range = (g, p, w, x) => w.Reach * p.Stats.ShotSpeedMult,
            Name = "Needle Swarm",
            Desc = "A swarm of blood needles circles you, blocking shots. Lost needles are siphoned from your health.\n\nPrimary Fire: Hold to send the swarm after your cursor as one flock that cuts everything on each pass.\n\nAlternative Fire: Iron Maiden: shut a cage of needles round a crowd, run them through, then tear the needles back out through them.",
            ExtraDesc = "+20 needles in the swarm, and it cuts 15% harder",
            AreaDesc = "the flock and the cage reach 25% wider",
        };

        /// Its upgrade card (HemomancerCards, Hemomancer.cs).
        static UpgradeDef NeedleSwarmCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.NeedleSwarm }, MaxStacks = 2, Name = "Hemophilia", Desc = "The Needle Swarm bursts an enemy one bleed stack sooner, 30% wider",
            Apply = s => { s.HemoHitCut += 1; s.HemoRadiusMult += 0.3f; } };

        public const int BleedBurstAt = 5;
        public const float BoltBleed = 0.3f, BleedBurstMult = 4f, BleedBurstRadius = 80f, BleedBurstSplash = 1f / 3f;  // a stack bleeds this share of the hit a second; the burst is this many hits' damage, and this share of it to everyone else in it

        public const int NsBase = 160, NsPerExtra = 20;
        public const float NsCutPerExtra = 0.15f, NsThin = 0.5f;
        public const float NsCost = 0.0014f, NsRate = 32f, NsFloor = HemoFloor;      // health per needle (of max), needles a second, no siphon below
        public const float NsOuter = 72f, NsBlockFull = 0.35f, NsBleedHit = 9f;      // the ring's edge; this much of a swarm round you blocks every shot; the bleed each cut adds
        public const float FlockShare = 0.75f, FlockReach = 420f, FlockRadius = 36f, FlockSpeed = 820f;  // what flies out; the cut either side of its way; how fast it follows the cursor
        public const float FlockLap = 0.7f, FlockLong = 84f, FlockWide = 38f, FlockTurn = 0.9f, FlockAgain = 0.3f, FlockWing = 0.28f, FlockBehind = 0.085f;  // s a lap; its loop's half length and width; rad the loop turns a lap; s before the same enemy is cut again; s it takes to get up to speed; s behind its head that it cuts, where the needles are thick
        public const float MaidenCd = 10f, MaidenReach = 420f, MaidenRadius = 104f, MaidenDmg = 80f;
        public const float MaidenGrip = 0.5f, MaidenShut = 1f, MaidenBack = 1.38f, MaidenTime = 2.5f, MaidenBusy = 1.75f;  // s after the press; the whole move; until Fire may go on
        const float MaidenDraw = 0.16f, MaidenClose = 0.5f, MaidenThrow = 46f, MaidenAir = 0.6f, MaidenStun = 0.9f;
        public const int NsFxBreak = 0, NsFxMaiden = 1, NsFxCut = 2, NsFxPierce = 3, NsFxShut = 4, NsFxBack = 5;  // FxKind.NeedleSwarm's Pos2.Y
        public static readonly Rgba NsBlood = new Rgba(0.84f, 0.05f, 0.14f);

        /// How many needles a full swarm holds.
        public int NsMax(Player p) => NsBase + NsPerExtra * ExtraShots(p);

        /// How hard its moves hit, for one that says `dmg`.
        float NsHit(Player p, float dmg) => dmg * p.Stats.DmgMult * (1f + NsCutPerExtra * ExtraShots(p)) * Math.Min(1f, p.NsCount / (NsMax(p) * NsThin));

        /// How many of its needles are round it now: most are away in the flock, all of them in the cage.
        static float NsHome(Player p) => p.MaidenT > 0f ? 0f : p.FlockT > 0f ? p.NsCount * (1f - FlockShare) : p.NsCount;

        public static float FlockRadiusOf(Player p) => FlockRadius * AreaMult(p);
        public static float MaidenRadiusOf(Player p) => MaidenRadius * AreaMult(p);

        /// Your cursor, as far out as the swarm goes.
        public static V2 NsGoal(Player p, V2 aimAt, float reach) => p.Pos + (aimAt - p.Pos).LimitLength(reach * p.Stats.ShotSpeedMult);

        /// Host, every tick the Needle Swarm is out and you're up: the siphon, the flock, the cage.
        void TickNeedleSwarm(Player p, float dt)
        {
            int max = NsMax(p);
            if (!p.NsReady)
            {
                p.NsReady = true;
                p.NsCount = max;  // a full swarm when the weapon comes out
            }
            NsSiphon(p, max, dt);
            p.MaidenCool = Math.Max(0f, p.MaidenCool - dt);
            if (p.MaidenT > 0f)
                TickMaiden(p, dt);
            TickFlock(p, p.Firing && p.NsCount > 0 && p.MaidenT <= 0f && !p.ParryActive && p.StunT <= 0f && State != MatchState.GameOver, dt);
        }

        void NsSiphon(Player p, int max, float dt)
        {
            if (p.NsCount >= max || p.Hp < p.MaxHp * NsFloor)
                p.NsAcc = 0f;
            else
            {
                p.NsAcc += NsRate * dt;
                while (p.NsAcc >= 1f && p.NsCount < max)
                {
                    p.NsAcc -= 1f;
                    p.NsPaid += PayHealth(p, p.MaxHp * NsCost, p.Weapon.Name);
                    p.NsCount++;
                }
            }
            if ((p.NsPaidT += dt) >= 0.6f)
            {
                if (p.NsPaid >= 0.5f)  // what the siphon cost lately, shown as a little spurt (FxKind.Bleed)
                    BroadcastFx(FxKind.Bleed, p.Pos, new V2(p.Id, 0f), new Rgba(0.85f, 0.12f, 0.2f), p.NsPaid, 0.55f, Sfx.None);
                p.NsPaid = p.NsPaidT = 0f;
            }
        }

        // --- Murmuration ------------------------------------------------------------------------------------------------

        /// Where on its loop the flock is, `t` s into it, seen from the loop's middle: a figure of eight that slowly turns.
        static V2 FlockLoop(float t, float way)
        {
            float a = MathX.Tau * t / FlockLap;
            V2 along = V2.FromAngle(way + FlockTurn * t / FlockLap);
            return along * (FlockLong * (float)Math.Sin(a)) + along.Orthogonal() * (FlockWide * (float)Math.Sin(2f * a));
        }

        void TickFlock(Player p, bool flies, float dt)
        {
            if (!flies)
            {
                p.FlockT = 0f;
                p.FlockWas.Clear();
                p.FlockCut.Clear();
                return;
            }
            V2 goal = NsGoal(p, p.AimAt, p.Weapon.Reach);
            if (p.FlockT <= 0f)
            {
                p.FlockMid = p.NsFlock = p.Pos;
                p.FlockWay = (goal - p.Pos).Length > 4f ? (goal - p.Pos).Angle : p.Aim;
                BroadcastSound(Sfx.SwarmFly);
                p.Run.ShotsFired++;
            }
            p.FlockWas.Enqueue(p.NsFlock);
            p.FlockT += dt;
            float wing = Math.Min(1f, p.FlockT / FlockWing);
            p.FlockMid += (goal - p.FlockMid).LimitLength(FlockSpeed * p.Stats.ShotSpeedMult * (0.25f + 0.75f * wing) * dt);
            p.NsFlock = p.FlockMid + FlockLoop(p.FlockT, p.FlockWay) * wing;
            V2 was = p.FlockWas.Peek();
            while (p.FlockWas.Count > 1 && p.FlockWas.Count * dt > FlockBehind)
                p.FlockWas.Dequeue();
            V2 at = p.FlockWas.Peek(), way = (at - was).Normalized();
            float dmg = NsHit(p, p.Weapon.Damage), r = FlockRadiusOf(p);
            bool cut = false;
            foreach (var e in AllFoes(by: p.Id))
            {
                float last;
                if (!Targetable(e) || NsOffPath(e.Pos, was, at) > r + e.Radius || p.FlockCut.TryGetValue(e.Id, out last) && p.FlockT - last < FlockAgain)
                    continue;
                p.FlockCut[e.Id] = p.FlockT;
                cut = true;
                NsCut(p, e, dmg, way, NsFxCut);
            }
            if (cut)
            {
                BroadcastSound(Sfx.SwarmCut);
                p.Run.ShotsHit++;
            }
        }

        static float NsOffPath(V2 q, V2 a, V2 b)
        {
            V2 d = b - a;
            float l = d.LengthSq;
            return q.DistanceTo(l < 1e-4f ? a : a + d * Math.Max(0f, Math.Min(1f, (q - a).Dot(d) / l)));
        }

        /// Needles through `e`, going `way`.
        void NsCut(Player p, Enemy e, float dmg, V2 way, int fx)
        {
            BroadcastFx(FxKind.NeedleSwarm, e.Pos, new V2(p.Id, fx), NsBlood, way.Angle, 0.36f, Sfx.None);
            WeaponHurt(e, dmg, p.Id);
            ModHit(e, p.Id, dmg, Defs.BloodShot, way);
            if (Targetable(e))
                NeedleBleed(p, e, NsHit(p, NsBleedHit));
        }

        // --- Iron Maiden --------------------------------------------------------------------------------------------------

        void HostMaiden(Player p, V2 aimAt)
        {
            if (AltBlocked(p, WeaponId.NeedleSwarm, 0f) || p.MaidenCool > 0f || p.MaidenT > 0f || p.NsCount <= 0 || p.SwallowT > 0f || p.ParryActive)
                return;
            p.MaidenCool = MaidenCd;
            p.MaidenT = 0.0001f;
            p.MaidenAt = NsGoal(p, aimAt, MaidenReach);
            p.Run.ShotsFired++;
            BroadcastFx(FxKind.NeedleSwarm, p.MaidenAt, new V2(p.Id, NsFxMaiden), NsBlood, MaidenRadiusOf(p), MaidenTime, Sfx.MaidenCage);
        }

        void TickMaiden(Player p, float dt)
        {
            float was = p.MaidenT, t = p.MaidenT += dt;
            if (was < MaidenGrip && t >= MaidenGrip)
                foreach (var e in MaidenHolds(p))
                    if (!StaysDown(e))  // shut in: they can't get out, and are drawn together
                    {
                        Stun(e, MaidenBack - MaidenGrip + 0.1f);
                        Shove(e, (p.MaidenAt - e.Pos) * MaidenDraw);
                    }
                    else
                        RockBack(e, AwayFrom(p.MaidenAt, e.Pos, V2.Zero) * RockMin);
            if (was < MaidenShut && t >= MaidenShut)
                MaidenThrough(p, false);
            if (was < MaidenBack && t >= MaidenBack)
                MaidenThrough(p, true);
            if (t >= MaidenBusy)
                p.MaidenT = 0f;
        }

        List<Enemy> MaidenHolds(Player p)
        {
            var held = new List<Enemy>();
            foreach (var e in FoesInCircle(p.MaidenAt, MaidenRadiusOf(p), by: p.Id))
                if (Targetable(e))
                    held.Add(e);
            return held;
        }

        /// The needles go through the cage: in, and (`back`) out again.
        void MaidenThrough(Player p, bool back)
        {
            BroadcastFx(FxKind.NeedleSwarm, p.MaidenAt, new V2(p.Id, back ? NsFxBack : NsFxShut), NsBlood, MaidenRadiusOf(p), 0.3f, back ? Sfx.MaidenBack : Sfx.MaidenShut);
            float dmg = NsHit(p, MaidenDmg);
            var held = MaidenHolds(p);
            foreach (var e in held)
            {
                V2 out_ = AwayFrom(e.Pos, p.MaidenAt, V2.FromAngle(e.Id * 2.4f));
                NsCut(p, e, dmg, back ? out_ : out_ * -1f, NsFxPierce);
                if (StaysDown(e) || e.Hp <= 0f)
                {
                    RockBack(e, out_ * (back ? MaidenThrow : -RockMin));
                    continue;
                }
                Launch(e, back ? MaidenAir : MaidenBack - MaidenShut + 0.05f, again: true);
                Stun(e, back ? MaidenStun : MaidenBack - MaidenShut + 0.1f);
                Shove(e, back ? out_ * MaidenThrow : (p.MaidenAt - e.Pos) * MaidenClose);
            }
            if (held.Count > 0 && !back)
                p.Run.ShotsHit++;
        }

        /// Your own game: Alt was pressed with the Needle Swarm (the host checks the rest).
        bool LocalMaiden(Player me, bool pressed, V2 aimAt)
        {
            if (me.Weapon.Id != WeaponId.NeedleSwarm)
                return false;
            if (!pressed || me.MaidenCool > 0f || me.NsCount <= 0 || me.Downed || me.StunT > 0f || me.Parrying)
                return true;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.IronMaiden, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.IronMaiden);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        // --- The ring ---------------------------------------------------------------------------------------------------------

        /// Combat.cs ShieldsStop: does an enemy shot coming in through p's ring stop on a needle? A thin ring lets some through.
        bool NsBlocks(Player p, Bullet b)
        {
            if (p.Weapon.Id != WeaponId.NeedleSwarm || NsHome(p) < 1f || !Enters(b, p, NsOuter))
                return false;
            float thick = NsHome(p) / (NsMax(p) * NsBlockFull);
            return thick >= 1f || sideRng.NextDouble() < thick;
        }

        /// The shot broke a needle where it struck.
        void NsBlockHit(Player p, Bullet b)
        {
            p.NsCount--;
            BroadcastFx(FxKind.NeedleSwarm, b.Pos, new V2(p.Id, NsFxBreak), Defs.BulletColor(b.Kind), b.Radius, 0.35f, Sfx.None);
        }

        /// Is there anything of a swarm to clear (ClearNeedleSwarm)?
        static bool NsAny(Player p) => p.NsCount != 0 || p.NsReady && p.Weapon.Id != WeaponId.NeedleSwarm || p.FlockT > 0f || p.MaidenT > 0f;

        /// Off when you go down or put it away: the swarm falls apart.
        void ClearNeedleSwarm(Player p)
        {
            p.NsCount = 0;
            p.NsAcc = p.NsPaid = p.NsPaidT = p.FlockT = p.MaidenT = 0f;
            p.FlockWas.Clear();
            p.FlockCut.Clear();
            if (p.Weapon.Id != WeaponId.NeedleSwarm)
                p.NsReady = false;  // (taken out again later, it comes back full)
        }

        // --- Network: the player's Needle Swarm fields (SyncPlayer) ---

        void SyncNeedleSwarm(NetSync s, Player p)
        {
            s.Short(ref p.NsCount);
            s.Float(ref p.MaidenCool);
            s.Float(ref p.FlockT);
            if (p.FlockT > 0f)
                s.Vec(ref p.NsFlock);
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): the cage round two enemies together, or something big, while the swarm is thick enough.
        static bool NeedleSwarmBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            var e = v.ShootAt;
            if (late || e == null || v.ShootD > MaidenReach || !g.Tap(me.MaidenCool <= 0f && me.NsCount > g.NsMax(me) * NsThin && (Heavy(e) || g.EnemiesNear(e.Pos, MaidenRadius) >= 2), 1f))
                return false;
            aimAt = e.Pos;
            return true;
        }

        /// The Needle Swarm's needles went through `e`: another bleed stack, and the one that fills its bleed
        /// (BleedBurstAt stacks, from any source) bursts it, hurting it, every enemy round it a third as much (a pack bursts on each other) and clearing the bleed.
        void NeedleBleed(Player p, Enemy e, float boltDmg)
        {
            ApplyBleed(e, boltDmg * BoltBleed, p.Id);  // KitWeapons.cs
            if (e.BleedStacks < BleedBurstAt - p.Stats.HemoHitCut)  // (Hemophilia: fewer)
                return;
            e.BleedStacks = e.BleedHits = 0;
            e.BleedT = e.BleedDps = 0f;
            float dmg = boltDmg * BleedBurstMult, r = BleedBurstRadius * AreaMult(p) * p.Stats.HemoRadiusMult;
            foreach (var o in FoesInCircle(e.Pos, r, by: p.Id))
                HurtEnemy(o, o == e ? dmg : dmg * BleedBurstSplash, p.Id);
            BroadcastFx(FxKind.Implode, e.Pos, new Rgba(0.85f, 0.1f, 0.18f), r, 0.35f, Sfx.Explode);
        }
    }

    public partial class Player
    {
        public int NsCount;                        // needles in the swarm (replicated)
        public bool NsReady;                       // host only: the swarm was filled when the weapon came out
        public float NsAcc, NsPaid, NsPaidT;       // host only: the siphon's part-needle, the health it cost lately and that spurt's clock
        public float FlockT;                       // Murmuration: how long the flock has been out, 0 home (replicated)
        public V2 NsFlock;                         // Murmuration: where its head is (replicated while it's out)
        public V2 FlockMid;                        // host only: the middle of its loop
        public readonly Queue<V2> FlockWas = new Queue<V2>();  // host only: where its head was lately
        public float FlockWay;                     // host only: the way the loop lay at first
        public readonly Dictionary<int, float> FlockCut = new Dictionary<int, float>();  // host only: when (FlockT) it last cut each enemy
        public float MaidenCool;                   // Iron Maiden: its cooldown (replicated)
        public float MaidenT;                      // host only: how far into it, 0 none
        public V2 MaidenAt;                        // host only: the middle of the cage
    }
}
