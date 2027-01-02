using System;

namespace Arena
{
    /// Rescue Hounds: the Healer Soldier's fourth ultimate (`AbilityId.RescueHounds`, key 3 of the lobby's Ultimate row), in Hazard Foam's
    /// place (Docs/RescueHounds.md).
    ///   - The call: a whistle, and RhPack (mastered RhPackMastered) armoured robot dogs (`MinionKind.RescueHound`) come running in from behind
    ///     you and hunt for RhTime s (mastered RhTimeMastered). Nothing hurts them. They go on if you go down.
    ///   - An enemy: each goes for one of its own, leaps on it (RhLeapDmg) and bites (RhBite every RhBiteEvery s). A regular enemy is pinned on its
    ///     back while a dog is on it: it can't move or shoot. One as big as a brute takes two dogs (`HoundsHold`). Bosses and what stands rooted are only bitten.
    ///   - A hurt teammate (under RhHurt of their health; you too): the nearest free dog runs over and gives two shots of RhHeal. One dog a player,
    ///     and a dog is ready to again after RhMendEvery s.
    ///   - A downed teammate: the nearest free dog takes them by the collar, drags them to whoever still stands and heaves them up (RhRaise of their health).
    ///   - The end (RhLeave s): they gather round you, howl, and race off. It comes early when the wave is over.
    /// Host: TickHounds (who helps whom) and TickHound (one dog). On the wire: Minion.Stacks what it does (Hound*), Wind for how long, LinkTo the enemy
    /// or player it does it to. A downed player's own game drags them too (LocalHaul). Look: Game/Views/Models/RescueHoundsLook.cs; test `rescuehounds`.
    public partial class Game
    {
        public const int RhPack = 6, RhPackMastered = 8;
        public const float RhTime = 12f, RhTimeMastered = 15f, RhLeave = 2.6f, RhHowlAt = 1.9f, RhOffAt = 0.85f;
        public const float RhSpeed = 560f, RhLeapTime = 0.3f, RhLeapDmg = 20f, RhBite = 11f, RhBiteEvery = 0.42f, RhReach = 720f;
        public const float RhHurt = 0.65f, RhHeal = 25f, RhMendTime = 1.25f, RhMendEvery = 4f, RhRaise = 0.5f, RhRaiseAt = 1.15f, RhHaulTime = 1.8f, RhCollar = 27f;
        /// What a dog does (Minion.Stacks).
        public const int HoundWaits = 0, HoundRuns = 1, HoundLeaps = 2, HoundBites = 3, HoundMends = 4, HoundHauls = 5, HoundHowls = 6, HoundLeaves = 7;
        public static readonly Rgba HoundGreen = new Rgba(0.3f, 1f, 0.6f);

        /// Its entry: key 3 of the Healer Soldier's Ultimate row. Upgrades.Abilities gathers it.
        internal static readonly AbilityDef[] HoundUltimates =
        {
            new AbilityDef
            {
                Id = AbilityId.RescueHounds, Kit = Kit.Soldier, Role = Role.Healer, Choice = AbilityDef.Ult, UltKey = 3,
                Name = "Rescue Hounds", Cooldown = 100f,
                Desc = "Whistle in six robot dogs for 12 s. They pin enemies down and bite them, heal hurt teammates and get downed ones back up.",
                Capstone = "Eight dogs come, and they stay 15 s.",
                Bot = b => b.AllyDown || b.Me.Hp < b.Me.MaxHp * 0.4f || b.HaveTarget && b.TargetD < 460f,
            },
        };

        /// Its minion (Kits.Minions).
        internal static MinionDef HoundMinion() => new MinionDef { Name = "Rescue Hound", Radius = 14f, Sides = 5, Color = HoundGreen, Move = MinionMove.Static, Speed = RhSpeed };

        static readonly float[] houndSide = { -46f, 42f, -96f, 100f, -12f, 70f, -70f, 16f };
        static readonly float[] houndSpot = { -0.52f, 0.52f, -1.57f, 2.62f, -2.62f, 1.57f, 3.14f, 0f };

        void CastRescueHounds(Player p, bool cap)
        {
            float time = (cap ? RhTimeMastered : RhTime) + RhLeave;
            V2 ahead = V2.FromAngle(p.Aim), side = ahead.Orthogonal();
            for (int i = 0; i < (cap ? RhPackMastered : RhPack); i++)
            {
                V2 at = ClampToArena(p.Pos - ahead * (430f + 14f * (i % 3)) + side * houndSide[i], 20f);
                var m = SpawnMinion(MinionKind.RescueHound, p, at, time);  // (cast: Power carries the mastery)
                m.Aim = p.Aim;
                m.Seat = i;
                m.HealRate = castPower;
                m.Launch = 0.5f + 0.07f * i;  // (the whistle first)
            }
            p.UltT = time;
            BroadcastSound(Sfx.HoundWhistle);
        }

        /// Whether a dog's weight can hold `e` at all: not a boss, great or small, nor what stands rooted.
        static bool HoundsCanHold(Enemy e) => !e.Def.IsBoss && !e.Def.Mini && e.Def.Speed > 0f;
        /// As big as a brute, or as heavy: one dog won't do.
        public static bool HoundsBig(Enemy e) => Heavy(e) || e.Def.Mini || e.Radius >= 19f;

        /// Whether `e` is pinned on its back: a dog on it, two if it's big. Every screen works it out. `way`: which way it was knocked over.
        public bool HoundsHold(Enemy e, out float way)
        {
            way = 0f;
            if (!HoundsCanHold(e))
                return false;
            int on = 0;
            foreach (var m in Minions.Values)
                if (m.Kind == MinionKind.RescueHound && m.Stacks == HoundBites && m.LinkTo == e.Id && on++ == 0)
                    way = m.Aim;
            return on >= (HoundsBig(e) ? 2 : 1);
        }

        int HoundsOn(int id, int act, Minion but = null)
        {
            int n = 0;
            foreach (var m in Minions.Values)
                if (m.Kind == MinionKind.RescueHound && m != but && m.GoalEnemy == id && (act < 0 ? m.Stacks <= HoundBites : m.Stacks == act))
                    n++;
            return n;
        }

        static void HoundTo(Minion m, int act, int link)
        {
            m.Stacks = act;
            m.Wind = 0f;
            m.LinkTo = link;
            m.BiteN = 0;
            m.From = m.Pos;
        }

        /// Host, each tick before the minions: who needs a dog gets the nearest free one.
        void TickHounds(float dt)
        {
            bool any = false;
            foreach (var m in Minions.Values)
                if (m.Kind == MinionKind.RescueHound)
                {
                    any = true;
                    m.Cd -= dt;
                }
            if (!any)
                return;
            foreach (var q in Players.Values)
            {
                bool down = q.Downed;
                if (!down && q.Hp >= Math.Min(q.MaxHp * RhHurt, q.HealCap - 5f))
                    continue;
                Minion best = null;
                float near = float.MaxValue;
                bool tended = false;
                foreach (var m in Minions.Values)
                {
                    if (m.Kind != MinionKind.RescueHound)
                        continue;
                    if (m.Stacks == (down ? HoundHauls : HoundMends) && m.LinkTo == q.Id)
                        tended = true;
                    if (m.Stacks != HoundRuns && m.Stacks != HoundBites || m.T <= RhLeave || !down && m.Cd > 0f)
                        continue;
                    float d = m.Pos.DistanceTo(q.Pos) + (m.Stacks == HoundBites ? 150f : 0f);  // (rather one with nothing between its teeth)
                    if (d < near)
                    {
                        near = d;
                        best = m;
                    }
                }
                if (tended || best == null)
                    continue;
                best.GoalEnemy = 0;
                HoundTo(best, down ? HoundHauls : HoundMends, q.Id);
                best.SentT = 0f;
                best.Sent = true;  // (on its way there)
            }
        }

        /// Runs at `at`, shouldering past the others; how far it still has to go.
        float HoundRun(Minion m, V2 at, float speed, float dt)
        {
            V2 off = at - m.Pos;
            float far = off.Length;
            V2 go = off.Normalized();
            foreach (var o in Minions.Values)
                if (o.Kind == MinionKind.RescueHound && o != m && o.Stacks != HoundWaits)
                {
                    V2 v = m.Pos - o.Pos;
                    if (v.Length < 34f && v.Length > 0.1f)
                        go += v.Normalized() * (0.9f * (1f - v.Length / 34f));
                }
            m.Vel += (go.Normalized() * (speed * MathX.Clamp01(far / 60f + 0.15f)) - m.Vel) * (1f - (float)Math.Exp(-9f * dt));
            m.Pos = ClampToArena(m.Pos + m.Vel * dt, 14f);
            if (m.Vel.Length > 30f)
                HoundFace(m, m.Vel.Angle, 14f, dt);
            return m.Pos.DistanceTo(at);
        }

        static void HoundFace(Minion m, float to, float rate, float dt) => m.Aim = MathX.WrapPi(m.Aim + MathX.WrapPi(to - m.Aim) * (1f - (float)Math.Exp(-rate * dt)));

        /// The enemy it goes for: near it and near you, one with no other dog on it first (a big one takes two; a boss any number).
        Enemy HoundPrey(Minion m, Player owner)
        {
            Enemy best = null;
            float least = float.MaxValue;
            foreach (var e in Enemies.Values)
            {
                if (!Targetable(e) || e.Pos.FartherThan(owner.Pos, RhReach))
                    continue;
                int on = HoundsOn(e.Id, -1, m);
                float cost = m.Pos.DistanceTo(e.Pos) + 0.5f * owner.Pos.DistanceTo(e.Pos)
                    + (e.Def.IsBoss || e.Def.Mini ? 90f * on : HoundsBig(e) ? (on == 1 ? -60f : 500f * on) : 700f * on);
                if (cost < least)
                {
                    least = cost;
                    best = e;
                }
            }
            return best;
        }

        /// Host, each tick for a dog (TickMinions, instead of its usual moves). Its time (T) is counted down there.
        void TickHound(Minion m, Player owner, float dt)
        {
            m.Wind += dt;
            if (!AbilitiesRun && m.T > RhLeave)
                m.T = RhLeave;
            if (m.Stacks == HoundWaits)
            {
                if (m.Wind >= m.Launch)
                    HoundTo(m, HoundRuns, 0);
                return;
            }
            Player pal = null;
            bool helps = (m.Stacks == HoundMends || m.Stacks == HoundHauls) && Players.TryGetValue(m.LinkTo, out pal);
            if (helps && m.T <= RhHowlAt + dt && m.Stacks == HoundHauls && AbilitiesRun)
                m.T += dt;  // (it won't leave them lying there)
            else if (m.T <= RhLeave && !helps || m.T <= RhHowlAt)
            {
                HoundEnds(m, owner, dt);
                return;
            }
            if (helps)
            {
                if (m.Stacks == HoundMends)
                    HoundMend(m, owner, pal, dt);
                else
                    HoundHaul(m, owner, pal, dt);
                return;
            }
            Enemy e = null;
            if (m.GoalEnemy != 0 && (!Enemies.TryGetValue(m.GoalEnemy, out e) || !Targetable(e)))
                e = null;
            if (e == null || m.Stacks == HoundRuns && m.Wind > 0.5f)  // (on the run it thinks again twice a second)
            {
                e = HoundPrey(m, owner);
                m.GoalEnemy = e != null ? e.Id : 0;
                if (m.Stacks != HoundRuns || m.Wind > 0.5f)
                    HoundTo(m, HoundRuns, m.GoalEnemy);
                m.LinkTo = m.GoalEnemy;
            }
            if (e == null)  // nothing to hunt: round you
            {
                V2 spot = owner.Pos + V2.FromAngle(houndSpot[m.Seat]) * 66f;
                if (m.Pos.DistanceTo(spot) > 18f)
                    HoundRun(m, spot, RhSpeed * 0.7f, dt);
                else
                    m.Vel = V2.Zero;
                return;
            }
            float dmg = owner.Stats.DmgMult * m.Power;
            bool big = HoundsBig(e) || !HoundsCanHold(e);
            switch (m.Stacks)
            {
                case HoundRuns:
                    if (HoundRun(m, e.Pos, RhSpeed, dt) < 84f + e.Radius)
                    {
                        HoundTo(m, HoundLeaps, e.Id);
                        m.Aim = (e.Pos - m.Pos).Angle;
                    }
                    break;
                case HoundLeaps:
                {
                    float u = MathX.Clamp01(m.Wind / RhLeapTime);
                    m.Aim = (e.Pos - m.From).Angle;
                    m.Pos = V2.Lerp(m.From, HoundSeat(m, e, big), u);
                    m.Vel = V2.FromAngle(m.Aim) * 340f;
                    if (u < 1f)
                        break;
                    HoundTo(m, HoundBites, e.Id);
                    if (HoundsCanHold(e))
                        e.Facing = MathX.WrapPi(m.Aim + MathX.Pi);  // (it goes over backwards)
                    BroadcastSound(Sfx.HoundPounce);
                    HurtEnemy(e, RhLeapDmg * dmg, m.Owner);
                    break;
                }
                case HoundBites:
                    m.Vel = V2.Zero;
                    m.Pos += (HoundSeat(m, e, big) - m.Pos) * (1f - (float)Math.Exp(-16f * dt));
                    if (HoundsHold(e, out _))
                    {
                        if (WindingUp(e))
                            CancelAttack(e);  // (what it was about to do is off: CounterHits.cs)
                        Stun(e, 0.15f);
                    }
                    if (m.Wind >= 0.06f + RhBiteEvery * m.BiteN)
                    {
                        if (m.BiteN++ % 2 == 0)
                            BroadcastSound(Sfx.HoundBite);
                        HurtEnemy(e, RhBite * dmg, m.Owner);
                    }
                    break;
            }
        }

        /// Where it stands on what it bites: on its chest; at the edge of one too big to knock over alone, two of them to its sides.
        V2 HoundSeat(Minion m, Enemy e, bool big)
        {
            V2 way = V2.FromAngle(m.Aim);
            if (!big)
                return e.Pos - way * 7f;
            if (HoundsCanHold(e))
                return e.Pos + way.Orthogonal() * ((m.Seat % 2 == 0 ? -0.6f : 0.6f) * e.Radius) - way * (e.Radius * 0.3f);
            return e.Pos - way * (e.Radius * 0.85f);
        }

        /// To their side, and two shots from the injector on its back.
        void HoundMend(Minion m, Player owner, Player q, float dt)
        {
            if (q.Downed || m.Sent && m.SentT > 3f)  // (down before it got there: somebody hauls them; or out of its reach)
            {
                m.Sent = false;
                HoundTo(m, HoundRuns, 0);
                return;
            }
            V2 from = (m.Pos - q.Pos).IsZero ? V2.FromAngle(m.Aim) : (m.Pos - q.Pos).Normalized(), at = q.Pos + from * 31f;
            if (m.Sent)
            {
                m.Wind = 0f;
                m.SentT += dt;
                if (HoundRun(m, at, RhSpeed * 1.15f, dt) > 26f)
                    return;
                m.Sent = false;
            }
            m.Vel = V2.Zero;
            m.Pos += (at - m.Pos) * (1f - (float)Math.Exp(-9f * dt));
            HoundFace(m, (q.Pos - m.Pos).Angle, 14f, dt);
            if (m.BiteN < 2 && m.Wind >= (m.BiteN == 0 ? 0.34f : 0.72f))
            {
                m.BiteN++;
                Heal(q, RhHeal * m.HealRate, owner);
                BroadcastSound(Sfx.HoundMend);
            }
            if (m.Wind >= RhMendTime)
            {
                m.Cd = RhMendEvery;
                HoundTo(m, HoundRuns, 0);
            }
        }

        /// By the collar, back toward whoever still stands, and up onto their feet.
        void HoundHaul(Minion m, Player owner, Player q, float dt)
        {
            if (!q.Downed && m.BiteN == 0)  // (somebody else got them up)
            {
                m.Sent = false;
                HoundTo(m, HoundRuns, 0);
                return;
            }
            if (m.Sent)
            {
                m.Wind = 0f;
                Player to = null;
                foreach (var o in Players.Values)
                    if (!o.Downed && (to == null || o == owner || to != owner && o.Pos.DistanceTo(q.Pos) < to.Pos.DistanceTo(q.Pos)))
                        to = o;
                V2 way = to != null && to.Pos.DistanceTo(q.Pos) > 1f ? (to.Pos - q.Pos).Normalized() : (m.Pos - q.Pos).Normalized();
                m.Goal = way;
                if (HoundRun(m, q.Pos + way * RhCollar, RhSpeed * 1.1f, dt) > 24f)
                    return;
                m.Sent = false;
            }
            m.Vel = V2.Zero;
            if (m.Wind < 0.32f)
                m.Pos += (q.Pos + m.Goal * RhCollar - m.Pos) * (1f - (float)Math.Exp(-14f * dt));  // (a firm hold, on the side it pulls to)
            V2 look = m.Goal * -1f;
            HoundFace(m, look.Angle, 16f, dt);
            if (m.Wind < RhRaiseAt)
            {
                if (m.Wind > 0.32f)
                {
                    m.Pos = ClampToArena(m.Pos - look * (62f * HoundTug(m.Wind) * dt), 14f);
                    HoundDrags(m, q);
                }
            }
            else if (m.BiteN == 0)
            {
                m.BiteN = 1;
                if (q.Downed)
                    RevivePlayer(q, Math.Min(1f, RhRaise * m.HealRate), owner);
                BroadcastSound(Sfx.HoundRaise);
            }
            if (m.Wind >= RhHaulTime)
                HoundTo(m, HoundRuns, 0);
        }

        /// How hard it pulls, `a` s after it took hold: in tugs.
        public static float HoundTug(float a)
        {
            float u = MathX.Clamp01((a - 0.32f) / 0.18f);
            return u * u * (3f - 2f * u) * (0.55f + 0.45f * (float)Math.Sin(a * 17f));
        }

        static void HoundDrags(Minion m, Player q)
        {
            V2 off = q.Pos - m.Pos;
            if (off.Length > RhCollar)
                q.Pos = m.Pos + off.Normalized() * RhCollar;
        }

        /// On a downed player's own game, which says where they are once they're up: a dog has them by the collar, so they go where it goes.
        void LocalHaul(Player me)
        {
            foreach (var m in Minions.Values)
                if (m.Kind == MinionKind.RescueHound && m.Stacks == HoundHauls && m.LinkTo == me.Id && m.Wind > 0.32f && m.Wind < RhRaiseAt && m.Pos.CloserThan(me.Pos, RhCollar + 60f))
                {
                    HoundDrags(m, me);
                    return;
                }
        }

        /// Round you, a howl together, and off.
        void HoundEnds(Minion m, Player owner, float dt)
        {
            m.Sent = false;
            m.GoalEnemy = 0;
            V2 spot = owner.Pos + V2.FromAngle(houndSpot[m.Seat]) * 66f;
            if (m.T > RhHowlAt)
            {
                if (m.Stacks != HoundRuns)
                    HoundTo(m, HoundRuns, 0);
                m.LinkTo = 0;
                if (HoundRun(m, spot, RhSpeed * 1.2f, dt) < 20f)
                    m.Vel = V2.Zero;
            }
            else if (m.T > RhOffAt)
            {
                if (m.Stacks != HoundHowls)
                {
                    HoundTo(m, HoundHowls, 0);
                    m.Wind = RhHowlAt - m.T;
                    if (m.Seat == 0)
                        BroadcastSound(Sfx.HoundHowl);
                }
                m.Vel = V2.Zero;
                if (m.Pos.CloserThan(spot, 90f))
                    m.Pos += (spot - m.Pos) * (1f - (float)Math.Exp(-6f * dt));
                HoundFace(m, (m.Pos - owner.Pos).Angle, 8f, dt);
            }
            else
            {
                if (m.Stacks != HoundLeaves)
                    HoundTo(m, HoundLeaves, 0);
                HoundRun(m, m.Pos + V2.FromAngle(m.Aim) * 400f, RhSpeed * 1.2f, dt);
            }
        }
    }
}
