using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Tank Knight's Halberd (Docs/HalberdRework.md): two stances, each a chain of four, and the switch between them is a move of its own.
    ///   Fire plays the next step of the stance you're in (Player.HbStance; the step in Player.Combo's low 3 bits, a count above them, as the Bulwark Barrier):
    ///     Reaper (0), for a crowd: Sweep, Return Sweep, Low Reap (trips them: up HalberdMotion's Up px, stunned) and the Reaping Wheel (two turns, the second throws them out).
    ///     Pike (1), for a row or a boss: Thrust, Second Thrust, Butt Stroke (up in the air, stunned) and Ground Rend (HbRendBlow: the blow stuns, and a crack
    ///     from RendFrom to RendTo px ahead erupts behind it, RendRipple a segment, hurting and throwing up everyone on it once).
    ///     The next step counts once the last has played (Move.Len); HbChainWindow after it without one, the chain starts over (TwinBlades.cs runs Combo's clock).
    ///     Raising the parry starts it over and takes back what hasn't landed (ResetHalberdChain).
    ///   Alt (one tap of the weapon-action key, Msg.WeaponDash WeaponAlt.HbStance) changes stance with a move, each every HbAltCd s:
    ///     Hook, into Pike: everyone the blade passes is hurt, held and hauled into one row ahead of you (HbPull; HalberdMotion.Row).
    ///     Whirl, into Reaper: a spin that bats everyone off you, those in front into a crowd (HbSpread; HalberdMotion.Crowd); it cuts small shots all round.
    ///     While that one cools down the stance changes without it. Heavies and bosses are hurt but not moved.
    ///   Every hit is timed from the move's own poses (HalberdMotion.Slices), so the blade is where the hit says it is.
    ///   Extra projectiles: +30 px reach (the weapon's Grow) and +10% damage on every move. Long Haft (Rare card): 15% more reach and the two sweeps wider.
    ///   Each move is one effect (FxKind.HalberdStep: Radius = id * 100 + the move, Dur = its length + HbFxTail), each enemy struck another (HalberdHit: Pos2 = (id,
    ///   code), Radius the way it went), each one hauled a HalberdHaul and each segment of the crack a HalberdRend: Game/HalberdLook.cs, Game/Views/Models/HalberdMoves.cs.
    public partial class Game
    {
        /// Its entry (KnightWeapons, Knight.cs): its numbers, its place in the lobby and its text.
        static WeaponDef HalberdDef() => new WeaponDef
        {
            Damage = 30f, FireInterval = 0.6f, Reach = 200f, Grow = 30f,
            Id = WeaponId.Halberd, Kit = Kit.Knight, Role = Role.Tank, Choice = 2, Melee = true,
            BotAlt = HalberdBotAlt,
            Name = "Halberd",
            Desc = "Primary Fire: A chain of four by stance. Reaper sweeps the crowd in front and all round you. Pike thrusts down a line and splits the ground.\n\nAlternative Fire: Change stance with a move. Hook hauls the crowd into a line, Whirl bats it back out.",
            ExtraDesc = "+30 px reach and +10% damage on every move",
        };

        /// Its upgrade card (KnightCards, Knight.cs).
        static UpgradeDef HalberdCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Halberd }, MaxStacks = 2, Name = "Long Haft", Desc = "The Halberd's blade reaches 15% farther and sweeps 20° wider",
            Apply = s => { s.HalberdReachMult += 0.15f; s.HalberdSweepBonus += 10f * MathX.Pi / 180f; } };

        public const float HbChainWindow = 0.9f, HbFxTail = 1f, HbAltCd = 6f, HbSwitchGap = 0.25f;
        public const float HbWhirlOut = 170f, HbFront = 50f * MathX.Pi / 180f;  // Whirl: how far out it leaves those it bats aside, and who counts as in front of you
        public const byte HbHitWheel = 11, HbHitRend = 12, HbHitMore = 20;  // HalberdHit's codes past the moves' own: the Wheel's second turn, the crack; + HbHitMore: not the first it struck
        public static readonly string[] HbStanceNames = { "Reaper", "Pike" };
        public static readonly Rgba HbGlow = new Rgba(0.56f, 0.94f, 0.78f), HbSpark = new Rgba(1f, 0.67f, 0.36f);

        public const float RendSeg = 18f, RendFrom = 60f, RendTo = 372f, RendHalfW = 22f, RendDmg = 44f, RendUp = 46f, RendStun = 0.8f;
        public const float RendDelay = 0.16f, RendRipple = 0.015f;  // after the blow, and a segment
        public const float RendBlowReach = 205f, RendBlowHalfW = 16f, RendBlowStun = 0.6f;
        public const float RendBurst = 0.5f, RendScar = 1.4f;  // the eruption's look after its delay, then the scar fading (HalberdLook.cs)

        enum HbDue : byte { Blow, Pull, Spread, Sound }

        class HbEvent
        {
            public int Owner;
            public float Wait, Mult, Far = 1f;  // Mult: the damage against the moves' own; Far: the reach against the base
            public HbDue Kind;
            public readonly List<int> Caught = new List<int>();  // Pull: who the blade got behind
            public int Used;                                     // Spread: the spots taken, a bit each
        }

        readonly List<HbEvent> hbEvents = new List<HbEvent>();
        float hbHookLocalCd, hbWhirlLocalCd, hbSwitchLocalCd;  // your own game: until Hook and Whirl are ready again, and the key switches again

        /// The Halberd's reach against its base (upgrades), and its moves' px by it.
        public float HalberdFar(Player p) => MeleeReach(p, (p.Weapon.Reach + p.Weapon.Grow * ExtraShots(p)) * p.Stats.HalberdReachMult) / HalberdMotion.BaseReach;

        /// A throw as long as one `up` px high lasts (Launch.cs).
        static float HbAir(float up) => up * 0.6f / LaunchHigh;

        /// Host: one press of Fire with the Halberd: the next step of the stance's chain.
        void FireHalberd(Player p, float aim, float dmg, int extra)
        {
            int last = TwinBladesMotion.StepOf(p.Combo);
            int step = last >= 1 && last < 4 && p.ComboT > 0f ? last + 1 : 1;
            p.Combo = ((((p.Combo >> 3) + 1) & 31) << 3) | step;
            var m = HalberdMotion.Of((p.HbStance == 1 ? (int)HbMove.Thrust : (int)HbMove.Sweep) + step - 1);
            float dur = HalberdPlay(p, m, aim, p.Weapon.Damage / 30f * dmg * (1f + 0.1f * extra), Math.Max(0.2f, FireRate(p)));
            p.FireCd = dur;
            p.ComboT = dur + HbChainWindow;
        }

        /// Host: a move starts: its effect, its hits on their way. Returns how long it lasts.
        float HalberdPlay(Player p, HalberdMotion.Move m, float aim, float mult, float rate)
        {
            float far = HalberdFar(p), dur = m.Len / rate;
            p.HbMove = (byte)m.Id;
            p.HbPlayed++;
            bool rend = m.Id == HbMove.GroundRend;
            BroadcastFx(FxKind.HalberdStep, p.Pos, p.Pos + V2.FromAngle(aim) * (HalberdMotion.BaseReach * far), HbGlow, p.Id * 100 + (int)m.Id, dur + HbFxTail, rend ? Sfx.None : m.Sound);
            bool first = true;
            for (int c = 0; c < m.Cuts.Length; c++)
            {
                var cut = m.Cuts[c];
                int group = ++sweepCount;
                foreach (var q in HalberdMotion.Slices(m, cut, m.Id <= HbMove.ReturnSweep ? p.Stats.HalberdSweepBonus : 0f))
                {
                    // (the Whirl's pole runs out as it goes round)
                    float reach = m.Id == HbMove.Whirl ? 0.9f * (196f - m.At('g', 0, q.T, 0f)) + 46f : cut.Reach;
                    var h = HalberdSwing(p, m, aim + q.Mid, reach * far, cut.Dmg * mult, q.T / rate);
                    h.HalfArc = q.Half;
                    h.Sweep = group;
                    h.Slice = !first;
                    h.Halberd = (byte)(m.Id == HbMove.ReapingWheel && c == 1 ? HbHitWheel : (int)m.Id);
                    HalberdBlow(h, cut.Push, cut.Up, cut.Stun);
                    if (m.Id == HbMove.Hook)
                        HalberdBlow(h, 0f, 0f, HalberdMotion.HookPullAt - q.T + HalberdMotion.HookPullTime + 0.5f);  // (held until it's hauled in, and a little after)
                    QueueSwing(h);
                    first = false;
                }
            }
            if (m.Strike != null)
            {
                var h = HalberdSwing(p, m, aim, m.Strike.Reach * far, m.Strike.Dmg * mult, m.Strike.At / rate);
                h.HalfWidth = m.Strike.Half;
                h.Thrust = true;
                HalberdBlow(h, m.Strike.Push, m.Strike.Up, m.Strike.Stun);
                QueueSwing(h);
            }
            if (rend)
            {
                hbEvents.Add(new HbEvent { Owner = p.Id, Kind = HbDue.Blow, Wait = HalberdMotion.RendBlowAt / rate, Mult = mult, Far = far });
                hbEvents.Add(new HbEvent { Owner = p.Id, Kind = HbDue.Sound, Wait = (HalberdMotion.RendBlowAt - 0.2f) / rate });  // (its thump is 0.2 s in)
            }
            else if (m.Id == HbMove.Hook)
                hbEvents.Add(new HbEvent { Owner = p.Id, Kind = HbDue.Pull, Wait = HalberdMotion.HookPullAt / rate, Far = far });
            else if (m.Id == HbMove.Whirl)
                hbEvents.Add(new HbEvent { Owner = p.Id, Kind = HbDue.Spread, Wait = dur, Far = far });
            return dur;
        }

        Swing HalberdSwing(Player p, HalberdMotion.Move m, float aim, float reach, float dmg, float delay)
        {
            return new Swing { Owner = p.Id, Aim = aim, Reach = reach, Dmg = dmg, Delay = delay, NoFx = true, Halberd = (byte)m.Id, LaunchAgain = true };
        }

        static void HalberdBlow(Swing h, float push, float up, float stun)
        {
            h.Knock = push;
            h.NoKnock = push <= 0f;
            h.Launch = up >= 10f ? HbAir(up) : 0f;
            h.Heavy = up >= 10f;
            h.Stun = stun;
            h.StarStun = stun > 0f;
        }

        HbEvent HbPending(Player p, HbDue kind) => hbEvents.Find(e => e.Owner == p.Id && e.Kind == kind);

        /// Host, from LandSwing: a move struck `hits`: a mark on the nearest few, and the switches' own work. True: the first it has struck.
        bool HalberdLands(Player p, Swing s, List<Enemy> hits)
        {
            bool first = s.Sweep == 0 || p.HbHitSweep != s.Sweep;
            p.HbHitSweep = s.Sweep;
            int id = s.Halberd == HbHitWheel ? (int)HbMove.ReapingWheel : s.Halberd == HbHitRend ? (int)HbMove.GroundRend : s.Halberd;
            var m = HalberdMotion.Of(id);
            float way = s.Aim;
            if (m.Cuts.Length > 0)
                way += MathX.Pi / 2f * Math.Sign(m.Bearing(m.Cuts[0].To) - m.Bearing(m.Cuts[0].From));
            else if (s.Halberd == HbHitRend)
                way += MathX.Pi / 2f;
            for (int i = 0; i < hits.Count && i < 6; i++)
                HalberdHitCue(p, hits[i], way, s.Halberd + (first && i == 0 ? 0 : HbHitMore));
            if (id == (int)HbMove.Hook)
            {
                var pull = HbPending(p, HbDue.Pull);
                if (pull != null)
                    foreach (var e in hits)
                        pull.Caught.Add(e.Id);
            }
            else if (id == (int)HbMove.Whirl)
                HbSpread(p, hits);
            return first;
        }

        void HalberdHitCue(Player p, Enemy e, float way, int code) =>
            BroadcastFx(FxKind.HalberdHit, e.Pos - V2.FromAngle(way) * (e.Radius * 0.4f), new V2(p.Id, code), HbSpark, way, 0.6f, Sfx.None);

        /// Slide `e` to `x` px ahead of `p` and `y` to its right, whatever push it was on.
        void HbMoveTo(Player p, Enemy e, float x, float y)
        {
            V2 dir = V2.FromAngle(p.Aim), to = ClampToArena(p.Pos + dir * x + new V2(-dir.Y, dir.X) * y, e.Radius);
            e.KnockLeft = V2.Zero;
            e.ImpactBy = 0;
            KnockEnemy(e, to - e.Pos);
        }

        /// Hook's pull: everyone caught, nearest first, into a row ahead of you (the row filled, its far end again).
        void HbPull(Player p, HbEvent h)
        {
            var got = new List<Enemy>();
            foreach (int id in h.Caught)
            {
                Enemy e;
                if (!TryFoe(id, out e) || e.Hp <= 0f)
                    continue;
                if (StaysDown(e))
                    RockBack(e, AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim)) * -RockHaul);
                else
                    got.Add(e);
            }
            got.Sort((a, b) => a.Pos.DistanceSq(p.Pos).CompareTo(b.Pos.DistanceSq(p.Pos)));
            for (int i = 0; i < got.Count; i++)
            {
                var e = got[i];
                V2 from = e.Pos, at = HalberdMotion.Row[i < HalberdMotion.Row.Length ? i : 2 + i % 4];
                HbMoveTo(p, e, at.X * h.Far, at.Y);
                Launch(e, HbAir(15f), e.Stand == null);
                BroadcastFx(FxKind.HalberdHaul, from, e.Pos + e.KnockLeft, HbSpark, p.Id, 0.5f, Sfx.None);
            }
            if (got.Count > 0)
                BroadcastSound(Sfx.HalberdDrag);
        }

        /// Whirl: those in front go to the nearest free spot of the crowd the Reaper wants, the rest straight out to the blade's edge.
        void HbSpread(Player p, List<Enemy> hits)
        {
            var w = HbPending(p, HbDue.Spread);
            if (w == null)
                return;
            V2 dir = V2.FromAngle(p.Aim), side = new V2(-dir.Y, dir.X);
            foreach (var e in hits)
            {
                if (StaysDown(e))
                {
                    RockBack(e, AwayFrom(e.Pos, p.Pos, dir) * RockHaul);
                    continue;
                }
                V2 rel = e.Pos - p.Pos;
                float x = Dot(rel, dir) / w.Far, y = Dot(rel, side) / w.Far;
                int best = -1;
                if (Math.Abs(MathX.WrapPi(rel.Angle - p.Aim)) < HbFront)
                {
                    float bd = float.MaxValue;
                    for (int i = 0; i < HalberdMotion.Crowd.Length; i++)
                    {
                        V2 q = HalberdMotion.Crowd[i];
                        float d = (q.X - x) * (q.X - x) + (q.Y - y) * (q.Y - y) - (y * q.Y > 0f ? 2000f : 0f);
                        if ((w.Used >> i & 1) == 0 && d < bd)
                        {
                            bd = d;
                            best = i;
                        }
                    }
                }
                if (best >= 0)
                {
                    w.Used |= 1 << best;
                    HbMoveTo(p, e, HalberdMotion.Crowd[best].X * w.Far, HalberdMotion.Crowd[best].Y * w.Far);
                    continue;
                }
                V2 away = AwayFrom(e.Pos, p.Pos, dir) * Math.Max(rel.Length, HbWhirlOut * w.Far);
                HbMoveTo(p, e, Dot(away, dir), Dot(away, side));
            }
        }

        /// Ground Rend's blow: everyone on the blade's line is stunned, and the crack runs out along your aim, erupting behind it.
        void HbRendBlow(Player p, HbEvent h)
        {
            V2 dir = V2.FromAngle(p.Aim);
            bool first = true;
            foreach (var e in AllFoes(by: p.Id))
            {
                V2 rel = e.Pos - p.Pos;
                float along = Dot(rel, dir);
                if (along < 0f || along > RendBlowReach * h.Far + e.Radius || Math.Abs(Dot(rel, dir.Orthogonal())) > RendBlowHalfW + e.Radius || BlocksShot(e, p.Pos))
                    continue;
                if (!e.Def.IsBoss)
                    Stun(e, RendBlowStun);
                Daze(e);
                HalberdHitCue(p, e, p.Aim, (int)HbMove.GroundRend + (first ? 0 : HbHitMore));
                first = false;
            }
            int group = ++sweepCount, n = (int)Math.Ceiling((RendTo - RendFrom) * h.Far / RendSeg);
            for (int i = 0; i < n; i++)
            {
                V2 a = ClampToArena(p.Pos + dir * (RendFrom + RendSeg * i), 0f), b = ClampToArena(p.Pos + dir * Math.Min(RendTo * h.Far, RendFrom + RendSeg * (i + 1)), 0f);
                float len = a.DistanceTo(b), delay = RendDelay + Math.Min(i * RendRipple, 0.7f);
                if (len < 0.5f)
                    continue;
                var s = new Swing { Owner = p.Id, Aim = p.Aim, Reach = len, Dmg = RendDmg * h.Mult, Delay = delay, FromSet = true, From = a, HalfWidth = RendHalfW, Thrust = true, NoCut = true, NoFx = true,
                    Sweep = group, Slice = true, Halberd = HbHitRend, LaunchAgain = true };
                HalberdBlow(s, 6f, RendUp, RendStun);
                QueueSwing(s);
                // Drawn from its age (HalberdLook.cs): Radius is the owner plus the segment's delay (under a second).
                BroadcastFx(FxKind.HalberdRend, a, b, HbSpark, p.Id + delay, delay + RendBurst + RendScar, i == 0 ? Sfx.HalberdRend : Sfx.None);
            }
        }

        /// What hasn't landed yet never does.
        void CancelHalberd(Player p)
        {
            pendingSwings.RemoveAll(s => s.Owner == p.Id && s.Halberd > 0 && !s.FromSet && s.Delay > 0f);  // (a crack already cut still erupts)
            hbEvents.RemoveAll(e => e.Owner == p.Id);
        }

        /// Raising the parry starts the chain over at its first step.
        void ResetHalberdChain(Player p)
        {
            p.Combo &= ~7;
            p.ComboT = 0f;
            p.FireCd = 0f;
            CancelHalberd(p);
        }

        /// Host: the weapon-action key with the Halberd: the other stance, by Hook or Whirl if it's ready.
        void HostHbSwitch(Player p)
        {
            if (p.Weapon.Id != WeaponId.Halberd || p.Downed || p.StunT > 0f || p.SwallowT > 0f || p.ParryActive || p.HbSwitchCd > 0f || State == MatchState.GameOver)
                return;
            ResetHalberdChain(p);
            p.TapQueued = false;
            p.HbStance ^= 1;
            bool hook = p.HbStance == 1, ready = (hook ? p.HbHookCd : p.HbWhirlCd) <= 0f;
            p.HbSwitchCd = HbSwitchGap - 0.05f;  // (slack for a guest's trip, which keeps the real cooldowns)
            if (!ready)
            {
                BroadcastFx(FxKind.Ring, p.Pos, HbSpark, 40f, 0.3f, Sfx.HalberdSweep);
                return;
            }
            if (hook) p.HbHookCd = HbAltCd - 0.05f;
            else p.HbWhirlCd = HbAltCd - 0.05f;
            string was = CreditTo("weapon");
            float dur = HalberdPlay(p, HalberdMotion.Of(hook ? HbMove.Hook : HbMove.Whirl), p.Aim, p.Weapon.Damage / 30f * p.Stats.DmgMult * (1f + 0.1f * ExtraShots(p)), 1f);
            dmgSrc = was;
            p.FireCd = dur;
            p.HbSwitchCd = dur - 0.05f;
        }

        /// Host, every tick: the switch's cooldowns, and what's due: the Rend's blow, the Hook's pull.
        void TickHalberd(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.HbSwitchCd = Math.Max(0f, p.HbSwitchCd - dt);
                p.HbHookCd = Math.Max(0f, p.HbHookCd - dt);
                p.HbWhirlCd = Math.Max(0f, p.HbWhirlCd - dt);
                if (p.Weapon.Id != WeaponId.Halberd)
                    p.HbStance = 0;
                if ((p.Weapon.Id != WeaponId.Halberd || p.Downed) && hbEvents.Count > 0)
                    hbEvents.RemoveAll(e => e.Owner == p.Id);
            }
            for (int i = hbEvents.Count - 1; i >= 0; i--)
            {
                var e = hbEvents[i];
                if ((e.Wait -= dt) > 0f)
                    continue;
                hbEvents.RemoveAt(i);
                Player p;
                if (!Players.TryGetValue(e.Owner, out p))
                    continue;
                if (e.Kind == HbDue.Blow)
                    HbRendBlow(p, e);
                else if (e.Kind == HbDue.Pull)
                    HbPull(p, e);
                else if (e.Kind == HbDue.Sound)
                    BroadcastSound(Sfx.HalberdChop);
            }
        }

        // --- Your own game ------------------------------------------------------------------------------------------

        int hbCountSeen = -1;
        float stepInWait = -1f, stepInTime, stepInFar;  // (the one weapon in your hands: the Quarterstaff's too)

        /// Your own game, every tick: the weapon-action key changes stance, and a step carries you in a little if you're standing still.
        /// True while the Halberd is out (nothing else uses the key then).
        bool LocalHalberd(Player me, V2 move, V2 aimAt, bool pressed, float dt)
        {
            hbSwitchLocalCd = Math.Max(0f, hbSwitchLocalCd - dt);
            hbHookLocalCd = Math.Max(0f, hbHookLocalCd - dt);
            hbWhirlLocalCd = Math.Max(0f, hbWhirlLocalCd - dt);
            if (me.Weapon.Id != WeaponId.Halberd)
            {
                hbCountSeen = -1;
                stepInWait = -1f;
                return false;
            }
            LocalHalberdStep(me, move, dt);
            if (!pressed || hbSwitchLocalCd > 0f || me.Downed || me.StunT > 0f || me.Parrying)
                return true;
            bool hook = me.HbStance == 0, ready = (hook ? hbHookLocalCd : hbWhirlLocalCd) <= 0f;
            hbSwitchLocalCd = ready ? HalberdMotion.Of(hook ? HbMove.Hook : HbMove.Whirl).Len : HbSwitchGap;
            if (ready && hook) hbHookLocalCd = HbAltCd;
            else if (ready) hbWhirlLocalCd = HbAltCd;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.HbStance, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.HbStance);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// A step in, `at` s from now: `far` px over `time` s.
        void StepIn(float at, float time, float far)
        {
            stepInWait = at;
            stepInTime = time;
            stepInFar = far;
        }

        /// Takes you in when it's due. Not while you walk.
        void TickStepIn(Player me, V2 move, float dt)
        {
            if (stepInWait >= 0f && (stepInWait -= dt) < 0f && move.IsZero)
                StepAhead(me, stepInFar, stepInTime);
        }

        /// The host counts the steps (Combo): a change in the count is a new one.
        void LocalHalberdStep(Player me, V2 move, float dt)
        {
            TickStepIn(me, move, dt);
            int count = me.Combo >> 3, step = TwinBladesMotion.StepOf(me.Combo);
            bool news = hbCountSeen >= 0 && count != hbCountSeen && step >= 1 && step <= 4;
            hbCountSeen = count;
            if (!news)
                return;
            var m = HalberdMotion.Of((me.HbStance == 1 ? (int)HbMove.Thrust : (int)HbMove.Sweep) + step - 1);
            StepIn(m.StepAt, m.StepTime, m.StepIn);
        }

        /// Your own game: a step ahead of `len` px over `time` s, only as far as the first enemy in the way.
        void StepAhead(Player me, float len, float time)
        {
            if (me.Downed || me.StunT > 0f || DashT > 0f || me.Parrying)
                return;
            V2 dir = V2.FromAngle(me.Aim);
            float fwd = len;
            foreach (var e in Enemies.Values)
            {
                V2 d = e.Pos - me.Pos;
                float along = Dot(d, dir), off = Math.Abs(Dot(d, dir.Orthogonal()));
                if (e.Hp > 0f && along > 0f && off < e.Radius + me.Def.BodyR)
                    fwd = Math.Min(fwd, along - e.Radius - me.Def.BodyR - 4f);
            }
            if (fwd < 2f)
                return;
            DashDir = dir;
            dashSpeed = len / time;
            DashT = ClampToArena(me.Pos + dir * fwd, me.Def.BodyR).DistanceTo(me.Pos) / dashSpeed;
        }

        /// Your own game: until the switch's next move (Hook or Whirl) is ready, s.
        public float HbAltLocalCd(Player me) => me.HbStance == 0 ? hbHookLocalCd : hbWhirlLocalCd;

        // --- Network: the player's Halberd fields (SyncPlayer) ---

        void SyncHalberd(NetSync s, Player p)
        {
            s.Byte(ref p.HbStance);  // the Halberd's stance
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): Hook a few in front into a row, Whirl out of a press; with one thing to hit it stays a Pike.
        static bool HalberdBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            if (late || v.ShootAt == null || g.hbSwitchLocalCd > 0f)
                return false;
            int round = g.EnemiesNear(v.Me.Pos, 200f);
            bool ready = g.HbAltLocalCd(v.Me) <= 0f;
            return g.Tap(v.Me.HbStance == 0 ? round <= 1 || ready && g.EnemiesAhead(v.Me, 230f, 1f) >= 2 : round >= 3 && ready, 1.2f);
        }
    }
}
