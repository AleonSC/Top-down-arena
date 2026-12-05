using System;
using System.Collections.Generic;

namespace Arena
{
    /// Grapple (Docs/MoveSwaps.md step 4, reworked into a swing Dec 1 2026), the Dodge swap card: the Dodge key fires a hook along
    /// your aim instead of dashing.
    ///   - Your own game sends the press (Msg.WeaponDash, WeaponAlt.Grapple, with the cursor); the host plays the hook out: it flies
    ///     GrappleSpeed px/s up to GrappleRange and catches the first enemy, wall, pillar, solid prop or the arena's edge on its line
    ///     (worked out at the press, landed when the flight ends).
    ///   - A light enemy: yanked to you (KnockEnemy), hurt GrappleDmg and stunned GrappleStun.
    ///   - A wall, pillar, prop, heavy enemy or boss (hurt the same): you swing on it while you hold the key. Your own game runs the
    ///     swing (LocalSwing): it learns the catch from the hook's effect, and from then on the rope is a most length (you keep your
    ///     speed across it and lose only the pull away), it reels in SwingReel px/s down to SwingMinRope so you whip round faster, and
    ///     a move key along the swing pumps it (SwingPump, up to SwingTop). Let go (or SwingMax s) and you fly off with all of it,
    ///     SwingKick faster, gliding to a stop (SwingGlide); the cooldown starts then. Untouchable while swinging: the host holds
    ///     Player.InvulnT up until WeaponAlt.GrappleLet says you let go.
    ///   - Nothing in range: the hook comes back empty.
    ///   The rope and hook are one effect on every screen (FxKind.GrappleHook: Pos where it left, Pos2 where it catches, Radius
    ///   (the enemy's id + 1) x 1000 + the owner's id x 10 + what it caught; a GrappleLet one when the rope lets go; GrappleLook.cs).
    ///   No sprint, no wall kick.
    public partial class Game
    {
        public const float GrappleRange = 420f, GrappleSpeed = 1400f, GrappleCd = 2.2f, GrappleStun = 0.6f, GrappleDmg = 12f, GrappleBack = 0.18f;
        public const float SwingReel = 220f, SwingMinRope = 105f, SwingPump = 750f, SwingTop = 1100f, SwingKick = 1.25f, SwingGlide = 0.9f,
            SwingSteer = 2f, SwingMax = 3f, SwingGrace = 0.15f;
        public const int GrappleMiss = 0, GrappleWall = 1, GrappleYank = 2, GrappleReel = 3, GrappleLet = 4;
        public static readonly Rgba GrappleInk = new Rgba(1f, 0.78f, 0.35f);

        class GrappleRun { public int Owner, Target, Kind; public V2 Dir, At; public float T; public bool Landed, Let; }
        readonly List<GrappleRun> grapples = new List<GrappleRun>();

        /// The effect's Radius: what it caught, whose it is and the enemy it caught (-1: none). GrappleLook.cs reads it back.
        public static float GrappleCode(int owner, int kind, int target) { return (target + 1) * 1000 + owner * 10 + kind; }
        public static void GrappleDecode(float radius, out int owner, out int kind, out int target)
        {
            int code = (int)Math.Round(radius);
            target = code / 1000 - 1;
            owner = code % 1000 / 10;
            kind = code % 10;
        }

        // Your own game's swing.
        bool hookWait;            // the key still down since a press, waiting for the hook's effect to say what it caught
        bool hookLook;            // since a press, held or not: watching for the hook's effect (a miss gives the cooldown back)
        float hookWaitT;          // seconds since that press
        Effect swingFx;           // the hook that caught something you can swing on (flying until its flight is up)
        bool swingOn, glideOn;    // on the rope; flying off it after letting go
        int swingTarget = -1;     // the heavy enemy or boss you swing on (-1: a wall)
        V2 swingAnchor, swingVel, swingTo;
        float swingRope, swingT;
        bool swingMoved;          // swingTo is where the last tick put you (a wall's push since takes the speed into it away)
        public bool Swinging => swingOn || swingFx != null || hookWait;
        public bool SwingOn => swingOn;
        public bool Gliding => glideOn;
        public V2 SwingAnchor => swingAnchor;

        /// Your own game: the Dodge key with the Grapple card (from LocalDodge). The cooldown is yours; the host plays it out.
        void LocalGrapple(Player me)
        {
            float aim = float.IsNaN(botGrappleAim) ? me.Aim : botGrappleAim;  // (a smart bot aims its hook at an enemy: BotMoveSwaps.cs)
            botGrappleAim = float.NaN;
            V2 aimAt = me.Pos + V2.FromAngle(aim) * GrappleRange;
            hookWait = hookLook = true;
            hookWaitT = 0f;
            swingFx = null;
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

        /// Your own game, each tick in place of walking: the swing (the key held on a caught hook) and the glide after it. True when
        /// it moved you.
        bool LocalSwing(Player me, V2 move, bool held, float dt)
        {
            if (swingMoved)
            {
                V2 push = me.Pos - swingTo;  // a wall, pillar or prop pushed you out since: that much of the speed is gone
                float pl = push.Length;
                if (pl > 0.5f)
                {
                    V2 n = push / pl;
                    float into = swingVel.Dot(n);
                    if (into < 0f)
                        swingVel -= n * into;
                }
                swingMoved = false;
            }
            if (me.Stats.Dodge != DodgeKind.Grapple || me.Downed || me.StunT > 0f || HoldControls)
            {
                if (swingOn || swingFx != null || hookWait)
                    SendGrappleLet(me);
                hookWait = hookLook = swingOn = glideOn = false;
                swingFx = null;
                return false;
            }
            Effect hookFx = null;
            int hookKind = GrappleMiss;
            if (hookLook)
            {
                hookWaitT += dt;
                foreach (var fx in Effects)
                {
                    if (fx.Kind != FxKind.GrappleHook || fx.T > hookWaitT + 0.02f)
                        continue;  // (older hooks have been out longer than this press)
                    int owner, target;
                    GrappleDecode(fx.Radius, out owner, out hookKind, out target);
                    if (owner != MyId)
                        continue;
                    hookFx = fx;
                    hookLook = false;
                    if (hookKind == GrappleMiss)
                        dodgeCd = Math.Min(dodgeCd, Math.Max(0f, fx.Dur - fx.T));  // caught nothing: no cooldown, just the hook's way back
                    break;
                }
                if (hookWaitT > 1f)
                    hookLook = false;  // (no word from the host)
            }
            if (hookWait)
            {
                if (!held)
                {
                    hookWait = false;
                    SendGrappleLet(me);  // let go before the catch: nothing to swing on
                }
                else if (hookFx != null)
                {
                    hookWait = false;
                    if (hookKind == GrappleWall || hookKind == GrappleReel)
                        swingFx = hookFx;
                }
                else if (!hookLook)
                    hookWait = false;
            }
            if (swingFx != null && !swingOn)
            {
                float flight = swingFx.Pos.DistanceTo(swingFx.Pos2) / GrappleSpeed;
                if (!held)
                {
                    swingFx = null;
                    SendGrappleLet(me);
                }
                else if (swingFx.T >= flight)
                {
                    int owner, kind;
                    GrappleDecode(swingFx.Radius, out owner, out kind, out swingTarget);
                    swingAnchor = swingFx.Pos2;
                    Enemy e;
                    if (swingTarget >= 0 && Enemies.TryGetValue(swingTarget, out e))
                        swingAnchor = e.Pos;
                    swingOn = true;
                    glideOn = false;
                    swingT = 0f;
                    swingRope = me.Pos.DistanceTo(swingAnchor);
                    swingVel = iceVel;  // (you keep your walk)
                    AddFx(FxKind.Ring, me.Pos, GrappleInk, 20f, 0.2f);
                }
            }
            if (swingOn)
            {
                float minRope = SwingMinRope;
                bool lost = false;
                if (swingTarget >= 0)
                {
                    Enemy e;
                    if (Enemies.TryGetValue(swingTarget, out e) && Targetable(e))
                    {
                        swingAnchor = e.Pos;
                        minRope = Math.Max(minRope, e.Radius + me.Def.BodyR + 10f);
                    }
                    else
                        lost = true;  // it died: the rope lets go
                }
                swingT += dt;
                if (!held || lost || swingT >= SwingMax)
                {
                    swingOn = false;
                    swingFx = null;
                    glideOn = true;
                    swingVel *= SwingKick;
                    if (swingVel.Length > SwingTop * SwingKick)
                        swingVel = swingVel.Normalized() * SwingTop * SwingKick;
                    dodgeCd = DodgeCdOf(me);  // the cooldown starts as you let go
                    SendGrappleLet(me);
                    Sounds.Add(Sfx.DodgeSwish);
                }
                else
                {
                    swingRope = Math.Max(minRope, swingRope - SwingReel * dt);  // reel in
                    V2 r = me.Pos - swingAnchor;
                    float d = r.Length;
                    V2 n = d > 0.5f ? r / d : V2.FromAngle(me.Aim + MathX.Pi);
                    V2 tan = new V2(-n.Y, n.X);
                    float along = swingVel.Dot(tan);
                    if (Math.Abs(along) < 1f)
                        along = move.Dot(tan);  // (standing still on the rope: the key you hold picks the way round)
                    if (along < 0f)
                        tan = -tan;
                    swingVel += tan * (SwingPump * move.Dot(tan) * dt);  // a move key along the swing pumps it (against it brakes)
                    if (swingVel.Length > SwingTop)
                        swingVel = swingVel.Normalized() * SwingTop;
                    V2 at = me.Pos + swingVel * dt;
                    r = at - swingAnchor;
                    d = r.Length;
                    if (d > swingRope && d > 0.5f)
                    {
                        n = r / d;
                        at = swingAnchor + n * swingRope;  // taut: the rope holds you, and the pull away is lost
                        float away = swingVel.Dot(n);
                        if (away > 0f)
                            swingVel -= n * away;
                    }
                    me.Pos = at;
                    me.InvulnT = Math.Max(me.InvulnT, 0.1f);  // (the host holds it too)
                    swingTo = me.Pos;
                    swingMoved = true;
                    iceVel = swingVel;
                    return true;
                }
            }
            if (glideOn)
            {
                swingVel *= (float)Math.Exp(-SwingGlide * dt);
                swingVel += move * (me.Speed * SwingSteer * dt);  // (you can lean it a little)
                if (swingVel.Length <= me.Speed || DashT > 0f)
                {
                    glideOn = false;
                    iceVel = swingVel.LimitLength(me.Speed);
                    return false;
                }
                me.Pos += swingVel * dt;
                swingTo = me.Pos;
                swingMoved = true;
                iceVel = swingVel;
                return true;
            }
            return false;
        }

        /// Your own game: the key let go (or the swing ended): the host stops holding you untouchable and the rope lets go everywhere.
        void SendGrappleLet(Player me)
        {
            if (IsHost)
            {
                HostGrappleLet(me);
                return;
            }
            var w = Proto.Begin(Msg.WeaponDash);
            w.Write(WeaponAlt.GrappleLet);
            w.Write(me.Pos);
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
            grapples.RemoveAll(g => g.Owner == p.Id);  // (a new hook: the last one is done)
            p.GrappleSwingT = 0f;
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
            bool swing = run.Kind == GrappleWall || run.Kind == GrappleReel;
            if (run.Kind == GrappleMiss)
                p.GrappleCd = (run.T + GrappleBack) * 0.75f;  // caught nothing: no cooldown, just the hook's way back
            BroadcastFx(FxKind.GrappleHook, p.Pos, run.At, GrappleInk, GrappleCode(p.Id, run.Kind, run.Kind == GrappleReel ? run.Target : -1), run.T + GrappleBack + (swing ? SwingMax + 0.3f : 0f), Sfx.GrappleFire);
        }

        /// Host: `p` let go of the key: the swing ends (a hook still flying lets go as it lands) and the rope lets go on every screen.
        void HostGrappleLet(Player p)
        {
            foreach (var r in grapples)
            {
                if (r.Owner != p.Id || r.Let || (r.Kind != GrappleWall && r.Kind != GrappleReel))
                    continue;
                r.Let = true;
                V2 tip = r.At;
                Enemy e;
                if (r.Landed && r.Target >= 0 && Enemies.TryGetValue(r.Target, out e))
                    tip = e.Pos + (p.Pos - e.Pos).Normalized() * e.Radius;
                else if (!r.Landed)
                    tip = r.At - r.Dir * (Math.Max(0f, r.T) * GrappleSpeed);  // (where it is in its flight)
                BroadcastFx(FxKind.GrappleHook, p.Pos, tip, GrappleInk, GrappleCode(p.Id, GrappleLet, -1), SwingMax + 0.5f + GrappleBack, Sfx.None);  // (drawn for GrappleBack; kept as long as the swing's own effect could be, which it stops)
                if (p.GrappleSwingT > 0f)
                    p.InvulnT = Math.Max(p.InvulnT, SwingGrace);
                p.GrappleSwingT = 0f;
            }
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

        /// Host, every tick: the cooldown, hooks landing, swings held untouchable.
        void TickGrapple(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.GrappleCd = Math.Max(0f, p.GrappleCd - dt);
                if (p.GrappleSwingT <= 0f)
                    continue;
                if (p.Downed || p.Stats.Dodge != DodgeKind.Grapple)
                    p.GrappleSwingT = 0f;
                else
                {
                    p.GrappleSwingT -= dt;
                    p.InvulnT = Math.Max(p.InvulnT, 0.1f);  // untouchable while swinging
                }
            }
            for (int i = grapples.Count - 1; i >= 0; i--)
            {
                var r = grapples[i];
                if (r.Landed)
                {
                    Player sp;
                    if (r.Let || !Players.TryGetValue(r.Owner, out sp) || sp.GrappleSwingT <= 0f)
                        grapples.RemoveAt(i);  // the swing is over
                    continue;
                }
                if ((r.T -= dt) > 0f)
                    continue;
                Player p;
                if (!Players.TryGetValue(r.Owner, out p) || p.Downed)
                {
                    grapples.RemoveAt(i);
                    continue;
                }
                r.Landed = true;
                if (!LandGrapple(p, r))
                    grapples.RemoveAt(i);
            }
        }

        /// The hook lands. True when `p` now swings on it.
        bool LandGrapple(Player p, GrappleRun r)
        {
            if (r.Kind == GrappleMiss)
                return false;
            Enemy e = null;
            if (r.Target >= 0 && (!Enemies.TryGetValue(r.Target, out e) || !Targetable(e)))
                return false;  // it died while the hook flew: nothing to catch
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
                return false;
            }
            BroadcastFx(FxKind.Ring, r.At, GrappleInk, 18f, 0.25f, Sfx.GrappleLatch);
            if (r.Let)
                return false;  // let go while it flew: it bites and comes away
            p.GrappleSwingT = SwingMax + 0.3f;  // (your own game swings; this holds you untouchable until it says you let go)
            return true;
        }
    }
}
