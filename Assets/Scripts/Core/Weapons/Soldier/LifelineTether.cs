using System;

namespace Arena
{
    /// Live Wire: the Lifeline Tether's rework (Docs/CallingWeaponsRework.md, `tether-a`). It works by itself, off your shoulder.
    ///   - The cable runs to the most hurt ally in reach and heals them; with nobody hurt, it stays on whoever it's on, or the nearest (and heals you a little).
    ///   - Every enemy it touches is shocked (WireDmg, stunned for a moment), again after WireAgain s: run round them with your ally.
    ///   - With its ally at full health and enemies near the line, it swings as a jump rope: RopeTurns turns, each one's low point hurting and tripping everyone within RopeWide px of the line.
    ///     Then it rests RopeRest s.
    ///   - Second Chance (capstone): a downed ally first, up again after ChanceTime s on the line.
    /// Its look: Game/Views/Models/WireMoves.cs.
    public partial class Game
    {
        /// Its cards (SoldierCallingCards, SoldierCallings.cs): the Calling, its two cards, the capstone.
        static UpgradeDef[] LifelineTetherCards() => new[]
        {
            Call(Role.Healer, CallingId.LifelineTether, "Call the Lifeline Tether", "Calling: a live cable from your shoulder for the rest of the run: it heals the most hurt ally near you and shocks enemies it touches; with your ally at full health it swings like a jump rope and trips them"),
            CallCard(Role.Healer, CallingId.LifelineTether, "Strong Link", "The Lifeline Tether heals and shocks 40% more", s => s.TetherHealMult += 0.4f),
            CallCard(Role.Healer, CallingId.LifelineTether, "Long Line", "The Lifeline Tether reaches 120 px further", s => s.TetherReach += 120f),
            Capstone(Role.Healer, CallingId.LifelineTether, "Second Chance", "The tether reaches for a downed ally first and stands them up after 3 s, at 30% health; once every 30 s", s => s.SecondChance = true),
        };

        public const float LtHeal = 6f, LtReach = 320f, LtSelfShare = 0.5f, ChanceTime = 3f, ChanceEvery = 30f, ChanceHealth = 0.3f;

        public const float WireDmg = 10f, WireStun = 0.35f, WireAgain = 0.9f, WireThick = 8f;
        public const float RopeDmg = 18f, RopeTurn = 0.44f, RopeWide = 54f, RopeRest = 3f, RopeAir = 0.3f, RopeShove = 14f;
        public const int RopeTurns = 3;

        public static float TetherReachOf(Player p) => LtReach + p.Stats.TetherReach;

        void TickTether(Player p, float dt)
        {
            float reach = TetherReachOf(p);
            Player to = null;
            if (p.Stats.SecondChance && p.CallingT <= 0f)
                foreach (var q in Players.Values)
                    if (q != p && q.Downed && q.Pos.CloserThan(p.Pos, reach) && (to == null || q.Pos.DistanceTo(p.Pos) < to.Pos.DistanceTo(p.Pos)))
                        to = q;
            bool down = to != null;
            if (down)
            {
                if (p.TetherTo != (byte)to.Id)
                    p.ChanceT = 0f;
                if ((p.ChanceT += dt) >= ChanceTime)
                {
                    RevivePlayer(to, ChanceHealth, p);
                    p.CallingT = ChanceEvery;
                    p.ChanceT = 0f;
                    BroadcastFx(FxKind.Ring, to.Pos, new Rgba(0.4f, 1f, 0.6f), 60f, 0.5f, Sfx.Revive);
                }
            }
            else
            {
                p.ChanceT = 0f;
                float heal = LtHeal * p.Stats.TetherHealMult * dt;
                foreach (var q in Players.Values)
                    if (q != p && !q.Downed && q.Hp < q.MaxHp && q.Pos.CloserThan(p.Pos, reach) && MoreHurt(q, to))
                        to = q;
                if (to != null)
                    Heal(to, heal, p, "Lifeline Tether");
                else
                {
                    foreach (var q in Players.Values)  // (nobody hurt: it stays where it is)
                        if (q != p && !q.Downed && q.Pos.CloserThan(p.Pos, reach) && (to == null || q.Id == p.TetherTo || to.Id != p.TetherTo && q.Pos.DistanceTo(p.Pos) < to.Pos.DistanceTo(p.Pos)))
                            to = q;
                    if (p.Hp < p.MaxHp)
                        Heal(p, heal * LtSelfShare, p, "Lifeline Tether");
                }
            }
            p.RopeCd = Math.Max(0f, p.RopeCd - dt);
            if (to == null)
            {
                p.TetherTo = 0;
                p.RopeT = 0f;
                return;
            }
            p.TetherTo = (byte)to.Id;
            p.MountAim = (to.Pos - p.Pos).Angle;
            string src = CreditTo("weapon");
            if (p.RopeT > 0f)
                TickRope(p, to, dt);
            else if (!down && to.Hp >= to.MaxHp && p.RopeCd <= 0f && RopeMeets(p, to))
            {
                p.RopeT = 0.001f;
                CallFx(p, CallRope, p.Pos, to.Id, Sfx.RopeSwing);
            }
            else
                WireShocks(p, to);
            dmgSrc = src;
        }

        /// How far `e` is from the line between them, px (from its edge); `across`: the way off the line to it.
        static float WireFar(Player p, Player q, Enemy e, out V2 across)
        {
            V2 line = q.Pos - p.Pos;
            float long2 = Math.Max(1f, line.Dot(line)), u = MathX.Clamp01((e.Pos - p.Pos).Dot(line) / long2);
            V2 off = e.Pos - (p.Pos + line * u);
            across = off.Length > 1f ? off.Normalized() : new V2(-line.Y, line.X).Normalized();
            return off.Length - e.Radius;
        }

        void WireShocks(Player p, Player q)
        {
            V2 across;
            float dmg = WireDmg * p.Stats.DmgMult * p.Stats.TetherHealMult;
            foreach (var e in FoesInCircle((p.Pos + q.Pos) * 0.5f, p.Pos.DistanceTo(q.Pos) * 0.5f + WireThick, by: p.Id))
            {
                if (!Targetable(e) || hostClock < e.WireAt || WireFar(p, q, e, out across) > WireThick)
                    continue;
                e.WireAt = hostClock + WireAgain;
                CallFx(p, CallWire, e.Pos, e.Id, Sfx.WireShock);
                HurtEnemy(e, dmg, p.Id);
                if (e.Hp > 0f)
                    StunFor(e, WireStun);
            }
        }

        bool RopeMeets(Player p, Player q)
        {
            V2 across;
            foreach (var e in FoesInCircle((p.Pos + q.Pos) * 0.5f, p.Pos.DistanceTo(q.Pos) * 0.5f + RopeWide, by: p.Id))
                if (Targetable(e) && WireFar(p, q, e, out across) < RopeWide)
                    return true;
            return false;
        }

        void TickRope(Player p, Player q, float dt)
        {
            float was = p.RopeT;
            p.RopeT += dt;
            for (int i = 0; i < RopeTurns; i++)
            {
                float low = RopeTurn * (i + 0.5f);  // (down at the half turn)
                if (was >= low || p.RopeT < low)
                    continue;
                V2 across;
                bool any = false;
                float dmg = RopeDmg * p.Stats.DmgMult * p.Stats.TetherHealMult;
                foreach (var e in FoesInCircle((p.Pos + q.Pos) * 0.5f, p.Pos.DistanceTo(q.Pos) * 0.5f + RopeWide, by: p.Id))
                {
                    if (!Targetable(e) || WireFar(p, q, e, out across) > RopeWide)
                        continue;
                    CallFx(p, CallWire, e.Pos, e.Id, any ? Sfx.None : Sfx.WireShock);
                    any = true;
                    HurtEnemy(e, dmg, p.Id);
                    BlowAway(e, e.Pos - across * 10f, RopeShove, RopeAir, across);
                }
                if (i < RopeTurns - 1)
                    BroadcastSound(Sfx.RopeSwing);
            }
            if (p.RopeT < RopeTurn * RopeTurns)
                return;
            p.RopeT = 0f;
            p.RopeCd = RopeRest;
        }
    }

    public partial class Player
    {
        public float RopeT, RopeCd;  // host: s into the Live Wire's jump rope (0: not swinging), until it may swing again
    }

    public partial class Enemy
    {
        public float WireAt;  // host: when a Live Wire can shock it again (hostClock)
    }
}
