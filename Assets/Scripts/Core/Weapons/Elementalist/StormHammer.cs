using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Storm Hammer (Elementalist Tank; Docs/StormHammerRework.md): a chain of four throws, and the hammer always comes back to the hand.
    ///   Fire plays the next throw (StormHammerMotion; the step in Player.Combo's low 3 bits, a count above them, as the Halberd). The next counts once the last has played
    ///   (Move.Len); HammerChainWindow after it without one, the chain starts over (TwinBlades.cs runs Combo's clock). The aim is read as the hammer leaves the hand.
    ///     Hurl: straight at the first enemy in the way: a bolt from the sky, and it's electrified (Electrify).
    ///     Crescent: a flat loop round in front that goes along with its thrower: each enemy once going out and once coming back.
    ///     Ricochet: HammerBounces enemies, each the nearest to the last one not struck yet; no more than HammerBounceMost times the same one.
    ///     Skyfall: up into the clouds, and down where the cursor was: a blast that throws up and stuns.
    ///   A hit is on whoever the hammer goes for (walls and guards checked as it leaves), so it lands as the hammer gets there. Raising the parry, a stun, going down or
    ///   another weapon takes back what hasn't left the hand and starts the chain over (ResetHammerThrows); a hammer in the air finishes.
    ///   Alt (Msg.WeaponDash, WeaponAlt.HammerSlam), the Charged Slam: three bolts charge the hammer, a leap, and a shockwave runs out from HammerSlamReach ahead;
    ///   then a bolt falls on everyone it crossed. HammerSlamCd s, checked by the host.
    ///   Extra projectiles: +15% damage, one more bounce and one more arc each. Piercing: Hurl and Ricochet go on through that many. Ricochet Rounds: that many more bounces,
    ///   Hurl's too. Barrage: a copy of the throw beside it, no body of its own. Homing and Magnum Rounds widen all of it (AreaMult).
    ///   Screens: FxKind.HammerThrow (a move begins: Radius = id * 10 + HammerMove, Dur = its length + HammerFxTail), HammerFly (a flight, Pos to Pos2: Radius = id * 10 +
    ///   HammerLeg, Dur = its time + HammerFlyTail), HammerHit (an enemy struck: Pos2 = (the enemy, id * 100 + the code), Radius the way it went) and HammerSlam (the Slam's and
    ///   Skyfall's blasts: HammerFell tells them apart). Game/StormHammerLook.cs, Game/StormFxLook.cs, Game/Views/Models/StormMoves.cs.
    public partial class Game
    {
        /// Its entry (ElementalistWeapons, Elementalist.cs): its numbers, its place in the lobby and its text.
        static WeaponDef StormHammerDef() => new WeaponDef
        {
            Damage = 46f, FireInterval = 0.74f, Speed = 460f, Life = 1.1f, BotRange = 260f,
            Id = WeaponId.StormHammer, Kit = Kit.Elementalist, Role = Role.Tank, Choice = 2, Sound = Sfx.HammerHurl,
            BotAlt = StormHammerBotAlt,
            Name = "Storm Hammer",
            Desc = "Primary Fire: A chain of four throws, and the hammer always comes back: Hurl smashes one enemy and arcs lightning to its neighbours, Crescent cuts out and back, Ricochet bounces between enemies, and Skyfall drops out of the clouds at your cursor, stunning.\n\nAlternative Fire: Charged Slam: three bolts charge the hammer, then a shockwave stuns everyone round you and a bolt falls on each of them (9 s cooldown).",
            ExtraDesc = "+15% hammer damage, 1 more bounce, and the electrified enemy arcs to 1 more enemy",
            AreaDesc = "every throw and the Charged Slam reach 25% farther, and so does the lightning",
        };

        /// Its upgrade card (ElementalistCards, Elementalist.cs).
        static UpgradeDef StormHammerCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.StormHammer }, MaxStacks = 2, Name = "Forked Thunder", Desc = "The Storm Hammer's lightning arcs to 1 more enemy, Ricochet bounces once more, and its arcs hit 40% harder",
            Apply = s => { s.ShockJumpBonus += 1; s.ShockArcMult += 0.4f; } };

        public const float HammerArcMult = 0.125f, ShockEvery = 0.5f;  // each arc's share of the hammer's damage; time between arcs
        public const float HammerGrow = 0.15f;                         // more hammer damage per extra projectile
        public const int ShockPulses = 3;                              // arcs per electrified enemy (the first as the hammer lands)

        public const float HammerChainWindow = 0.9f, HammerFxTail = 0.6f, HammerFlyTail = 0.3f;
        public const float HurlHalf = 22f, HurlSpeed = 1700f, HurlStun = 0.4f, HurlKnock = 34f;  // px either side of the aim; px a s
        public const float CrescentMult = 0.55f, CrescentHalf = 30f, CrescentKnock = 10f;
        public const float BounceMult = 0.5f, BounceReach = 260f, BounceEvery = 0.085f, BounceKnock = 12f, BounceCone = 0.45f;  // (rad: Ricochet's first may be this far off the aim)
        public const int HammerBounces = 5, HammerBounceMost = 3;
        public const float SkyfallMult = 2f, SkyfallRadius = 112f, SkyfallStun = 0.9f, SkyfallKnock = 26f, SkyfallUp = 46f, SkyfallNear = 90f, SkyfallFar = 380f;
        public const float HammerSlamWind = StormHammerMotion.SlamLand;             // click to impact
        public const float HammerSlamReach = 86f, HammerSlamRadius = 280f, HammerSlamSpeed = 1000f;  // how far ahead it lands, how far the wave runs, how fast
        public const float HammerSlamDmg = 1.75f, HammerSlamKnock = 74f, HammerSlamUp = 56f, HammerSlamStun = 1.3f, HammerSlamCd = 9f;  // x the weapon's damage; the shove at the middle
        public const float HammerBoltDmg = 1.25f, HammerBoltAt = 0.12f, HammerBoltEvery = 0.045f, HammerBoltMost = 0.6f;  // the bolts after it: the first, between two, all of them (s)
        public const int HammerSlamJumps = 1;                                         // arcs each of them gets
        public const float HammerBlastTime = 2.4f, HammerFallTime = 2f;               // FxKind.HammerSlam's Dur: the Slam's, Skyfall's
        public const int HammerHitBolt = 6, HammerHitMore = 20;                       // HammerHit's codes past the moves' own: a bolt after the Slam; + HammerHitMore: not the first it struck
        public static readonly Rgba HammerStormColor = new Rgba(0.49f, 0.75f, 1f);

        /// Skyfall's blast, not the Slam's.
        public static bool HammerFell(Effect fx) => fx.Dur < (HammerBlastTime + HammerFallTime) * 0.5f;

        struct HammerDue { public float At; public int Enemy; }

        /// A throw, from the press to the last thing its hammer does.
        class HammerRun
        {
            public int Owner, Extra, Hops, Last;       // Last: the enemy it was at last
            public StormHammerMotion.Move Move;
            public float T, Was, Rate, Off, Mult;      // T: s of the move; Off: a Barrage copy's turn off the aim
            public bool Copy, Left, Landed, Struck;
            public V2 At, Dir;
            public float HopAt;                        // it is done with those on its way
            public readonly List<HammerDue> Due = new List<HammerDue>();
            public readonly Dictionary<int, int> Hits = new Dictionary<int, int>();
        }

        class HammerSlamRun
        {
            public int Owner;
            public float T, Dmg, Bolt, Age, Radius;
            public bool Landed;
            public V2 At;
            public HashSet<int> Hit = new HashSet<int>();
            public readonly List<HammerDue> Bolts = new List<HammerDue>();
        }

        readonly List<HammerRun> hammerThrows = new List<HammerRun>();
        readonly List<HammerSlamRun> hammerSlams = new List<HammerSlamRun>();
        readonly Dictionary<int, float> hammerSlamCd = new Dictionary<int, float>();
        float hammerSlamLocalCd;

        /// s until your own slam is ready again.
        public float HammerSlamLeft => hammerSlamLocalCd;

        /// Host: Fire with the Storm Hammer (FireVolley): the chain's next throw begins; a Barrage copy throws the same one beside it.
        void QueueHammerThrow(Player p, float aim, int extra, float dmg)
        {
            bool copy = volleyShare < 1f;
            int step = TwinBladesMotion.StepOf(p.Combo);
            if (!copy || step == 0)
            {
                step = step >= 1 && step < 4 && p.ComboT > 0f ? step + 1 : 1;
                p.Combo = ((((p.Combo >> 3) + 1) & 31) << 3) | step;
            }
            var m = StormHammerMotion.Of(step);
            float rate = Math.Max(0.2f, FireRate(p));
            hammerThrows.Add(new HammerRun { Owner = p.Id, Extra = extra, Move = m, Rate = rate, Copy = copy, Off = copy ? MathX.WrapPi(aim - p.Aim) : 0f,
                Mult = p.Weapon.Damage * (1f + HammerGrow * extra) * dmg * HomingCost(p) });
            if (copy)
                return;
            p.FireCd = m.Len / rate;
            p.ComboT = p.FireCd + HammerChainWindow;
            BroadcastFx(FxKind.HammerThrow, p.Pos, p.Pos + V2.FromAngle(aim), HammerStormColor, p.Id * 10 + (int)m.Id, p.FireCd + HammerFxTail, Sfx.None);
        }

        void HammerFlies(HammerRun run, HammerLeg leg, V2 from, V2 to, float time, Sfx sound = Sfx.None) =>
            BroadcastFx(FxKind.HammerFly, from, to, HammerStormColor, run.Owner * 10 + (int)leg, time / run.Rate + HammerFlyTail, sound);

        /// Host, every tick: throws wind up, leave the hand, strike and come back.
        void TickHammerThrows(float dt)
        {
            for (int i = hammerThrows.Count - 1; i >= 0; i--)
            {
                var run = hammerThrows[i];
                run.Was = run.T;
                run.T += dt * run.Rate;
                Player p;
                if (!Players.TryGetValue(run.Owner, out p) || !run.Left && (p.Downed || p.StunT > 0f || p.Weapon.Id != WeaponId.StormHammer))
                {
                    hammerThrows.RemoveAt(i);
                    continue;
                }
                if (!run.Left)
                {
                    if (run.T < run.Move.Leave)
                        continue;
                    run.Left = true;
                    run.Was = run.Move.Leave;
                    run.Dir = V2.FromAngle(p.Aim + run.Off);
                    run.At = p.Pos + run.Dir * p.Def.BodyR;  // (as every shot: the aim line is drawn to match)
                    p.Run.ShotsFired++;
                    HammerLeaves(p, run);
                }
                bool over;
                switch (run.Move.Id)
                {
                    case HammerMove.Crescent: over = HammerLoops(p, run); break;
                    case HammerMove.Skyfall: over = HammerFalls(p, run); break;
                    default: over = HammerBounds(p, run); break;
                }
                if (over)
                    hammerThrows.RemoveAt(i);
            }
        }

        /// It leaves the hand: where it's going is settled.
        void HammerLeaves(Player p, HammerRun run)
        {
            float leave = run.Move.Leave;
            if (run.Move.Id == HammerMove.Crescent)
            {
                HammerFlies(run, HammerLeg.Loop, p.Pos, p.Pos + run.Dir * (StormHammerMotion.LoopFar * AreaMult(p)), run.Move.Catch - leave, Sfx.HammerHurl);
                return;
            }
            if (run.Move.Id == HammerMove.Skyfall)
            {
                V2 to = p.AimAt - p.Pos;
                float far = Math.Min(Math.Max(to.Length, SkyfallNear), SkyfallFar * p.Stats.ShotSpeedMult);
                V2 from = run.At;
                run.At = ClampToArena(p.Pos + run.Dir * far, 20f);
                HammerFlies(run, HammerLeg.Fall, from, run.At, StormHammerMotion.FallPull - leave, Sfx.HammerHurl);
                return;
            }
            bool bounces = run.Move.Id == HammerMove.Ricochet;
            float reach = p.Def.BodyR + p.Weapon.Speed * p.Weapon.Life * p.Stats.ShotSpeedMult;  // (WeaponRange)
            var line = new List<Enemy>();
            foreach (var e in FoesInBox(p.Pos, p.Pos + run.Dir * reach, HurlHalf * p.Stats.ShotSizeMult, p.Pos, p.Id))
                line.Add(e);
            if (line.Count == 0 && bounces)  // (it finds one a little off the aim)
            {
                Enemy near = null;
                foreach (var e in FoesInCone(p.Pos, run.Dir.Angle, BounceCone, reach, p.Pos, p.Id))
                    if (near == null || e.Pos.DistanceSq(p.Pos) < near.Pos.DistanceSq(p.Pos))
                        near = e;
                if (near != null)
                    line.Add(near);
            }
            V2 o = p.Pos;
            line.Sort((a, b) => a.Pos.DistanceSq(o).CompareTo(b.Pos.DistanceSq(o)));
            int most = 1 + p.Stats.Pierce;
            if (line.Count > most)
                line.RemoveRange(most, line.Count - most);
            V2 end = line.Count > 0 ? line[line.Count - 1].Pos : HammerReach(p, run.Dir, reach);
            float dist = Math.Max(1f, end.DistanceTo(run.At)), time = Math.Min(Math.Max(dist / HurlSpeed, 0.08f), 0.28f);
            foreach (var e in line)
                run.Due.Add(new HammerDue { At = leave + time * MathX.Clamp01(e.Pos.DistanceTo(run.At) / dist), Enemy = e.Id });
            run.Hops = line.Count == 0 ? 0 : p.Stats.Ricochet + (bounces ? HammerBounces - 1 + run.Extra + p.Stats.ShockJumpBonus : 0);
            run.HopAt = leave + time;
            HammerFlies(run, HammerLeg.Out, run.At, end, time, Sfx.HammerHurl);
            run.At = end;
        }

        /// How far it gets with nobody in the way: its reach, or a wall or the arena's edge before that.
        V2 HammerReach(Player p, V2 dir, float reach)
        {
            V2 at = p.Pos;
            for (float d = p.Def.BodyR; ; d += 12f)
            {
                V2 next = p.Pos + dir * Math.Min(d, reach);
                if (ClampToArena(next, 4f).DistanceTo(next) > 0.5f || WallCuts(p.Pos, next, 2f))
                    return at;
                at = next;
                if (d >= reach)
                    return at;
            }
        }

        /// Hurl and Ricochet in the air: whoever they get to is struck, then on to the next, and home.
        bool HammerBounds(Player p, HammerRun run)
        {
            bool hurl = run.Move.Id == HammerMove.Hurl;
            while (true)
            {
                while (run.Due.Count > 0 && run.Due[0].At <= run.T)
                {
                    int id = run.Due[0].Enemy;
                    run.Due.RemoveAt(0);
                    Enemy e;
                    if (!TryFoe(id, out e) || e.Hp <= 0f || !Targetable(e))
                        continue;
                    int n;
                    run.Hits.TryGetValue(id, out n);
                    run.Hits[id] = n + 1;
                    run.Last = id;
                    V2 way = AwayFrom(e.Pos, p.Pos, run.Dir);
                    if (run.Due.Count == 0)
                        run.At = e.Pos;
                    bool first = hurl && n == 0;
                    HammerStrikes(p, run, e, first ? run.Mult : run.Mult * BounceMult, first ? HammerMove.Hurl : HammerMove.Ricochet, way, first ? HurlKnock : BounceKnock, first ? 14f : 0f,
                        first ? HurlStun : 0f, first ? 3 + run.Extra : 0);
                }
                if (run.T < run.HopAt)
                    return false;
                var next = run.Hops > 0 && run.Last != 0 ? HammerNext(p, run) : null;
                if (next == null)
                {
                    HammerFlies(run, HammerLeg.Back, run.At, p.Pos, Math.Max(0.14f, run.Move.Catch - run.T));
                    return true;
                }
                // (however many there are, it's back in time)
                float every = Math.Min(BounceEvery, Math.Max(0.02f, (run.Move.Catch - 0.15f - run.HopAt) / run.Hops));
                run.Hops--;
                HammerFlies(run, HammerLeg.Hop, run.At, next.Pos, every);
                run.HopAt += every;
                run.Due.Add(new HammerDue { At = run.HopAt, Enemy = next.Id });
            }
        }

        /// Who a bounce goes to: the nearest in reach of those struck least; the one it is at only if there's nobody else.
        Enemy HammerNext(Player p, HammerRun run)
        {
            Enemy best = null;
            float score = float.MaxValue, reach = BounceReach * AreaMult(p);
            foreach (var e in FoesInCircle(run.At, reach, run.At, p.Id))
            {
                int n;
                run.Hits.TryGetValue(e.Id, out n);
                float s = n * 1000f + (e.Id == run.Last ? 5000f : 0f) + e.Pos.DistanceTo(run.At);
                if (n < HammerBounceMost && s < score)
                {
                    score = s;
                    best = e;
                }
            }
            return best;
        }

        /// The Crescent going round: everyone it crosses, once on its way out and once on its way back.
        bool HammerLoops(Player p, HammerRun run)
        {
            float a = run.Move.Leave, b = run.Move.Catch, far = AreaMult(p), half = CrescentHalf * far;
            V2 side = new V2(-run.Dir.Y, run.Dir.X);
            int n = Math.Max(1, (int)Math.Ceiling((Math.Min(run.T, b) - run.Was) / 0.02f));
            for (int i = 1; i <= n; i++)
            {
                float u0 = (run.Was + (Math.Min(run.T, b) - run.Was) * (i - 1) / n - a) / (b - a), u = (run.Was + (Math.Min(run.T, b) - run.Was) * i / n - a) / (b - a);
                V2 q0 = StormHammerMotion.Loop(u0) * far, q = StormHammerMotion.Loop(u) * far;
                V2 was = p.Pos + run.Dir * q0.X + side * q0.Y, at = p.Pos + run.Dir * q.X + side * q.Y, way = (at - was).Normalized();
                int key = u < 0.5f ? 0 : 1;
                foreach (var e in FoesInBox(was, at, half, p.Pos, p.Id))
                {
                    if (run.Hits.ContainsKey(e.Id * 2 + key) || WallCuts(p.Pos, e.Pos, e.Radius))
                        continue;
                    run.Hits[e.Id * 2 + key] = 1;
                    HammerStrikes(p, run, e, run.Mult * CrescentMult, HammerMove.Crescent, way, CrescentKnock, 0f, 0f, 0);
                }
            }
            return run.T >= b;
        }

        /// Skyfall: nothing, then all of it at once.
        bool HammerFalls(Player p, HammerRun run)
        {
            if (!run.Landed && run.T >= StormHammerMotion.FallLand)
            {
                run.Landed = true;
                float r = SkyfallRadius * AreaMult(p);
                BroadcastFx(FxKind.HammerSlam, run.At, p.Pos, HammerStormColor, r, HammerFallTime, Sfx.Shockwave);
                BroadcastSound(Sfx.HammerThunder);
                foreach (var e in FoesInCircle(run.At, r, run.At, p.Id))
                    HammerStrikes(p, run, e, run.Mult * SkyfallMult, HammerMove.Skyfall, AwayFrom(e.Pos, run.At, run.Dir), SkyfallKnock, SkyfallUp, SkyfallStun, 0);
            }
            if (run.T < StormHammerMotion.FallPull)
                return false;
            HammerFlies(run, HammerLeg.Pull, run.At, p.Pos, Math.Max(0.14f, run.Move.Catch - run.T));
            return true;
        }

        /// A throw strikes `e`: weapon mods ride it; `arcs`: it's electrified.
        void HammerStrikes(Player p, HammerRun run, Enemy e, float dmg, HammerMove by, V2 way, float knock, float up, float stun, int arcs)
        {
            bool first = !run.Struck;
            if (first)
                p.Run.ShotsHit++;
            run.Struck = true;
            Sfx sound = by == HammerMove.Hurl ? Sfx.HammerThunder : by == HammerMove.Skyfall ? Sfx.None : Sfx.SpellZap;
            HammerBlow(p, e, dmg, (int)by + (first ? 0 : HammerHitMore), way, knock, up, stun, arcs, sound);
        }

        void HammerBlow(Player p, Enemy e, float dmg, int code, V2 way, float knock, float up, float stun, int arcs, Sfx sound)
        {
            BroadcastFx(FxKind.HammerHit, e.Pos, new V2(e.Id, p.Id * 100 + code), HammerStormColor, way.Angle, 0.6f, sound);
            WeaponHurt(e, dmg, p.Id);
            string was = CreditTo("weapon");
            OnBulletHit(new Bullet { Pos = e.Pos, Vel = way, Owner = p.Id, Dmg = dmg, Kind = Defs.HammerShot, Shock = arcs }, e);
            dmgSrc = was;
            if (e.Hp <= 0f)
                return;
            PushFoe(e, way * knock);
            if (up > 0f)
                Launch(e, HbAir(up), true);
            if (stun > 0f && !e.Def.IsBoss)
                Stun(e, stun);
            Daze(e);
        }

        /// Raising the parry starts the chain over, and takes back a throw still in the hand. (A Slam on its way comes down all the same.)
        void ResetHammerThrows(Player p)
        {
            hammerThrows.RemoveAll(r => r.Owner == p.Id && !r.Left);
            p.Combo &= ~7;
            p.ComboT = 0f;
            p.FireCd = 0f;
            foreach (var s in hammerSlams)
                if (s.Owner == p.Id && !s.Landed)
                    p.FireCd = s.T + 0.4f;
        }

        /// Host: a player pressed the weapon-action key with the Storm Hammer, aiming at `aimAt`.
        void HostHammerSlam(Player p, V2 aimAt)
        {
            if (p.Weapon.Id != WeaponId.StormHammer || p.Downed || p.StunT > 0f || p.SwallowT > 0f || State == MatchState.GameOver)
                return;
            float cd;
            if (hammerSlamCd.TryGetValue(p.Id, out cd) && cd > 0f)
                return;
            hammerSlamCd[p.Id] = HammerSlamCd - 0.05f;  // (slack for a guest's trip, which keeps the real cooldown)
            var m = StormHammerMotion.Of(HammerMove.Slam);
            V2 toward = aimAt - p.Pos;
            if (toward.Length > 1f)
                p.Aim = toward.Angle;
            ResetHammerThrows(p);
            p.FireCd = m.Len;  // it takes over from the throw
            float dmg = p.Weapon.Damage * p.Stats.DmgMult * (1f + HammerGrow * ExtraShots(p));
            hammerSlams.Add(new HammerSlamRun { Owner = p.Id, T = HammerSlamWind, Dmg = dmg * HammerSlamDmg, Bolt = dmg * HammerBoltDmg, Radius = HammerSlamRadius * AreaMult(p) });
            BroadcastFx(FxKind.HammerThrow, p.Pos, p.Pos + V2.FromAngle(p.Aim), HammerStormColor, p.Id * 10 + (int)m.Id, m.Len + HammerFxTail, Sfx.HammerThunder);
        }

        /// Host, every tick: slams count down to the impact; the wave runs out and each enemy it reaches is hurt once; then a bolt on each.
        void TickHammerSlams(float dt)
        {
            foreach (var id in new List<int>(hammerSlamCd.Keys))
                hammerSlamCd[id] = Math.Max(0f, hammerSlamCd[id] - dt);
            for (int i = hammerSlams.Count - 1; i >= 0; i--)
            {
                var run = hammerSlams[i];
                Player p;
                if (!Players.TryGetValue(run.Owner, out p) || !run.Landed && (p.Downed || p.Weapon.Id != WeaponId.StormHammer))
                {
                    hammerSlams.RemoveAt(i);
                    continue;
                }
                if (!run.Landed)
                {
                    if ((run.T -= dt) > 0f)
                        continue;
                    run.Landed = true;
                    run.At = p.Pos + V2.FromAngle(p.Aim) * HammerSlamReach;
                    BroadcastFx(FxKind.HammerSlam, run.At, p.Pos, HammerStormColor, run.Radius, HammerBlastTime, Sfx.Shockwave);
                    p.Run.ShotsFired++;
                }
                run.Age += dt;
                float front = run.Age * HammerSlamSpeed;
                var snap = SnapFoes(p.Id);
                foreach (var e in snap)
                {
                    float d = e.Pos.DistanceTo(run.At) - e.Radius;
                    if (!Targetable(e) || run.Hit.Contains(e.Id) || d > run.Radius || d > front)
                        continue;
                    if (run.Hit.Count == 0)
                        p.Run.ShotsHit++;
                    run.Hit.Add(e.Id);
                    float fade = 1f - 0.4f * MathX.Clamp01(d / run.Radius);
                    HammerBlow(p, e, run.Dmg, (int)HammerMove.Slam + (run.Hit.Count == 1 ? 0 : HammerHitMore), AwayFrom(e.Pos, run.At, V2.FromAngle(p.Aim)), HammerSlamKnock * fade, HammerSlamUp * fade, HammerSlamStun, 0, Sfx.None);
                    run.Bolts.Add(new HammerDue { Enemy = e.Id });
                }
                Free(snap);
                for (int k = 0, n = run.Bolts.Count; k < n; k++)  // (an entry's At: 1 once it has fallen)
                {
                    var b = run.Bolts[k];
                    Enemy e;
                    if (b.At > 0f || run.Age < HammerBoltAt + k * Math.Min(HammerBoltEvery, HammerBoltMost / n))
                        continue;
                    b.At = 1f;
                    run.Bolts[k] = b;
                    if (TryFoe(b.Enemy, out e) && e.Hp > 0f)
                        HammerBlow(p, e, run.Bolt, HammerHitBolt + (k == 0 ? 0 : HammerHitMore), AwayFrom(e.Pos, run.At, V2.FromAngle(p.Aim)), 0f, 0f, 0f, HammerSlamJumps, k < 4 ? Sfx.HammerThunder : Sfx.None);
                }
                if (front > run.Radius + 60f && run.Bolts.TrueForAll(b => b.At > 0f))
                    hammerSlams.RemoveAt(i);
            }
        }

        /// Your own game: the slam key was pressed with the Storm Hammer (the host checks its own cooldown too).
        bool LocalHammerSlamReady(Player me, bool pressed, float dt)
        {
            hammerSlamLocalCd -= dt;
            if (!pressed || me.Weapon.Id != WeaponId.StormHammer || hammerSlamLocalCd > 0f || me.ParryActive)
                return false;
            hammerSlamLocalCd = HammerSlamCd;
            return true;
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): the slam on a group in front
        static bool StormHammerBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var e = v.ShootAt;
            return !late && g.Tap(g.EnemiesAhead(v.Me, 280f, 1.2f) >= 2 || e != null && e.Def.IsBoss && v.ShootD < 260f, HammerSlamCd);
        }

        /// An enemy the Storm Hammer electrified: it arcs lightning to the enemies round it a few times.
        class Shock
        {
            public int Enemy, Owner, Jumps, Pulses;
            public float T, Dmg, Reach;
        }

        readonly List<Shock> shocks = new List<Shock>();

        /// The Storm Hammer landed: `e` is electrified (hit again, it starts over).
        void Electrify(Enemy e, float hammerDmg, int jumps, int owner)
        {
            shocks.RemoveAll(s => s.Enemy == e.Id);
            Player p;
            float reach = ChainReach * (Players.TryGetValue(owner, out p) ? AreaMult(p) : 1f);  // Homing Rounds: the arcs reach further
            var sh = new Shock { Enemy = e.Id, Owner = owner, Jumps = jumps + (p != null ? p.Stats.ShockJumpBonus : 0), Pulses = ShockPulses,
                Dmg = hammerDmg * HammerArcMult * (p != null ? p.Stats.ShockArcMult : 1f), Reach = reach };  // (Stormcaller: one more, harder)
            shocks.Add(sh);
            ShockPulse(sh, e);
            sh.T = ShockEvery;
        }

        /// One arc: lightning from the electrified enemy to the nearest few round it.
        void ShockPulse(Shock sh, Enemy from)
        {
            sh.Pulses--;
            BroadcastFx(FxKind.Spark, from.Pos, Defs.BulletColor(Defs.HammerShot), from.Radius + 14f, 0.3f, Sfx.None);
            var near = new List<Enemy>();
            foreach (var e in AllFoes(by: sh.Owner))
                if (e != from && Targetable(e) && e.Pos.CloserThan(from.Pos, sh.Reach + e.Radius))
                    near.Add(e);
            WetArcs(from.Pos, from, sh.Dmg / HammerArcMult * 0.5f, sh.Owner);  // Tsunami.cs: a pulse counts as half a hammer hit (its own arcs are only an eighth)
            near.Sort((a, b) => a.Pos.DistanceSq(from.Pos).CompareTo(b.Pos.DistanceSq(from.Pos)));
            for (int i = 0; i < near.Count && i < sh.Jumps; i++)
            {
                HurtEnemy(near[i], sh.Dmg, sh.Owner);
                BroadcastFx(FxKind.Bolt, from.Pos, near[i].Pos, Defs.BulletColor(Defs.BoltShot), 0f, 0.15f, Sfx.None);
            }
        }

        /// Host, every tick: electrified enemies arc again every ShockEvery until they've arced ShockPulses times.
        void TickShocks(float dt)
        {
            for (int i = shocks.Count - 1; i >= 0; i--)
            {
                var sh = shocks[i];
                Enemy e;
                if (!TryFoe(sh.Enemy, out e) || e.Hp <= 0f || sh.Pulses <= 0)
                {
                    shocks.RemoveAt(i);
                    continue;
                }
                if ((sh.T -= dt) > 0f)
                    continue;
                ShockPulse(sh, e);
                sh.T = ShockEvery;
            }
        }
    }
}
