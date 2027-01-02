using System;
using System.Collections.Generic;

namespace Arena
{
    /// Lock-Up, the Wisp Lantern's Alt (picked from Docs/WispLanternRework.md; WeaponAlt.LockUp, 9 s): the lantern is thrown at your cursor, grows
    /// over it and drops on the crowd as a cage LockUpRadius round. What's under it is dragged in and held (not Heavies and bosses: they aren't moved),
    /// the wisps burning all of it for LockUpBurn in all; at LockUpBlow it blows open: LockUpDmg within LockUpBlast, thrown out and up. The lantern is
    /// back in your hand at LockUpBack (WispPlay.GoneT: no Fire until then), and the chain starts over.
    /// Each wisp over three burns it a third more. The look: FxKind.LockUp, LockUpShut and LockUpBlast (Game/Views/Models/WispMoves.cs).
    public partial class Game
    {
        public const float LockUpCd = 9f, LockUpRadius = 78f, LockUpBlast = 115f, LockUpBurn = 60f, LockUpDmg = 50f;
        public const float LockUpLeaves = 0.2f, LockUpPull = 0.5f, LockUpFall = 0.64f, LockUpBlow = 1.5f, LockUpBack = 1.92f;  // s after the press
        public const float LockUpBlastTime = 0.95f;
        const int LockUpTicks = 5;
        const float LockUpIn = 0.42f, LockUpShove = 78f, LockUpAir = 0.6f;  // how much of the way in; how far out
        public static readonly Rgba LockUpColor = new Rgba(0.85f, 1f, 0.95f);

        float lockUpLocalCd;  // your own game: until it's ready again (LocalSummonerAlts)
        public float LockUpLocalCd => lockUpLocalCd;

        class LockUpRun
        {
            public int Owner, Ticks;
            public V2 At;
            public float T, Burn, Dmg;
            public bool Hit;
            public readonly Dictionary<int, V2> Held = new Dictionary<int, V2>();  // who it holds -> where from the middle
        }
        readonly List<LockUpRun> lockUps = new List<LockUpRun>();

        void HostLockUp(Player p, V2 target)
        {
            if (AltBlocked(p, WeaponId.WispLantern, p.LockUpReadyAt) || p.Wisps.GoneT > 0f)
                return;
            p.LockUpReadyAt = hostClock + LockUpCd - 0.1f;  // (a little slack for the caster's own timer)
            var run = new LockUpRun
            {
                Owner = p.Id, At = ClampToArena(p.Pos + (target - p.Pos).LimitLength(WispReach * PierceReach(p)), 20f),
                Burn = LockUpBurn * Math.Max(3, WispCount(p)) / 3f * p.Stats.DmgMult, Dmg = LockUpDmg * p.Stats.DmgMult,
            };
            ClearWisps(p);
            p.Wisps.GoneT = LockUpBack;
            lockUps.Add(run);
            BroadcastFx(FxKind.LockUp, run.At, p.Pos, WispLight, p.Id * 1000 + LockUpRadius, LockUpBack + 0.5f, Sfx.LockUpThrow);  // (Radius: whose, and its reach)
            p.Run.ShotsFired++;
        }

        void TickLockUps(float dt)
        {
            for (int i = lockUps.Count - 1; i >= 0; i--)
            {
                var c = lockUps[i];
                float was = c.T;
                c.T += dt;
                Player p;
                if (!Players.TryGetValue(c.Owner, out p))
                {
                    lockUps.RemoveAt(i);
                    continue;
                }
                string src = CreditTo("weapon");
                if (was < LockUpPull && c.T >= LockUpPull)
                    foreach (var e in FoesInCircle(c.At, LockUpRadius, by: p.Id))
                        if (Targetable(e) && e.Stand == null)
                        {
                            if (!StaysDown(e))
                                c.Held[e.Id] = e.Pos - c.At;
                            RockBack(e, (c.At - e.Pos).Normalized() * RockHaul);  // (only the ones too heavy to drag in)
                        }
                if (c.T >= LockUpPull && c.T < LockUpBlow)
                    LockUpHolds(c);
                if (was < LockUpFall && c.T >= LockUpFall)
                    BroadcastFx(FxKind.LockUpShut, c.At, new V2(p.Id, 0f), WispLight, LockUpRadius, 0.6f, Sfx.LockUpShut);
                while (c.Ticks < LockUpTicks && c.T >= LockUpFall + (LockUpBlow - LockUpFall) * c.Ticks / LockUpTicks)
                {
                    c.Ticks++;
                    foreach (var e in FoesInCircle(c.At, LockUpRadius, by: p.Id))
                        if (Targetable(e))
                        {
                            c.Hit = true;
                            HurtEnemy(e, c.Burn / LockUpTicks, p.Id);
                        }
                }
                if (c.T >= LockUpBlow)
                {
                    lockUps.RemoveAt(i);
                    LockUpBlows(p, c);
                }
                dmgSrc = src;
            }
        }

        /// Who's in the cage: dragged in as it drops, then kept there.
        void LockUpHolds(LockUpRun c)
        {
            float u = MathX.Clamp01((c.T - LockUpPull) / 0.16f), k = 1f - LockUpIn * u * u * (3f - 2f * u);
            foreach (var kv in c.Held)
            {
                Enemy e;
                if (!TryFoe(kv.Key, out e) || !Targetable(e))
                    continue;
                e.Pos = ClampToArena(c.At + kv.Value * k, e.Radius);
                if (LayoutOn)
                    e.Pos = PushOutOfSolids(e.Pos, e.Radius * 0.8f);
                e.KnockLeft = V2.Zero;
                Stun(e, 0.12f);
            }
        }

        void LockUpBlows(Player p, LockUpRun c)
        {
            BroadcastFx(FxKind.LockUpBlast, c.At, new V2(p.Id, 0f), WispLight, LockUpBlast, LockUpBlastTime, Sfx.LockUpBlast);
            foreach (var e in FoesInCircle(c.At, LockUpBlast, by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                c.Hit = true;
                HurtEnemy(e, c.Dmg, p.Id);
                ModHit(e, p.Id, c.Dmg, Defs.ArcaneShot, AwayFrom(e.Pos, c.At, V2.FromAngle(p.Aim)));
                if (e.Hp <= 0f)
                    continue;
                PushFoeFrom(e, c.At, LockUpShove);
                Launch(e, LockUpAir);
            }
            PropBlast(c.At, LockUpBlast, p.Id);
            if (c.Hit)
                p.Run.ShotsHit++;
        }

        /// WeaponDef.BotAlt: on two enemies together, or something big.
        static bool WispLanternBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var e = v.ShootAt;
            if (late || e == null || v.ShootD > WispReach || !g.Tap(g.lockUpLocalCd <= 0f && (Heavy(e) || g.EnemiesNear(e.Pos, LockUpRadius) >= 2), 1f))
                return false;
            aimAt = e.Pos;
            return true;
        }
    }

    public partial class Player
    {
        public readonly WispPlay Wisps = new WispPlay();  // host: the Wisp Lantern's wisps (WispLantern.cs)
        public float LockUpReadyAt;                       // host: when Lock-Up is ready again, on the host clock
    }
}
