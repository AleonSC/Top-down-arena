using System;
using System.Collections.Generic;

namespace Arena
{
    /// Grapple (Docs/MoveSwaps.md step 4), the Dodge swap card: the Dodge key fires a hook along your aim instead of dashing.
    ///   - Your own game sends the press (Msg.WeaponDash, WeaponAlt.Grapple, with the cursor) and runs the cooldown; the host
    ///     plays it out: the hook flies GrappleSpeed px/s up to GrappleRange and catches the first enemy, wall, pillar, solid
    ///     prop or the arena's edge on its line (worked out at the press, landed when the flight ends).
    ///   - A wall, pillar or prop: you are reeled to it (KnockPlayer, KnockSpeed), untouchable on the way.
    ///   - A light enemy: yanked to you (KnockEnemy), hurt GrappleDmg and stunned GrappleStun.
    ///   - A heavy enemy or a boss: you are reeled to it instead (and it's hurt the same).
    ///   - Nothing in range: the hook comes back empty.
    ///   The rope and hook are one effect on every screen (FxKind.GrappleHook: Pos where it left, Pos2 where it catches, Radius
    ///   the owner's id x 10 + what it caught; GrappleLook.cs). No sprint, no wall kick.
    public partial class Game
    {
        public const float GrappleRange = 320f, GrappleSpeed = 1400f, GrappleCd = 2.2f, GrappleStun = 0.6f, GrappleDmg = 12f, GrappleBack = 0.18f;
        public const int GrappleMiss = 0, GrappleWall = 1, GrappleYank = 2, GrappleReel = 3;
        public static readonly Rgba GrappleInk = new Rgba(1f, 0.78f, 0.35f);

        class GrappleRun { public int Owner, Target, Kind; public V2 Dir, At; public float T; }
        readonly List<GrappleRun> grapples = new List<GrappleRun>();

        /// Your own game: the Dodge key with the Grapple card (from LocalDodge). The cooldown is yours; the host plays it out.
        void LocalGrapple(Player me)
        {
            float aim = float.IsNaN(botGrappleAim) ? me.Aim : botGrappleAim;  // (a smart bot aims its hook at an enemy: BotMoveSwaps.cs)
            botGrappleAim = float.NaN;
            V2 aimAt = me.Pos + V2.FromAngle(aim) * GrappleRange;
            if (IsHost)
            {
                HostGrapple(me, aimAt);
                return;
            }
            var w = Proto.Begin(Msg.WeaponDash);
            w.Write(WeaponAlt.Grapple);
            w.Write(aimAt);
            session.SendToHost(Proto.End(w));
        }

        /// Host: fire the hook from `p` toward `aimAt`.
        void HostGrapple(Player p, V2 aimAt)
        {
            if (p.Stats.Dodge != DodgeKind.Grapple || p.Downed || p.StunT > 0f || p.GrappleCd > 0f || State == MatchState.GameOver)
                return;
            V2 dir = aimAt - p.Pos;
            dir = dir.IsZero ? V2.FromAngle(p.Aim) : dir.Normalized();
            p.GrappleCd = DodgeCdOf(p) * 0.75f;  // (slack for the network; your own game keeps the real cooldown)
            var run = new GrappleRun { Owner = p.Id, Dir = dir, Target = -1, Kind = GrappleMiss };
            float reach = GrappleRange;
            const float stepPx = 6f;
            for (float d = p.Def.BodyR; d <= GrappleRange; d += stepPx)
            {
                V2 tip = p.Pos + dir * d;
                Enemy hit = null;
                foreach (var e in Enemies.Values)
                    if (!e.Dormant && Targetable(e) && tip.CloserThan(e.Pos, e.Radius + 4f))
                    {
                        hit = e;
                        break;
                    }
                if (hit != null)
                {
                    run.Target = hit.Id;
                    run.Kind = Heavy(hit) || hit.Def.IsBoss ? GrappleReel : GrappleYank;
                    reach = d;
                    break;
                }
                if (GrappleBlocked(tip))
                {
                    run.Kind = GrappleWall;
                    reach = Math.Max(p.Def.BodyR, d - 2f);
                    break;
                }
            }
            run.At = p.Pos + dir * reach;
            run.T = reach / GrappleSpeed;
            grapples.Add(run);
            BroadcastFx(FxKind.GrappleHook, p.Pos, run.At, GrappleInk, p.Id * 10 + run.Kind, run.T + GrappleBack + (run.Kind == GrappleWall || run.Kind == GrappleReel ? reach / KnockSpeed : 0f), Sfx.GrappleFire);
        }

        /// Does the hook's tip at `at` catch on a wall, pillar, solid prop or the arena's edge?
        bool GrappleBlocked(V2 at)
        {
            if (EsBlocked(at))
                return true;  // walls, pillars and the edge (EmbolusSpears.cs)
            foreach (var pr in Props.Values)
                if (pr.Hp > 0f && Solid(pr) && PropCovers(pr, at, 2f))
                    return true;
            return false;
        }

        /// Host, every tick: the cooldown, hooks landing.
        void TickGrapple(float dt)
        {
            foreach (var p in Players.Values)
                p.GrappleCd = Math.Max(0f, p.GrappleCd - dt);
            for (int i = grapples.Count - 1; i >= 0; i--)
            {
                var r = grapples[i];
                if ((r.T -= dt) > 0f)
                    continue;
                grapples.RemoveAt(i);
                Player p;
                if (!Players.TryGetValue(r.Owner, out p) || p.Downed)
                    continue;
                LandGrapple(p, r);
            }
        }

        void LandGrapple(Player p, GrappleRun r)
        {
            if (r.Kind == GrappleMiss)
                return;
            Enemy e = null;
            if (r.Target >= 0 && (!Enemies.TryGetValue(r.Target, out e) || !Targetable(e)))
                return;  // it died while the hook flew: nothing to catch
            if (e != null)
            {
                WeaponHurt(e, GrappleDmg * p.Stats.DmgMult, p.Id);
                if (!e.Def.IsBoss)
                    Hold(e, GrappleStun);
            }
            if (r.Kind == GrappleYank)
            {
                V2 to = ClampToArena(p.Pos + r.Dir * (p.Def.BodyR + e.Radius + 8f), e.Radius);
                e.KnockLeft = V2.Zero;
                e.ImpactBy = 0;
                KnockEnemy(e, to - e.Pos);
                BroadcastFx(FxKind.Ring, e.Pos, GrappleInk, 22f, 0.25f, Sfx.GrappleLatch);
                return;
            }
            V2 dest = e != null ? e.Pos - r.Dir * (e.Radius + p.Def.BodyR + 4f) : r.At - r.Dir * (p.Def.BodyR + 2f);
            V2 way = dest - p.Pos;
            float dist = way.Length;
            BroadcastFx(FxKind.Ring, r.At, GrappleInk, 18f, 0.25f, Sfx.GrappleLatch);
            if (dist < 2f || way.Dot(r.Dir) <= 0f)
                return;
            p.InvulnT = Math.Max(p.InvulnT, dist / KnockSpeed + 0.15f);  // untouchable while reeled in
            KnockPlayer(p, way / dist, dist);
        }
    }
}
