using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Arc Knuckles' Alt, Chain Fist (Docs/ArcKnuckles.md), on the weapon-action key: at any point in the combo, in the air too.
    ///   out     the right gauntlet flies off on its chain at the enemy nearest the cursor (KnuckleChainTarget). A punch it cuts off before
    ///           it landed is still the combo's next one
    ///   hit     hurts and charges it; lightning jumps on to those round it (KnuckleShocks). Then the chain winds in:
    ///             - an enemy comes to your fist, up in the air if you are
    ///             - a heavy one, a boss or one that never moves stays, and you fly to it, untouchable
    ///   then    for KnuckleHookTime the next click is the Haymaker: the enemy flies off through the others, hurting each. Heavies take
    ///           more damage instead
    /// If what it caught dies before you let go of it (by the fist, held, by the Haymaker or on its flight), half the cooldown comes off (KnuckleGrabKill).
    /// The combo goes on from where it was. Player.KnuckleMove says which part of it runs, KnuckleTarget on whom.
    public partial class Game
    {
        public const float KnuckleChainCd = 4f, KnuckleGrabRefund = 0.5f, KnuckleChainReach = 230f, KnuckleChainHalf = 1.05f;  // (half: rad either side of the way to the cursor)
        public const float KnuckleChainWind = 0.1f, KnuckleChainSpeed = 1300f, KnuckleReelTime = 0.18f, KnuckleHookTime = 1.6f, KnuckleHookStun = 0.9f, KnuckleHoldOut = 12f;
        public const float KnuckleChainMult = 1.2f, KnuckleShockMult = 0.4f, KnuckleShockR = 95f;
        public const int KnuckleShocks = 3;
        /// Pulled to a heavy one: how fast, the shortest and longest it takes, how near you stop, untouchable this much longer.
        public const float KnuckleDragSpeed = 900f, KnuckleDragMin = 0.08f, KnuckleDragMax = 0.5f, KnuckleDragStop = 8f, KnuckleDragGrace = 0.08f;
        public const float KnuckleHayLand = 0.08f, KnuckleHayDur = 0.45f, KnuckleHayMult = 2.2f, KnuckleHayHeavy = 1f, KnuckleHayR = 56f, KnuckleHayKnock = 60f;
        /// The thrown enemy: its flight, what it does to each it meets, and to itself on a wall.
        public const float KnuckleThrowSpeed = 640f, KnuckleThrowRange = 240f, KnuckleThrowMult = 1.1f, KnuckleThrowKnock = 40f, KnuckleThrowStun = 0.5f, KnuckleThrowWall = 0.6f;

        class ChainRun
        {
            public int Owner, Target;
            public float T, Fly;        // since this part began; when the fist gets there
            public bool Reeling, Thrown;
            public V2 From, Dir;        // where it was caught; the way it's thrown
            public float Flown;
            public readonly HashSet<int> Hit = new HashSet<int>();
        }
        readonly List<ChainRun> chainRuns = new List<ChainRun>();

        /// Host: a player's Chain Fist is flying out or reeling one in.
        bool ChainOut(Player p)
        {
            foreach (var r in chainRuns)
                if (r.Owner == p.Id && !r.Thrown)
                    return true;
            return false;
        }

        /// How far a player's Chain Fist reaches (Live Wire: farther).
        public static float KnuckleChainRange(Player p) => KnuckleChainReach * p.Stats.KnuckleChainMult;

        /// The enemy a Chain Fist goes for: in reach and in sight, on the cursor's side of you, the nearest to it; or null. Your own game
        /// asks too, to mark it.
        public Enemy KnuckleChainTarget(Player p, V2 cursor)
        {
            Enemy best = null;
            float bestD = float.MaxValue, way = (cursor - p.Pos).Length > 1f ? (cursor - p.Pos).Angle : p.Aim;
            foreach (var e in Enemies.Values)
            {
                if (!Targetable(e) || e.Pos.FartherThan(p.Pos, KnuckleChainRange(p) + e.Radius))
                    continue;
                float d = e.Pos.DistanceTo(cursor) - e.Radius;
                if (d >= bestD || Math.Abs(MathX.WrapPi((e.Pos - p.Pos).Angle - way)) > KnuckleChainHalf && e.Pos.FartherThan(p.Pos, e.Radius + p.Def.BodyR + 10f))
                    continue;
                if (LayoutOn && SegBlocked(ActiveLayout, p.Pos, e.Pos, 0f))
                    continue;
                bestD = d;
                best = e;
            }
            return best;
        }

        /// Host: the weapon-action key with the Arc Knuckles.
        void HostChainFist(Player p, V2 aimAt)
        {
            if (p.Weapon.Id != WeaponId.ArcKnuckles || p.KnuckleChainCd > 0f || p.Downed || p.StunT > 0f || p.ParryActive || p.SwallowT > 0f || State == MatchState.GameOver)
                return;
            p.KnuckleChainCd = KnuckleChainCd - 0.1f;  // (a guest's press may come a moment early)
            if (!p.KnuckleLanded && p.KnuckleMove == KnuckleMove.Counter)
            {
                p.KnuckleArmed = true;
                p.KnuckleArmedT = KnuckleArmTime;
            }
            else if (!p.KnuckleLanded && p.KnuckleMove >= KnuckleMove.Jab && p.KnuckleMove <= KnuckleMove.Hammer)
                p.KnuckleStep = (byte)(p.KnuckleMove - KnuckleMove.Jab);  // cut off before it landed: it's still to come
            KnuckleTakeBack(p, false);
            var e = KnuckleChainTarget(p, aimAt);
            float gap = e != null ? Math.Max(0f, e.Pos.DistanceTo(p.Pos) - e.Radius - p.Def.BodyR) : KnuckleChainRange(p);
            var run = new ChainRun { Owner = p.Id, Target = e != null ? e.Id : 0, Fly = KnuckleChainWind + gap / KnuckleChainSpeed };
            chainRuns.RemoveAll(r => r.Owner == p.Id && !r.Thrown);
            chainRuns.Add(run);
            p.KnuckleHooked = false;
            p.KnuckleGrab = 0;
            p.KnuckleTarget = run.Target;
            KnuckleMoved(p, KnuckleMove.ChainFist);
            p.FireCd = run.Fly + KnuckleReelTime;
            KnuckleStayUp(p, p.FireCd);
            BroadcastSound(Sfx.KnuckleRocket);
        }

        /// Host, every tick (from TickArcKnuckles).
        void TickChainRuns(float dt)
        {
            for (int i = chainRuns.Count - 1; i >= 0; i--)
            {
                var r = chainRuns[i];
                Player p;
                if (!Players.TryGetValue(r.Owner, out p) || State == MatchState.GameOver)
                {
                    chainRuns.RemoveAt(i);
                    continue;
                }
                Enemy e;
                if (!TryFoe(r.Target, out e) || e.Hp <= 0f)
                    e = null;
                r.T += dt;
                bool on = r.Thrown ? e != null && KnuckleThrown(p, e, r, dt) : r.Reeling ? KnuckleReels(p, e, r) : r.T < r.Fly || KnuckleChainHits(p, e, r);
                if (!on)
                {
                    chainRuns.Remove(r);
                    if (r.Thrown && p.KnuckleGrab == r.Target && e != null && e.Hp > 0f)
                        p.KnuckleGrab = 0;  // landed: it got away (one that died counts at the end of the tick: KnuckleGrabKill)
                }
            }
        }

        /// The fist gets there. False: it's over (nothing there, a shield, or you're the one who flies).
        bool KnuckleChainHits(Player p, Enemy e, ChainRun r)
        {
            bool shield = e != null && BlocksShot(e, p.Pos);
            float hit = p.Weapon.Damage * p.Stats.DmgMult;
            if (shield)
            {
                WearShield(e, hit * KnuckleChainMult);
                BroadcastFx(FxKind.Spark, e.Pos + (p.Pos - e.Pos).Normalized() * e.Radius, ArcBlue, 14f, 0.2f, Sfx.KnuckleImpact);
            }
            if (e != null && !shield)
            {
                p.KnuckleGrab = e.Id;
                KnuckleHitCue(p, KnuckleMove.ChainFist, 1, e.Pos);
                BroadcastSound(Sfx.KnuckleGrab);
                KnuckleShock(p, e, hit * KnuckleShockMult);
                Charge(e, p.Id);
                FangHurt(p, e, hit * KnuckleChainMult, p.Pos);  // (TwinBlades.cs: the hit through the on-hit pipeline)
            }
            if (e == null || shield || e.Hp <= 0f)
            {
                KnuckleMoved(p, KnuckleMove.Return);
                p.FireCd = 0.1f;
                return false;
            }
            r.T = 0f;
            r.From = e.Pos;
            if (StaysDown(e) || e.Stand != null)  // it stays, you go
            {
                KnuckleMoved(p, KnuckleMove.Drag);
                V2 dir = AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim));
                p.KnuckleDashTo = ClampToArena(e.Pos - dir * (e.Radius + p.Def.BodyR + KnuckleDragStop), p.Def.BodyR);
                p.KnuckleDashes++;
                float t = Math.Max(KnuckleDragMin, p.KnuckleDashTo.DistanceTo(p.Pos) / KnuckleDragSpeed);
                p.InvulnT = Math.Max(p.InvulnT, t + KnuckleDragGrace);
                p.FireCd = t;
                KnuckleHook(p, t);
                return false;
            }
            KnuckleMoved(p, KnuckleMove.Reel);
            p.FireCd = KnuckleReelTime;
            if (p.KnuckleAir)
                Launch(e, KnuckleReelTime + KnuckleHookTime * 0.5f, true);  // up to you (Launch.cs)
            r.Reeling = true;
            return true;
        }

        /// Host, an enemy died (KnightKit.OnKill): whoever's Chain Fist had hold of it, or had just thrown it, gets half the cooldown back.
        void KnuckleGrabKill(Enemy e)
        {
            foreach (var p in Players.Values)
                if (p.KnuckleGrab == e.Id && p.KnuckleGrab != 0)
                {
                    p.KnuckleGrab = 0;
                    p.KnuckleChainCd = Math.Max(0f, p.KnuckleChainCd - KnuckleChainCd * KnuckleGrabRefund);
                    p.KnuckleGrabKills++;
                }
        }

        /// Host: the enemy a player's Haymaker threw is still on its way.
        bool KnuckleThrowing(Player p)
        {
            foreach (var r in chainRuns)
                if (r.Owner == p.Id && r.Thrown)
                    return true;
            return false;
        }

        /// The chain's catch is at your fist, or you at it, in `after` s: the next click is the Haymaker.
        void KnuckleHook(Player p, float after)
        {
            p.KnuckleHooked = true;
            p.KnuckleHookT = after + KnuckleHookTime;
            KnuckleStayUp(p, after);
        }

        /// Lightning from the one the fist hit to the nearest few round it.
        void KnuckleShock(Player p, Enemy from, float dmg)
        {
            int n = 0;
            foreach (var o in FoesInCircle(from.Pos, KnuckleShockR, by: p.Id))
            {
                if (o == from || o.Hp <= 0f)
                    continue;
                BroadcastFx(FxKind.KnuckleArc, from.Pos, o.Pos, ArcBlue, o.Radius, 0.3f, Sfx.None);
                Charge(o, p.Id);
                FangHurt(p, o, dmg, from.Pos);
                if (++n >= KnuckleShocks)
                    break;
            }
        }

        /// The chain winds in: the enemy to just ahead of your fist, wherever you are by then. False: it's there.
        bool KnuckleReels(Player p, Enemy e, ChainRun r)
        {
            if (e == null)
                return false;
            float u = Math.Min(1f, r.T / KnuckleReelTime);
            V2 hold = p.Pos + V2.FromAngle(p.Aim) * (p.Def.BodyR + e.Radius + KnuckleHoldOut);
            e.KnockLeft = V2.Zero;
            KnuckleCarry(e, r.From + (hold - r.From) * (u * u * (3f - 2f * u)));  // (held against a wall, never through it)
            Stun(e, u < 1f ? 0.2f : KnuckleHookStun);
            if (u < 1f)
                return true;
            KnuckleHook(p, 0f);
            return false;
        }

        // --- The Haymaker -----------------------------------------------------------------------------------------------------

        void FireHaymaker(Player p, float aim, float dmg)
        {
            float pace = KnucklePace(p);
            Enemy e;
            if (TryFoe(p.KnuckleTarget, out e) && e.Pos.CloserThan(p.Pos, KnuckleAhead + KnuckleHayR + e.Radius) && e.Pos.FartherThan(p.Pos, 1f))
                aim = (e.Pos - p.Pos).Angle;
            p.KnuckleHooked = false;
            KnuckleMoved(p, KnuckleMove.Haymaker);
            p.FireCd = KnuckleHayDur / pace;
            KnuckleStayUp(p, p.FireCd);
            var s = KnuckleBlast(p, aim, KnuckleHayR, p.Weapon.Damage * dmg * KnuckleHayMult, KnuckleHayLand / pace, KnuckleMove.Haymaker);
            s.Knock = KnuckleHayKnock;
            s.Heavy = true;
            BroadcastSound(Sfx.KnuckleThrow);
        }

        /// The Haymaker hits what the chain caught (from KnuckleHitExtra).
        void KnuckleThrow(Player p, Enemy e, Swing s)
        {
            p.KnuckleTarget = 0;
            if (StaysDown(e) || e.Stand != null)
            {
                FangHurt(p, e, s.Dmg / KnuckleHayMult * KnuckleHayHeavy, p.Pos);
                if (e.Hp > 0f)
                    p.KnuckleGrab = 0;
            }
            else
            {
                Launch(e, KnuckleThrowRange / KnuckleThrowSpeed, true);  // (tumbling over their heads)
                chainRuns.Add(new ChainRun { Owner = p.Id, Target = e.Id, Thrown = true, Dir = V2.FromAngle(s.Aim) });
            }
        }

        /// It flies, bowling over what it meets, to the end of its range, a wall or something too heavy. False: it's landed.
        bool KnuckleThrown(Player p, Enemy e, ChainRun r, float dt)
        {
            float step = KnuckleThrowSpeed * dt, hit = p.Weapon.Damage * p.Stats.DmgMult;
            r.Flown += step;
            e.KnockLeft = V2.Zero;
            Stun(e, 0.3f);
            bool wall = KnuckleCarry(e, e.Pos + r.Dir * step), heavy = false;
            foreach (var o in FoesInCircle(e.Pos, e.Radius + 4f, by: p.Id))
            {
                if (o == e || o.Hp <= 0f || !r.Hit.Add(o.Id))
                    continue;
                KnuckleHitCue(p, KnuckleMove.Thrown, 1, o.Pos);
                Charge(o, p.Id);
                FangHurt(p, o, hit * KnuckleThrowMult, e.Pos);
                if (!o.Def.IsBoss)
                    Stun(o, KnuckleThrowStun);
                if (Heavy(o))
                    heavy = true;
                else
                    KnockEnemy(o, (AwayFrom(o.Pos, e.Pos, r.Dir) + r.Dir).Normalized() * KnuckleThrowKnock);
            }
            if (!wall && !heavy && r.Flown < KnuckleThrowRange)
                return true;
            if (wall || heavy)
            {
                KnuckleHitCue(p, KnuckleMove.Thrown, 1, e.Pos);
                FangHurt(p, e, hit * KnuckleThrowWall, e.Pos - r.Dir * 10f);
                Stun(e, KnuckleThrowStun);
            }
            return false;
        }

        /// Moves a held or thrown enemy toward `to` in short steps, each kept inside the arena and out of walls, pillars and crates,
        /// so a fast throw can't skip through a thin wall and end up on its far side or outside the map. True if something stopped it.
        public bool KnuckleCarry(Enemy e, V2 to)
        {
            const float Sub = 4f;
            V2 from = e.Pos, d = to - from;
            float len = d.Length;
            int n = Math.Max(1, (int)Math.Ceiling(len / Sub));
            float r = e.Radius * 0.8f;  // (the size enemies walk round walls at, EnemyAI.cs)
            V2 pos = from;
            for (int k = 1; k <= n; k++)
            {
                V2 want = pos + d / n;
                V2 kept = PushOutOfProps(ClampToArena(want, e.Radius), r);
                pos = kept;
                if (kept.FartherThan(want, 0.5f))
                {
                    e.Pos = pos;
                    return true;
                }
            }
            e.Pos = pos;
            return false;
        }

        // --- Your own game ------------------------------------------------------------------------------------------------------

        int knuckleDashesSeen = -1, knuckleKillsSeen = -1;
        float knuckleChainLocalCd, knuckleChainWant;
        public float ChainFistLocalCd => knuckleChainLocalCd;

        /// Every tick: the Chain Fist on the weapon-action key (a press a moment early is kept), and its chain pulling you to a heavy one.
        /// Returns true while the Arc Knuckles are out (nothing else uses the key then).
        bool LocalArcKnuckles(Player me, V2 aimAt, bool pressed, float dt)
        {
            knuckleChainLocalCd = Math.Max(0f, knuckleChainLocalCd - dt);
            knuckleChainWant = pressed ? KnuckleClickBuffer : Math.Max(0f, knuckleChainWant - dt);
            bool knuckles = me.Weapon.Id == WeaponId.ArcKnuckles;
            if (me.KnuckleGrabKills != knuckleKillsSeen)
            {
                if (knuckleKillsSeen >= 0)
                    knuckleChainLocalCd = Math.Max(0f, knuckleChainLocalCd - KnuckleChainCd * KnuckleGrabRefund);  // your catch died
                knuckleKillsSeen = me.KnuckleGrabKills;
            }
            if (!knuckles || knuckleDashesSeen < 0)
                knuckleDashesSeen = me.KnuckleDashes;  // (picking the weapon up never replays an old count)
            if (!knuckles || me.Downed || me.StunT > 0f)
            {
                knuckleDashesSeen = me.KnuckleDashes;
                knuckleChainWant = 0f;
                return knuckles;
            }
            if (me.KnuckleDashes != knuckleDashesSeen)
            {
                knuckleDashesSeen = me.KnuckleDashes;
                V2 d = me.KnuckleDashTo - me.Pos;  // where the host has you end
                float len = d.Length;
                if (len > 1f)
                {
                    int n = Math.Max(1, (int)Math.Ceiling(Math.Min(len / KnuckleDragSpeed, KnuckleDragMax) / dt));  // (whole ticks: it ends right at them, not in them)
                    dashSpeed = len / (n * dt);
                    DashDir = d / len;
                    DashT = (n - 0.5f) * dt;
                }
            }
            if (knuckleChainWant <= 0f || knuckleChainLocalCd > 0f || me.Parrying)
                return true;
            knuckleChainWant = 0f;
            knuckleChainLocalCd = KnuckleChainCd;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.ChainFist, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.ChainFist);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): Chain Fist at one out of its fists' reach, or into a crowd; not onto a heavy one while in trouble.
        static bool ArcKnucklesBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var e = v.ShootAt;
            return e != null && !v.Me.Parrying && g.Tap(g.ChainFistLocalCd <= 0f && v.ShootD < KnuckleChainRange(v.Me)
                && (v.ShootD > 80f || v.Near >= 2 || Heavy(e)) && !(Heavy(e) && g.BotDanger > 2f), 1f);
        }
    }
}
