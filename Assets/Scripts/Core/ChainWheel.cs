using System;
using System.Collections.Generic;

namespace Arena
{
    /// Chain Wheel, Chain Light's Alt (picked from Docs/ChainLightRework.md; WeaponAlt.ChainWheel, 9 s): three turns on the spot with the chain out
    /// ChainWheelRadius px round you, from ChainWheelFrom to ChainWheelTo. As it comes round it hits each enemy inside for ChainWheelDmg and shoves them out (not
    /// Heavies and bosses), and heals each ally inside ChainWheelHeal; enemy shots break on it (the red aimed ones get through). Then it's cracked down ahead at
    /// ChainWheelCrack: ChainWheelCrackDmg in ChainWheelCrackR px. You walk as you like; Fire waits. A parry, a stun or putting it away breaks it off.
    /// On the wire: FxKind.ChainWheel (Pos2: whose, and 1 when it's broken off), FxKind.ChainCrack. Looks: Game/Views/Models/ChainMoves.cs.
    public partial class Game
    {
        public const float ChainWheelCd = 9f, ChainWheelRadius = 118f, ChainWheelDmg = 12f, ChainWheelHeal = 10f;
        public const float ChainWheelCrackDmg = 40f, ChainWheelCrackR = 150f, ChainWheelAhead = 40f;
        public const float ChainWheelFrom = 0.2f, ChainWheelTo = 1.14f, ChainWheelCrack = 1.34f, ChainWheelEnd = 1.6f, ChainCrackTime = 0.95f;  // s after the press
        public const int ChainWheelTurns = 3;
        public const float ChainWheelStart = 1.3f;  // where the chain is as it starts, from your aim: out to your right, and it goes round by way of your front (SpellClips.cs's ChainWheel)
        const float ChainWheelPush = 15f, ChainWheelShove = 46f, ChainWheelAir = 0.5f;

        float chainWheelLocalCd;  // your own game: until it's ready again (LocalSoldierElementAlts)
        public float ChainWheelLocalCd => chainWheelLocalCd;

        public static float ChainWheelRadiusOf(Player p) => ChainWheelRadius * AreaMult(p);
        public static float ChainCrackRadiusOf(Player p) => ChainWheelCrackR * AreaMult(p);

        /// How far round it has swung, `t` s in.
        public static float ChainWheelSwept(float t) => ChainWheelTurns * MathX.Tau * MathX.Clamp01((t - ChainWheelFrom) / (ChainWheelTo - ChainWheelFrom));

        void HostChainWheel(Player p)
        {
            if (AltBlocked(p, WeaponId.ChainLight, p.ChainWheelReadyAt))
                return;
            p.ChainWheelReadyAt = hostClock + ChainWheelCd - 0.1f;  // (a little slack for the caster's own timer)
            ClearLiveChain(p);
            p.WheelT = 0f;
            p.WheelAim = p.Aim;
            p.ChainLive = true;
            BroadcastFx(FxKind.ChainWheel, p.Pos, new V2(p.Id, 0f), LiveLight, ChainWheelRadiusOf(p), ChainWheelEnd, Sfx.ChainWheelSpin);
            p.Run.ShotsFired++;
        }

        /// Host, in Live Chain's place while it turns (TickLiveChain).
        void TickChainWheel(Player p, float dt)
        {
            if (p.ParryActive || p.StunT > 0f || State == MatchState.GameOver)
            {
                BreakChainWheel(p);
                return;
            }
            string was = CreditTo("weapon");
            float t0 = p.WheelT, t = p.WheelT = p.WheelT + dt;
            if (t > ChainWheelFrom && t0 < ChainWheelTo)
            {
                float s0 = ChainWheelSwept(t0), s1 = ChainWheelSwept(t), r = ChainWheelRadiusOf(p), dmg = ChainWheelDmg * LivePower(p);
                foreach (var e in FoesInCircle(p.Pos, r, by: p.Id))
                {
                    if (!Targetable(e) || !WheelPasses(p, e.Pos, s0, s1))
                        continue;
                    p.WheelHit |= LiveHits(p, e, dmg, p.Pos);
                    if (!Heavy(e) && e.Hp > 0f)
                        ShoveFrom(e, p.Pos, ChainWheelPush, V2.FromAngle(p.Aim));
                }
                foreach (var q in Players.Values)
                    if (q != p && !q.Downed && q.Pos.WithinReach(p.Pos, r + q.Def.BodyR) && WheelPasses(p, q.Pos, s0, s1))
                        LiveMend(p, q, ChainWheelHeal, true);
                BreakShots(p, r);
            }
            if (t0 < ChainWheelCrack && t >= ChainWheelCrack)
                CrackChain(p);
            if (t >= ChainWheelEnd)
            {
                p.WheelT = -1f;
                if (p.WheelHit)
                    p.Run.ShotsHit++;
                p.WheelHit = false;
            }
            dmgSrc = was;
        }

        /// Whether the chain goes over that place as it swings from `s0` to `s1`.
        static bool WheelPasses(Player p, V2 at, float s0, float s1)
        {
            float rel = MathX.Fmod(p.WheelAim + ChainWheelStart - (at - p.Pos).Angle, MathX.Tau);
            if (rel < 0f)
                rel += MathX.Tau;
            return Math.Floor((s1 - rel) / MathX.Tau) > Math.Floor((s0 - rel) / MathX.Tau);
        }

        readonly List<int> wheelShots = new List<int>();

        void BreakShots(Player p, float r)
        {
            wheelShots.Clear();
            foreach (var b in Bullets.Values)
                if (Defs.IsEnemyShot(b.Kind) && !Defs.Unblockable(b.Kind) && b.Pos.CloserThan(p.Pos, r + b.Radius))
                    wheelShots.Add(b.Id);
            foreach (int id in wheelShots)
            {
                BroadcastFx(FxKind.LiveLink, Bullets[id].Pos, new V2(p.Id, 0f), LiveLight, 10f, LiveLinkTime, Sfx.None);
                KillBullet(id);
            }
        }

        void CrackChain(Player p)
        {
            V2 at = ClampToArena(p.Pos + V2.FromAngle(p.Aim) * ChainWheelAhead, 8f);
            float r = ChainCrackRadiusOf(p), dmg = ChainWheelCrackDmg * LivePower(p);
            BroadcastFx(FxKind.ChainCrack, at, new V2(p.Id, 0f), LiveLight, r, ChainCrackTime, Sfx.ChainWheelCrack);
            foreach (var e in FoesInCircle(at, r, by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                p.WheelHit |= LiveHits(p, e, dmg, p.Pos);
                if (Heavy(e) || e.Hp <= 0f)
                    continue;
                ShoveFrom(e, p.Pos, ChainWheelShove, V2.FromAngle(p.Aim));
                Launch(e, ChainWheelAir);
            }
            PropBlast(at, r, p.Id);
        }

        /// It stops where it is, and every screen hears of it.
        void BreakChainWheel(Player p)
        {
            if (p.WheelT < 0f)
                return;
            p.WheelT = -1f;
            p.WheelHit = false;
            BroadcastFx(FxKind.ChainWheel, p.Pos, new V2(p.Id, 1f), LiveLight, 0f, ChainWheelEnd, Sfx.None);
        }

        const float LiveBotHold = 2.4f, LiveBotGap = 0.15f;  // s a bot lets the chain burn before it lets go, and how long it's off the trigger
        float liveBotT;

        /// WeaponDef.BotAlt: the Chain Wheel with two enemies close; and the trigger let go of once the chain is whole, or has burnt long enough, so it goes off.
        static bool ChainLightBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            int links = v.Me.LiveLinks.Count;
            if (g.liveBotT >= 0f && links == 0)
                g.liveBotT = 0f;
            else
                g.liveBotT += dt;
            if (g.liveBotT > LiveBotHold || links >= LiveLinksOf(v.Me) && g.liveBotT > 0.5f * LiveBotHold)
                g.liveBotT = -LiveBotGap;
            if (g.liveBotT < 0f)
                firing = false;
            return !late && v.ShootAt != null && g.Tap(g.ChainWheelLocalCd <= 0f && g.EnemiesNear(v.Me.Pos, ChainWheelRadiusOf(v.Me)) >= 2, 1f);
        }
    }

    public partial class Player
    {
        public float WheelT = -1f, WheelAim, ChainWheelReadyAt;  // host: how far into the Chain Wheel (-1: not), your aim as it began, when it's ready again on the host clock (ChainWheel.cs)
        public bool WheelHit;                                    // host: it has hit somebody
    }
}
