using System;
using System.Collections.Generic;

namespace Arena
{
    /// Dead Weight, the Implosion's Alt (picked from Docs/ImplosionRework.md; WeaponAlt.DeadWeight, DeadWeightCd): everyone in a circle at your cursor, within the
    /// weapon's Reach, floats up off the floor from DeadWeightRise s after the press, and you with them; at DeadWeightFall your fists bring all of it down:
    /// DeadWeightSlam to each, and DeadWeightCrush a moment later as the floor gives in. Whoever walks in meanwhile goes up too. Heavies, bosses and what
    /// never moves stay on the floor, and take both. No Fire until DeadWeightRest. Once begun it comes down even if you don't stay up to see it.
    /// The look: FxKind.DeadWeight, all of it from the press on (Game/DeadWeightLook.cs).
    public partial class Game
    {
        public const float DeadWeightCd = 9f, DeadWeightR = 100f, DeadWeightSlam = 90f / 22f, DeadWeightCrush = 40f / 22f;  // (the damage: of the weapon's)
        public const float DeadWeightRise = 0.18f, DeadWeightFall = 1.1f, DeadWeightCrushAt = 1.32f, DeadWeightRest = 1.35f, DeadWeightTime = 3f;  // s after the press; how long its look goes on

        class WeightRun { public int Owner; public V2 At; public float R, T; public bool Down; }

        readonly List<WeightRun> deadWeights = new List<WeightRun>();
        float weightLocalCd;  // your own game: until it's ready again
        public float DeadWeightLocalCd => weightLocalCd;

        /// Host: is `p` up in the air with theirs?
        bool InDeadWeight(Player p)
        {
            foreach (var r in deadWeights)
                if (r.Owner == p.Id && r.T < DeadWeightFall)
                    return true;
            return false;
        }

        /// Host: the Alt, at `aimAt`.
        void HostDeadWeight(Player p, V2 aimAt)
        {
            if (AltBlocked(p, WeaponId.Implosion, p.DeadWeightReadyAt) || State == MatchState.GameOver)
                return;
            p.DeadWeightReadyAt = hostClock + DeadWeightCd - 0.1f;  // (a little slack for the caster's own timer)
            V2 at = ClampToArena(p.Pos + (aimAt - p.Pos).LimitLength(WeaponRange(p)), 10f);
            float r = DeadWeightR * AreaMult(p);
            p.FireCd = Math.Max(p.FireCd, DeadWeightRest);
            p.Run.ShotsFired++;
            deadWeights.Add(new WeightRun { Owner = p.Id, At = at, R = r });
            BroadcastFx(FxKind.DeadWeight, at, new V2(p.Id, 0f), ClRed, r, DeadWeightTime, Sfx.DeadWeightRise);
        }

        void TickDeadWeights(float dt)
        {
            for (int i = deadWeights.Count - 1; i >= 0; i--)
            {
                var r = deadWeights[i];
                Player p;
                if (!Players.TryGetValue(r.Owner, out p))
                {
                    deadWeights.RemoveAt(i);
                    continue;
                }
                r.T += dt;
                if (r.T >= DeadWeightRise && r.T < DeadWeightFall)
                    WeightLifts(r, p);
                if (r.T >= DeadWeightFall && !r.Down)
                {
                    r.Down = true;
                    BroadcastSound(Sfx.DeadWeightSlam);
                    PropBlast(r.At, r.R, p.Id);
                    WeightHits(r, p, DeadWeightSlam);
                }
                if (r.T >= DeadWeightCrushAt)
                {
                    WeightHits(r, p, DeadWeightCrush);
                    deadWeights.RemoveAt(i);
                }
            }
        }

        /// Everyone in the circle who isn't up yet goes up, till it falls.
        void WeightLifts(WeightRun r, Player p)
        {
            float left = DeadWeightFall - r.T;
            if (left < 0.15f)
                return;
            foreach (var e in FoesInCircle(r.At, r.R, by: p.Id))
                if (Targetable(e) && (e.Stand != null ? e.StunT < left - 0.1f : !Airborne(e)))
                    Launch(e, left + 0.05f, true);  // Launch.cs
        }

        void WeightHits(WeightRun r, Player p, float mult)
        {
            bool any = false;
            foreach (var e in FoesInCircle(r.At, r.R, by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                any = true;
                if (Airborne(e))
                {
                    SetAir(e, 0f, 0f);  // (down with it: the slam itself has no +25%)
                    e.AirRestT = LaunchRest;
                }
                HitImplode(p, e, p.Weapon.Damage * mult * p.Stats.DmgMult);
                if (e.Hp > 0f && !StaysDown(e))
                    Stun(e, 0.3f);
            }
            if (any && mult == DeadWeightSlam)
                p.Run.ShotsHit++;
        }

        /// Your own game: Alt was pressed, or not, with the Implosion (the host checks the rest).
        bool LocalDeadWeight(Player me, bool pressed, V2 aimAt, float dt)
        {
            weightLocalCd = Math.Max(0f, weightLocalCd - dt);
            if (me.Weapon.Id != WeaponId.Implosion)
                return false;
            if (!pressed || weightLocalCd > 0f || me.StunT > 0f)
                return true;
            weightLocalCd = DeadWeightCd;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.DeadWeight, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.DeadWeight);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): a crowd round who it's shooting at.
        static bool ImplosionBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            if (late || g.weightLocalCd > 0f || v.ShootAt == null || !v.InReach)
                return false;
            return g.Tap(g.EnemiesNear(v.ShootAt.Pos, DeadWeightR * 0.85f) >= 3, 1.5f);
        }
    }

    public partial class Player
    {
        public float DeadWeightReadyAt;  // host: when Dead Weight is ready again, on the host clock (DeadWeight.cs)
    }
}
