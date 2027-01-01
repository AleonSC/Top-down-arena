using System;
using System.IO;

namespace Arena
{
    /// The Dodge: a tiny dash everyone has, with a short window where nothing can hurt you. Ctrl (Keybinds, "Dodge") or a
    /// double tap of a movement key. Your own game moves you (like Lunge and the weapon dashes) and tells the host
    /// (Msg.Dodge), which grants the invulnerability (Player.InvulnT, already replicated). Standing still, it steps
    /// you back from your aim.
    /// Sprint: keep holding the key that started the dodge for SprintHold s and you burst into a sprint, SprintBoost faster,
    /// fading back to walking pace over SprintTime. A tap doesn't. Your own game only (it moves you), so nothing is sent.
    /// Wall kick: a Dodge that runs into a wall or a solid prop stops on it (a gold ring, no bounce) and the dodge
    /// cooldown comes back at once, for one free dodge within DodgeCd, aimed wherever you like. That free dodge can't kick again. Msg.Dodge
    /// says when a dodge is the free one, so the host lets it in under the cooldown.
    public partial class Game
    {
        public const float DodgeDist = 95f, DodgeTime = 0.11f, DodgeInvuln = 0.22f, DodgeCd = 1.1f;
        public const float SprintHold = 0.2f, SprintBoost = 0.5f, SprintTime = 2.2f;  // hold this long after the dodge; +50% speed fading over 2.2 s
        // (DodgeCd, SprintBoost and SprintTime are the base; each class scales them: Defs.KitDodgeCd/KitSprintBoost/KitSprintTime)

        public float SprintT;          // your own game: seconds of sprint left
        float dodgeHoldT = -1f;        // seconds the dodge key has stayed down since the dodge; -1 = let go (no sprint)
        /// Your own move speed multiplier from the sprint: 1 + SprintBoost, easing back to 1 as it runs out.
        public float SprintMult => SprintT > 0f ? 1f + sprintBoost * SprintFade : 1f;
        /// 1 at the start of a sprint, 0 at its end (slow at first, then quicker: an ease-in fade).
        public float SprintFade => SprintT <= 0f ? 0f : 1f - (1f - SprintT / sprintLen) * (1f - SprintT / sprintLen);
        float sprintBoost = SprintBoost, sprintLen = SprintTime;  // the running sprint's boost and length (your class's, set when it starts)

        float dodgeCd;
        public int Dodges;      // your own game: dodges made, counted up (the floor's burst ripple watches it; FloorGridLook.cs)
        public V2 DodgeFrom;    // your own game: where the last dodge started
        public const float KickMinPush = 0.5f, KickFacing = 0.35f;  // a push-out this many px, this square against the dash (dot), is a wall hit
        bool kickDash;          // your own game: the dash running now is a Dodge that can still kick off a wall
        V2 kickDir;             // the Dodge's DashDir (another dash taking over changes it)
        float kickFreeT;        // your own game: seconds left to use the free dodge a wall kick or a perfect dodge (PerfectDodge.cs) gave back
        public int WallKicks;   // your own game: wall kicks made, counted up
        public V2 WallKickAt;   // your own game: where the last one hit
        readonly System.Collections.Generic.Dictionary<int, bool> hostKickUsed = new System.Collections.Generic.Dictionary<int, bool>();  // host: each client's last dodge was a free one
        float hostClock;  // host: seconds of ticks since the game was made
        readonly System.Collections.Generic.Dictionary<int, float> hostDodgeAt = new System.Collections.Generic.Dictionary<int, float>();  // host: each client's last dodge (hostClock)

        /// Your own game, every tick. `pressed` is a fresh Dodge press this tick.
        void LocalDodge(Player me, V2 move, bool pressed, bool held, float dt)
        {
            dodgeCd -= dt;
            if (!IsHost)
                me.PhaseShiftT = Math.Max(0f, me.PhaseShiftT - dt);  // (the host's ticks in TickPlayers)
            kickFreeT = Math.Max(0f, kickFreeT - dt);
            if (DashT <= 0f)
                kickDash = false;
            if (me.Downed || me.StunT > 0f || HoldControls)
            {
                SprintT = 0f;
                dodgeHoldT = -1f;
            }
            SprintT = Math.Max(0f, SprintT - dt);
            if (dodgeHoldT >= 0f)
            {
                if (!held)
                    dodgeHoldT = -1f;  // a tap: no sprint
                else if ((dodgeHoldT += dt) >= SprintHold)
                {
                    sprintBoost = Defs.KitSprintBoost(me.Kit);
                    sprintLen = Defs.KitSprintTime(me.Kit);
                    SprintT = sprintLen;
                    dodgeHoldT = -1f;
                    AddFx(FxKind.Ring, me.Pos, new Rgba(0.75f, 0.85f, 1f), 30f, 0.3f);
                }
            }
            if (pressed && dodgeCd <= 0f)
                LetGoFullDraw();  // (FullDraw.cs)
            if (!pressed || dodgeCd > 0f || me.Downed || me.StunT > 0f || me.StandOn || Seated(me) || TankOn(me) || ArmOn(me) || Riding(me) || ApAway(me) || PsOn(me) || DashT > 0f || HoldControls || Paused || KatanaStriking || Swinging)
                return;
            if (me.Stats.Dodge == DodgeKind.Grapple)
            {
                // Grapple (Grapple.cs): a hook instead of the dash; no sprint, no wall kick.
                dodgeCd = DodgeCdOf(me);
                kickFreeT = 0f;
                kickDash = false;
                Dodges++;
                DodgeFrom = me.Pos;
                SprintT = 0f;
                LocalGrapple(me);  // (hold the key to swing on what it catches: LocalSwing)
                return;
            }
            if (me.Stats.Dodge == DodgeKind.PhaseShift)
            {
                // Phase Shift (MoveSwaps.cs): no dash and no wall kick; holding on still sprints.
                dodgeCd = DodgeCdOf(me);
                kickFreeT = 0f;
                kickDash = false;
                Dodges++;
                DodgeFrom = me.Pos;
                dodgeHoldT = 0f;
                SprintT = 0f;
                StartPhase(me);
                if (IsHost)
                {
                    me.GhostT = me.Stats.GhostTime;
                    DrillDodged(me.Id);
                    return;
                }
                var pw = Proto.Begin(Msg.Dodge);
                pw.Write(me.Pos);
                pw.Write(false);
                session.SendToHost(Proto.End(pw));
                return;
            }
            V2 dir = !move.IsZero ? move.Normalized() : -V2.FromAngle(me.Aim);  // no direction held: step back from your aim
            DashDir = dir;
            dashSpeed = DodgeDistFor(me) / DodgeTime;  // (Escape Velocity: BossPerks2.cs)
            DashT = DodgeTime;
            dodgeCd = Defs.KitDodgeCd(me.Kit);
            bool free = kickFreeT > 0f;  // the dodge a wall kick or a perfect dodge gave back: it can't kick again, or be a perfect one
            kickFreeT = 0f;
            kickDash = !free;
            kickDir = dir;
            Dodges++;
            DodgeFrom = me.Pos;
            dodgeHoldT = 0f;
            SprintT = 0f;
            me.InvulnT = Math.Max(me.InvulnT, DodgeInvuln);
            me.HitGraceT = 0f;
            if (IsHost)
            {
                OpenDodgeWindow(me, me.Pos, free);  // PerfectDodge.cs
                me.GhostT = me.Stats.GhostTime;  // Ghost Step (the host resolves damage; a client's comes in OnDodge)
                LandslideDodge(me, me.Pos);  // Landslide (BossPerks2.cs)
                DrillDodged(me.Id);  // the Dodge drill (DrillGame.cs)
                LateLootDodge(me, me.Pos);  // Fault Line and the other dodge cards (LateLoot.cs)
            }
            AddFx(FxKind.Ring, me.Pos, new Rgba(0.75f, 0.85f, 1f), 22f, 0.25f);
            Sounds.Add(Sfx.DodgeSwish);  // your own screen only
            if (IsHost)
                return;  // (the host's own player is the one simulated here)
            var w = Proto.Begin(Msg.Dodge);
            w.Write(me.Pos);
            w.Write(free);
            session.SendToHost(Proto.End(w));
        }

        /// Your own game, after a push out of walls or props: `want` is where you were before it. A Dodge pushed back
        /// square against its way stops on the wall (one kick a dodge) and gives the cooldown back.
        void WallKick(Player me, V2 want)
        {
            if (!kickDash || DashT <= 0f || me.Downed || DashDir.X != kickDir.X || DashDir.Y != kickDir.Y)
                return;
            V2 push = me.Pos - want;
            if (push.Length < KickMinPush)
                return;
            V2 n = push.Normalized();
            float d = DashDir.Dot(n);
            if (d > -KickFacing)
                return;  // glancing along the wall: slide on
            DashT = 0f;  // the dash ends on the wall; the free dodge goes wherever you steer it
            kickDash = false;
            dodgeCd = 0f;
            kickFreeT = Defs.KitDodgeCd(me.Kit);
            WallKicks++;
            WallKickAt = me.Pos - n * me.Def.HitR;
            AddFx(FxKind.Ring, WallKickAt, new Rgba(1f, 0.85f, 0.45f), 26f, 0.25f);
            Sounds.Add(Sfx.DodgeSwish);
            DrillNoteKick();  // the Wall Kick drill (DrillGame.cs)
        }

        /// Host: a client dodged. They are invulnerable from now on for a moment.
        public void OnDodge(int peer, BinaryReader r)
        {
            V2 from = r.ReadV2();  // where it started
            bool free = r.ReadBoolean();  // the free dodge from a wall kick or a perfect dodge
            Player p;
            if (!Players.TryGetValue(peer, out p) || p.Downed)
                return;
            float last;
            bool used;
            hostKickUsed.TryGetValue(peer, out used);
            bool early = hostDodgeAt.TryGetValue(peer, out last) && hostClock - last < DodgeCdOf(p) * 0.75f;
            if (early && (!free || used))
                return;  // faster than the cooldown allows (with slack for network jitter): a resent or tampered message
            hostKickUsed[peer] = early;  // one free dodge under the cooldown, then a full one again
            hostDodgeAt[peer] = hostClock;
            if (p.Stats.Dodge == DodgeKind.PhaseShift)
            {
                p.PhaseShiftT = PhaseTime;  // Phase Shift (MoveSwaps.cs)
                p.InvulnT = Math.Max(p.InvulnT, PhaseTime);
            }
            else
                p.InvulnT = Math.Max(p.InvulnT, DodgeInvuln);
            p.HitGraceT = 0f;
            p.GhostT = p.Stats.GhostTime;  // Ghost Step
            DrillDodged(p.Id);  // the Dodge drill (DrillGame.cs)
            if (p.Stats.Dodge == DodgeKind.PhaseShift)
                return;  // no dash: Landslide and the dodge legendaries don't fire (the same as the host's own Phase Shift)
            V2 start = from.FartherThan(p.Pos, DodgeDist * 3f) ? p.Pos : from;
            OpenDodgeWindow(p, start, free || early);  // PerfectDodge.cs
            LandslideDodge(p, from);  // Landslide (BossPerks2.cs)
            LateLootDodge(p, start);  // (a start far from where the host has them: theirs is stale)
        }
    }
}
