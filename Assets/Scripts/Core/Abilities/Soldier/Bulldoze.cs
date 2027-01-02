using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Tank Soldier's Bulldoze (AbilityId.Bulldoze; "Three Downs", Docs/BulldozeRework.md): three short charges, a press each, each where you
    /// aim and each a new way: shoulder (1), clothesline (2), dropkick (3). `BullMoves` has their numbers. After the first and the second you
    /// have BullWindow s to press again (`BullPress`, `BullStep`: no cooldown or use spent); a press while you still charge goes off as it ends.
    ///
    /// Your machine moves you (`LocalBull`: a dash, cut short at a wall, and the gun is for hitting with, so no shooting meanwhile). The host hits
    /// whoever it runs into as it gets to them (`TickBull`), each once a charge; the dropkick also strikes the floor where it lands. You're
    /// invulnerable through each charge and a moment after. Everything seen goes by two effects: FxKind.BullCharge (a charge setting off) and
    /// FxKind.BullHit (somebody hit).
    public partial class Game
    {
        /// Its entry (SoldierAbilities, Soldier.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef BulldozeDef() => new AbilityDef
        {
            Id = AbilityId.Bulldoze, Kit = Kit.Soldier, Role = Role.Tank, Choice = 2,
            Name = "Bulldoze", Cooldown = 10f, Desc = "Charge through them with your shoulder. Press again for a clothesline, and again for a dropkick that shakes the floor.",
            Capstone = "Erases enemy bullets along each charge.",
        };

        /// Its upgrade card (SoldierCards, Soldier.cs).
        static UpgradeDef BulldozeCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Bulldoze, MaxStacks = 2, Name = "Juggernaut", Desc = "Bulldoze deals double damage", Apply = s => s.BulldozeMult += 1f };

        /// One of the charges: how long, how far, how wide past an enemy's edge, what it does, and where it throws them (px on ahead and aside).
        public sealed class BullMove
        {
            public float Time, Dist, Wide, Damage, Ahead, Aside, Safe;
            public Sfx Sound;
        }

        public static readonly BullMove[] BullMoves =
        {
            new BullMove { Time = 0.24f, Dist = 145f, Wide = 30f, Damage = 35f, Ahead = 42f, Aside = 54f, Safe = 0.2f, Sound = Sfx.BulldozeCharge },  // the shoulder
            new BullMove { Time = 0.26f, Dist = 145f, Wide = 46f, Damage = 45f, Ahead = 46f, Aside = 58f, Safe = 0.2f, Sound = Sfx.BullSwing },       // the gun swung right round
            new BullMove { Time = 0.4f, Dist = 160f, Wide = 34f, Damage = 70f, Ahead = 115f, Aside = 34f, Safe = 0.35f, Sound = Sfx.BullKick },       // both boots, and the floor
        };
        public const int BullDowns = 3;
        public const float BullWindow = 1.5f;     // s after a charge to press again
        public const float BullLandDamage = 35f, BullLandReach = 95f, BullLandShove = 66f;  // the dropkick's landing, on whoever the kick didn't hit
        public const float BullKickStun = 0.8f;
        public const float BullFxTime = 2f, BullHitFx = 0.6f;   // FxKind.BullCharge's life (longer than any charge and its window), FxKind.BullHit's
        const float BullSlack = 0.15f;            // the host waits this much longer for a press: it may come late
        const float BullEarly = 0.15f;            // ...and takes one this long before the charge it follows is over

        /// A charge under way, or the wait for the next press (host).
        sealed class BullRun
        {
            public int Step;             // 1-3: the one it's on, or just did
            public float T, Power;       // s since it set off; its damage over the move's own
            public V2 From, Dir;
            public float Len;
            public bool Over, Erases;    // the charge has ended; the mastery capstone
            public readonly HashSet<int> Hit = new HashSet<int>();
        }
        readonly Dictionary<int, BullRun> bullRuns = new Dictionary<int, BullRun>();

        // --- Your own machine ----------------------------------------------------------------------------------------------------

        int bullStep;           // the charge you last did (0: none to follow)
        float bullT;            // s since it set off
        bool bullNext;          // pressed while it was still going

        /// Charges in hand: how many are left of the three (0: none under way).
        public int BullLeft => bullStep > 0 ? BullDowns - bullStep : 0;

        void ResetBullLocal()
        {
            bullStep = 0; bullT = 0f; bullNext = false;
        }

        /// Each tick, before the keys: the wait running out. True: you're charging now.
        bool TickBullLocal(Player me, float dt)
        {
            if (bullStep == 0)
                return false;
            bullT += dt;
            float time = BullMoves[bullStep - 1].Time;
            if (me.Downed || bullT > time + BullWindow || bullStep == BullDowns && bullT >= time)
                ResetBullLocal();
            return bullStep > 0 && bullT < time;
        }

        /// This slot's Bulldoze waits for its next press: pressing it charges again and spends nothing. (Your own machine's answer.)
        public bool BullPress(Player me, int slot) => bullStep > 0 && bullStep < BullDowns && me.Slots[slot].Id == AbilityId.Bulldoze;

        /// The key, for a slot with a Bulldoze under way: one that comes too soon is kept till the charge is over.
        void LocalBullKey(Player me, int slot, ref bool pressed)
        {
            if (!BullPress(me, slot))
                return;
            bullNext |= pressed;
            pressed = bullNext && bullT >= BullMoves[bullStep - 1].Time;
            if (pressed)
                bullNext = false;
        }

        /// It goes: you dash, and the host hears where to.
        V2 LocalBull(Player me, int slot)
        {
            bullStep = BullPress(me, slot) ? bullStep + 1 : 1;
            bullT = 0f; bullNext = false;
            var m = BullMoves[bullStep - 1];
            DashDir = V2.FromAngle(me.Aim);
            V2 to = BullEnd(me.Pos, DashDir, m.Dist, me.Def.BodyR);
            DashT = m.Time;
            dashSpeed = to.DistanceTo(me.Pos) / m.Time;
            return to;
        }

        /// Where a charge of `dist` px ends: short of a wall it runs into.
        V2 BullEnd(V2 from, V2 dir, float dist, float r)
        {
            V2 at = from;
            for (float d = 10f; ; d += 10f)
            {
                V2 q = ClampToArena(from + dir * Math.Min(d, dist), r);
                if (LayoutOn && PushOutOfSolids(q, r).FartherThan(q, 5f))
                    return at;
                at = q;
                if (d >= dist)
                    return at;
            }
        }

        // --- Host ------------------------------------------------------------------------------------------------------------------

        /// Pressed again in time: the next charge (host). False: not that, so an ordinary cast.
        bool BullAgain(Player p, int slot, V2 target)
        {
            BullRun run;
            if (p.Slots[slot].Id != AbilityId.Bulldoze || !bullRuns.TryGetValue(p.Id, out run) || run.Step >= BullDowns)
                return false;
            if (!run.Over)
            {
                if (run.T < BullMoves[run.Step - 1].Time - BullEarly)
                    return true;  // (too soon: nothing happens)
                BullSweep(p, run, run.Len);
            }
            BullGo(p, run, run.Step + 1, target);
            return true;
        }

        /// The cast: the first charge. `power`: its mastery's.
        void CastBull(Player p, V2 target, float power, bool erases)
        {
            var run = bullRuns[p.Id] = new BullRun { Power = power, Erases = erases };
            BullGo(p, run, 1, target);
        }

        void BullGo(Player p, BullRun run, int step, V2 target)
        {
            var m = BullMoves[step - 1];
            V2 way = (target - p.Pos).LimitLength(m.Dist + 60f);  // (your screen is a little ahead of the host)
            run.Step = step; run.T = 0f; run.Over = false;
            run.From = p.Pos;
            run.Len = way.Length;
            run.Dir = run.Len > 1f ? way / run.Len : V2.FromAngle(p.Aim);
            run.Hit.Clear();
            p.InvulnT = Math.Max(p.InvulnT, m.Time + m.Safe);
            V2 to = run.From + run.Dir * run.Len;
            if (run.Erases)
                EraseAlong(run.From, to, 60f);
            BroadcastFx(FxKind.BullCharge, run.From, to, new Rgba(0.5f, 0.75f, 1f), p.Id * 10 + step, BullFxTime, m.Sound);
        }

        /// Each tick, for each player (host): the charge gets on, hitting as it goes; then the wait.
        void TickBull(Player p, float dt)
        {
            BullRun run;
            if (!bullRuns.TryGetValue(p.Id, out run))
                return;
            run.T += dt;
            float time = BullMoves[run.Step - 1].Time;
            if (p.Downed || run.Over && (run.Step >= BullDowns || run.T > time + BullWindow + BullSlack))
            {
                bullRuns.Remove(p.Id);
                return;
            }
            if (run.Over)
                return;
            BullSweep(p, run, run.Len * Math.Min(1f, run.T / time));
            if (run.T < time)
                return;
            run.Over = true;
            if (run.Step == BullDowns)
                BullLand(p, run);
        }

        /// Everyone the charge has reached by `far` px along it, each once.
        void BullSweep(Player p, BullRun run, float far)
        {
            var m = BullMoves[run.Step - 1];
            string was = CreditTo("shot");  // (an ability's damage: RunBreakdown.cs)
            foreach (var e in AllFoes(by: p.Id))
            {
                if (run.Hit.Contains(e.Id))
                    continue;
                V2 off = e.Pos - run.From;
                float along = Math.Max(0f, Math.Min(far, off.Dot(run.Dir)));
                if (e.Pos.FartherThan(run.From + run.Dir * along, e.Radius + m.Wide))
                    continue;
                V2 side = run.Dir.Orthogonal();
                if (off.Dot(side) < 0f)
                    side = side * -1f;
                BullHurt(p, run, e, m.Damage, run.Dir * m.Ahead + side * m.Aside);
            }
            dmgSrc = was;
        }

        void BullHurt(Player p, BullRun run, Enemy e, float dmg, V2 shove)
        {
            run.Hit.Add(e.Id);
            BroadcastFx(FxKind.BullHit, e.Pos - shove.Normalized() * (e.Radius * 0.5f), new V2(p.Id, run.Step), new Rgba(1f, 0.85f, 0.5f), shove.Angle, BullHitFx, Sfx.None);
            Daze(e);  // can't hit back for a split second (Daze.cs)
            PushFoe(e, shove);  // slides (Knock.cs)
            if (!Heavy(e) && run.Step == BullDowns)
                Stun(e, BullKickStun);
            HurtEnemy(e, dmg * run.Power * p.Stats.DmgMult * p.Stats.BulldozeMult, p.Id);
        }

        /// The dropkick comes down: the floor struck, and whoever is round it thrown out.
        void BullLand(Player p, BullRun run)
        {
            V2 at = run.From + run.Dir * run.Len;
            string was = CreditTo("shot");
            foreach (var e in AllFoes(by: p.Id))
                if (!run.Hit.Contains(e.Id) && e.Pos.CloserThan(at, BullLandReach + e.Radius))
                    BullHurt(p, run, e, BullLandDamage, AwayFrom(e.Pos, at, run.Dir) * BullLandShove);
            dmgSrc = was;
        }
    }
}
