using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Great Fan, the Spirit Fan's Alt (picked from Docs/SpiritFanRework.md; WeaponAlt.GreatFan, GreatFanCd): the fan grows to a ghost of itself over your
    /// head, and from GreatFanSweep s after the press it's swept once across in front of you, right to left. As it passes (GreatFanHalf to either side,
    /// GreatFanReachOf out) every enemy takes GreatFanDmg and is thrown GreatFanThrow px and up (not Heavies and bosses), every enemy shot is turned into a dart
    /// of yours (Defs.GustShot, GreatFanDart), and allies heal GreatFanHeal. It goes the way you aim as the sweep begins. No Fire meanwhile; the chain starts over.
    /// Its cooldown is NinjaEngineerAlts.cs's (Player.NeAltReadyAt, neLocalCd). The look: FxKind.GreatFan (the press) and FxKind.GreatFanSweep, both in
    /// Game/Views/Models/FanMoves.cs.
    public partial class Game
    {
        public const float GreatFanCd = 8f, GreatFanReach = 240f, GreatFanHalf = MathX.Pi / 2f, GreatFanDmg = 20f, GreatFanHeal = 10f, GreatFanThrow = 104f;
        public const float GreatFanSweep = 0.63f, GreatFanSwept = 0.74f, GreatFanTime = 1.5f, GreatFanWave = 0.6f;  // s after the press: the sweep's start and end, the move's end; how long its wind shows
        public const float GreatFanDart = 12f, GreatFanDartSpeed = 620f, GreatFanDartLife = 0.65f;
        const float GreatFanAir = 0.62f, GreatFanRest = 1.05f;  // how long they're up; until you can Fire again

        class GreatFanRun
        {
            public int Owner;
            public float T, Aim;
            public bool Sweeping, Hit;
            public readonly HashSet<int> Foes = new HashSet<int>(), Mates = new HashSet<int>();
        }
        readonly List<GreatFanRun> greatFans = new List<GreatFanRun>();
        readonly List<Bullet> fanTurned = new List<Bullet>();

        public static float GreatFanReachOf(Player p) => GreatFanReach * PierceReach(p) * p.Stats.FanReachMult;  // (Piercing Rounds, Gale Fan)

        /// From HostNinjaEngineerAlts, ready and free to.
        void HostGreatFan(Player p)
        {
            p.NeAltReadyAt = hostClock + GreatFanCd - 0.1f;  // (a little slack for the caster's own timer)
            ClearSpiritFan(p);
            p.FireCd = Math.Max(p.FireCd, GreatFanRest);
            p.Run.ShotsFired++;
            greatFans.Add(new GreatFanRun { Owner = p.Id });
            BroadcastFx(FxKind.GreatFan, p.Pos, new V2(p.Id, 0f), FanJade, GreatFanReachOf(p), GreatFanTime, Sfx.GreatFanGrow);
        }

        void TickGreatFans(float dt)
        {
            for (int i = greatFans.Count - 1; i >= 0; i--)
            {
                var r = greatFans[i];
                Player p;
                if (!Players.TryGetValue(r.Owner, out p) || p.Downed || p.Weapon.Id != WeaponId.SpiritFan)
                {
                    greatFans.RemoveAt(i);
                    continue;
                }
                r.T += dt;
                if (r.T < GreatFanSweep)
                    continue;
                if (!r.Sweeping)
                {
                    r.Sweeping = true;
                    r.Aim = p.Aim;
                    BroadcastFx(FxKind.GreatFanSweep, p.Pos, new V2(p.Id, p.Aim), FanJade, GreatFanReachOf(p), GreatFanWave, Sfx.GreatFanSweep);
                }
                GreatFanPasses(p, r, MathX.Clamp01((r.T - GreatFanSweep) / (GreatFanSwept - GreatFanSweep)));
                if (r.T >= GreatFanSwept)
                    greatFans.RemoveAt(i);
            }
        }

        /// Is `at` in what the fan has swept so far (`done` of it, from your right)?
        static bool GreatFanPassed(V2 from, V2 at, float aim, float done, float slack)
        {
            float a = at.CloserThan(from, 1f) ? 0f : MathX.WrapPi((at - from).Angle - aim);
            return Math.Abs(a) <= GreatFanHalf + slack && a >= GreatFanHalf - 2f * GreatFanHalf * done - 0.001f;
        }

        void GreatFanPasses(Player p, GreatFanRun r, float done)
        {
            float reach = GreatFanReachOf(p), power = FanPower(p);
            V2 ahead = V2.FromAngle(r.Aim);
            fanTurned.Clear();
            foreach (var b in Bullets.Values)
                if (Defs.IsEnemyShot(b.Kind) && !Defs.Unblockable(b.Kind) && !b.Pos.FartherThan(p.Pos, reach + b.Radius) && GreatFanPassed(p.Pos, b.Pos, r.Aim, done, 0f))
                    fanTurned.Add(b);
            foreach (var b in fanTurned)
            {
                KillBullet(b.Id);
                SpawnBullet(Defs.GustShot, b.Pos, AwayFrom(b.Pos, p.Pos, ahead) * GreatFanDartSpeed, 0f, GreatFanDartLife, GreatFanDart * p.Stats.DmgMult, p.Id);
            }
            int n = 0;
            foreach (var e in FoesInCone(p.Pos, r.Aim, GreatFanHalf, reach, by: p.Id))
            {
                float d = e.Pos.DistanceTo(p.Pos);
                if (!Targetable(e) || done < 1f && !GreatFanPassed(p.Pos, e.Pos, r.Aim, done, BodySlack(d, e.Radius)) || !r.Foes.Add(e.Id))
                    continue;
                V2 away = AwayFrom(e.Pos, p.Pos, ahead);
                if (!r.Hit)
                    p.Run.ShotsHit++;
                r.Hit = true;
                WindHit(e, away);  // Wind.cs
                WeaponHurt(e, GreatFanDmg * p.Stats.DmgMult * power, p.Id);
                if (n++ < FanHitFx)
                    BroadcastFx(FxKind.FanHit, e.Pos, new V2(p.Id, FanSteps), FanJade, e.Radius, FanHitTime, Sfx.None);
                if (Heavy(e) || e.Hp <= 0f)
                    continue;
                KnockEnemy(e, away * GreatFanThrow);
                Launch(e, GreatFanAir, true);
            }
            foreach (var q in Players.Values)
                if (q != p && !q.Downed && TtInCone(p.Pos, r.Aim, GreatFanHalf, reach, q) && (done >= 1f || GreatFanPassed(p.Pos, q.Pos, r.Aim, done, 0.3f)) && r.Mates.Add(q.Id))
                    FanHeals(p, q, GreatFanHeal);
        }

        /// WeaponDef.BotAlt: shots coming in, or a crowd in front.
        static bool SpiritFanBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            if (g.NeLocalCd > 0f || v.Incoming < 2 && v.Near < 3)
                return false;
            if (v.ShootAt != null)
                aimAt = v.ShootAt.Pos;
            return g.Tap(true, 1f);
        }
    }
}
