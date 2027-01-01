using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Straw Doll, the Acupuncture Needles' Alt (picked from Docs/NeedlesRework.md; WeaponAlt.StrawDoll, 9 s): the enemies within DollRadius of your
    /// cursor (up to DollMax; nobody there: the nearest one to it) are bound to a straw doll. At each of DollStabs you stab it, and a giant needle drops on
    /// all of them, wherever they are: DollDmg, stunned until the next; the last, with the doll slammed down, hits harder and throws them up. Heavies and
    /// bosses take the damage but aren't held. DollHeals go to the most hurt player near you, you included.
    /// You can walk meanwhile; Fire waits for it. The parry, going down or putting the weapon away drops the doll (and costs the cooldown).
    /// The looks: FxKind.StrawDoll (you, with the doll), FxKind.DollBind (one a bound enemy), FxKind.DollStab and FxKind.DollWisp (the healing flying over),
    /// all in Game/Views/Models/NeedleMoves.cs.
    public partial class Game
    {
        public const float DollCd = 9f, DollReach = 420f, DollRadius = 120f, DollNear = 220f;
        public const int DollMax = 8;
        public static readonly float[] DollStabs = { 0.52f, 0.74f, 0.96f, 1.37f }, DollDmg = { 16f, 16f, 16f, 40f }, DollHeals = { 5f, 5f, 0f, 15f };  // s after the press
        public const float DollTime = 2.05f, DollFireWait = 1.65f, DollWispTime = 0.32f;  // the whole move; until Fire may go on; a wisp's flight
        public const float DollAhead = 23f;  // the doll lies this far in front of you once it's slammed down
        const float DollHealReach = 600f, DollHop = 0.16f, DollAir = 0.6f, DollStun = 0.9f;

        float strawDollLocalCd;  // your own game: until the Alt can go again (the cooldown ring under your feet)
        public float StrawDollLocalCd => strawDollLocalCd;

        class DollRun
        {
            public int Owner, Done;
            public float T;
            public readonly List<int> Bound = new List<int>();
        }
        readonly List<DollRun> dolls = new List<DollRun>();

        DollRun DollOf(Player p)
        {
            foreach (var d in dolls)
                if (d.Owner == p.Id)
                    return d;
            return null;
        }

        public static float DollRadiusOf(Player p) => DollRadius * AreaMult(p);

        /// Your cursor, within the doll's reach of you.
        public static V2 DollGoal(Player p, V2 aimAt) => p.Pos + (aimAt - p.Pos).LimitLength(DollReach);

        /// Who would be bound, nearest your cursor first.
        List<Enemy> DollTargets(Player p, V2 aimAt)
        {
            V2 at = DollGoal(p, aimAt);
            var near = new List<Enemy>();
            Enemy alone = null;
            float best = DollNear;
            foreach (var e in AllFoes(by: p.Id))
            {
                float d = e.Pos.DistanceTo(at) - e.Radius;
                if (!Targetable(e))
                    continue;
                if (d < DollRadiusOf(p))
                    near.Add(e);
                else if (d < best)
                {
                    best = d;
                    alone = e;
                }
            }
            near.Sort((a, b) => a.Pos.DistanceSq(at).CompareTo(b.Pos.DistanceSq(at)));
            if (near.Count > DollMax)
                near.RemoveRange(DollMax, near.Count - DollMax);
            if (near.Count == 0 && alone != null)
                near.Add(alone);
            return near;
        }

        /// Your own game: Alt with the Acupuncture Needles. True when the weapon is out (the Alt is its own).
        bool LocalStrawDoll(Player me, bool pressed, V2 aimAt, float dt)
        {
            strawDollLocalCd = Math.Max(0f, strawDollLocalCd - dt);
            if (me.Weapon.Id != WeaponId.AcupunctureNeedles)
                return false;
            if (!pressed || strawDollLocalCd > 0f || me.Downed || me.StunT > 0f || me.Parrying || DollTargets(me, aimAt).Count == 0)
                return true;  // (nobody to bind: nothing is spent)
            strawDollLocalCd = DollCd;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.StrawDoll, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.StrawDoll);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        void HostStrawDoll(Player p, V2 target)
        {
            if (AltBlocked(p, WeaponId.AcupunctureNeedles, p.DollReadyAt) || p.SwallowT > 0f || p.ParryActive)
                return;
            var bound = DollTargets(p, target);
            if (bound.Count == 0)
                return;
            p.DollReadyAt = hostClock + DollCd - 0.1f;  // (a little slack for the caster's own timer)
            ClearPincushion(p);
            p.FireCd = DollFireWait;
            var run = new DollRun { Owner = p.Id };
            dolls.Add(run);
            BroadcastFx(FxKind.StrawDoll, p.Pos, new V2(p.Id, 0f), NeedleBlood, bound.Count, DollTime, Sfx.DollBind);
            foreach (var e in bound)
            {
                run.Bound.Add(e.Id);
                BroadcastFx(FxKind.DollBind, e.Pos, new V2(p.Id, e.Id), NeedleBlood, e.Radius, DollTime, Sfx.None);
            }
            p.Run.ShotsFired++;
        }

        void TickStrawDolls(float dt)
        {
            for (int i = dolls.Count - 1; i >= 0; i--)
            {
                var d = dolls[i];
                Player p;
                bool here = Players.TryGetValue(d.Owner, out p);
                if (!here || p.Downed || p.ParryActive || p.Weapon.Id != WeaponId.AcupunctureNeedles || State == MatchState.GameOver)
                {
                    dolls.RemoveAt(i);
                    if (here)
                    {
                        p.FireCd = 0f;
                        BroadcastFx(FxKind.StrawDoll, p.Pos, new V2(p.Id, 1f), NeedleBlood, 0f, 0.3f, Sfx.None);  // (dropped)
                    }
                    continue;
                }
                d.T += dt;
                while (d.Done < DollStabs.Length && d.T >= DollStabs[d.Done] - 0.0001f)
                    DollStabbed(p, d, d.Done++);
                if (d.Done >= DollStabs.Length)
                    dolls.RemoveAt(i);
            }
        }

        void DollStabbed(Player p, DollRun d, int k)
        {
            bool last = k == DollStabs.Length - 1;
            BroadcastFx(FxKind.DollStab, last ? p.Pos + V2.FromAngle(p.Aim) * DollAhead : p.Pos, new V2(p.Id, k), NeedleBlood, p.Aim, last ? DollTime - DollStabs[k] : 0.25f, last ? Sfx.DollNail : Sfx.DollStab);
            var to = DollHeals[k] > 0f ? DollMend(p) : null;
            int wisps = last ? 4 : 2;
            bool hit = false;
            float dmg = DollDmg[k] * p.Stats.DmgMult;
            foreach (int id in d.Bound)
            {
                Enemy e;
                if (!TryFoe(id, out e) || !Targetable(e))
                    continue;
                hit = true;
                if (to != null && wisps-- > 0)
                    BroadcastFx(FxKind.DollWisp, e.Pos, new V2(to.Id, wisps), NeedleJade, 0f, DollWispTime + 0.15f, Sfx.None);
                WeaponHurt(e, dmg, p.Id);
                ModHit(e, p.Id, dmg, Defs.NeedleShot, new V2(0f, 1f));
                if (StaysDown(e) || e.Hp <= 0f)
                    continue;
                Launch(e, last ? DollAir : DollHop, again: true);
                Stun(e, last ? DollStun : DollStabs[k + 1] - DollStabs[k] + 0.1f);
            }
            if (to != null)
                NeedlesHeal(p, to, DollHeals[k]);
            if (hit && k == 0)
                p.Run.ShotsHit++;
        }

        /// The most hurt player near you, you included; nobody hurt: null.
        Player DollMend(Player p)
        {
            Player best = null;
            foreach (var q in Players.Values)
                if (!q.Downed && q.Hp < q.MaxHp - 0.5f && q.Pos.WithinReach(p.Pos, DollHealReach) && MoreHurt(q, best))
                    best = q;
            return best;
        }

        /// WeaponDef.BotAlt: on two enemies together, or something big.
        static bool AcupunctureNeedlesBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var e = v.ShootAt;
            if (late || e == null || v.ShootD > DollReach || !g.Tap(g.StrawDollLocalCd <= 0f && (Heavy(e) || g.EnemiesNear(e.Pos, DollRadius) >= 2), 1f))
                return false;
            aimAt = e.Pos;  // (Fire may be aimed at a hurt teammate)
            return true;
        }
    }

    public partial class Player
    {
        public readonly PinPlay Pin = new PinPlay();  // host: the Acupuncture Needles' chain (AcupunctureNeedles.cs)
        public float DollReadyAt;                     // host: when the Straw Doll is ready again, on the host clock
    }
}
