using System;

namespace Arena
{
    /// What the Calling weapons' reworks share (Docs/CallingWeaponsRework.md): the Alt key, its cooldown, and the clock of the move. Each weapon's own rules sit in its own file
    /// (SiegeCannon.cs: the Siege Cannon; SlugBreacher.cs: the Slug Breacher; DefibCannon.cs: the Defib Cannon; NanoSprayer.cs: the Nano Sprayer; Railspike.cs: the Railspike; RocketPod.cs: the Rocket Pod); it plugs in by a case in each of the switches here.
    ///   - Every one goes over Msg.WeaponDash as WeaponAlt.Calling: the weapon in the player's hands says which move it is. A player has one Calling a run, so one cooldown does.
    ///   - Player.CallT: s into the move (0: not in one), and Player.CallTo, where it goes: replicated, so every screen plays the body by them (Game/Views/Models/CallingMoves.cs).
    ///   - What happens at a moment is FxKind.Calling: Pos where, Pos2 whose (X) and which of the Call* codes below (Y).
    public partial class Game
    {
        // FxKind.Calling's Pos2.Y
        public const int CallBat = 0, CallBlastOff = 1, CallBallLand = 2, CallShell = 3, CallSlugHit = 4, CallSlugCaught = 5, CallSlugSwing = 6, CallSlugBatted = 7, CallSlugBoom = 8, CallBoots = 9,
            CallMittCatch = 10, CallMittWind = 11, CallMittThrow = 12, CallMittHit = 13, CallBeatHeal = 14, CallClear = 15, CallStatue = 16, CallShatter = 17, CallWire = 18, CallRope = 19,
            CallNail = 20, CallNailRip = 21, CallNailFan = 22, CallMark = 23, CallCircusHit = 24, CallTail = 25, CallTailIn = 26, CallTailOut = 27, CallTailLand = 28;
        public const float CallFxTime = 1.5f;

        float callLocalCd;  // your own game: s until your Calling weapon's Alt is back

        /// The Alt's cooldown, s (0: this weapon has none).
        public static float CallAltCd(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.SiegeCannon: return BallCd;
                case WeaponId.SlugBreacher: return BootCd;
                case WeaponId.DefibCannon: return ClearCd;
                case WeaponId.NanoSprayer: return StatueCd;
                case WeaponId.Railspike: return NailCd;
                case WeaponId.RocketPod: return CircusCd;
                default: return 0f;
            }
        }

        /// How long the move lasts, s.
        public static float CallAltTime(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.SiegeCannon: return BallDone;
                case WeaponId.SlugBreacher: return BootDone;
                case WeaponId.DefibCannon: return ClearDone;
                case WeaponId.NanoSprayer: return StatueDone;
                case WeaponId.Railspike: return NailDone;
                case WeaponId.RocketPod: return CircusDone;
                default: return 0f;
            }
        }

        public static bool HasCallAlt(WeaponId id) => CallAltCd(id) > 0f;

        /// For the ring under you: 1 just used, 0 ready (or not one of these).
        public float CallAltLeft(WeaponId id) => HasCallAlt(id) ? callLocalCd / CallAltCd(id) : 0f;

        public static Rgba? CallAltColor(WeaponId id) => HasCallAlt(id) ? Defs.BulletColor(Defs.SiegeShell) : (Rgba?)null;

        void CallFx(Player p, int what, V2 at, float r, Sfx sound = Sfx.None) => BroadcastFx(FxKind.Calling, at, new V2(p.Id, what), Defs.BulletColor(Defs.SiegeShell), r, CallFxTime, sound);

        /// Your own game, from LocalLateAlts.
        bool LocalCallingAlts(Player me, V2 aimAt, bool pressed, float dt)
        {
            callLocalCd = Math.Max(0f, callLocalCd - dt);
            if (!pressed || callLocalCd > 0f || me.Parrying || me.CallT > 0f || !HasCallAlt(me.Weapon.Id))
                return false;
            switch (me.Weapon.Id)
            {
                case WeaponId.SiegeCannon:
                    if (!CallMoveReady(me))
                        return false;
                    aimAt = BallSpot(me, aimAt);
                    BeginCallMove(me, aimAt - me.Pos, BallMove);
                    break;
                case WeaponId.SlugBreacher:
                    if (!CallMoveReady(me))
                        return false;
                    BeginCallMove(me, (aimAt - me.Pos).Normalized(), BootLand);
                    break;
                case WeaponId.DefibCannon:
                    if (!CallMoveReady(me))
                        return false;
                    BeginCallMove(me, V2.Zero, ClearStill);
                    break;
                case WeaponId.Railspike:
                    if (me.CallingN == 0 || !CallMoveReady(me))
                        return false;  // (none out)
                    BeginCallMove(me, V2.Zero, NailHome);
                    break;
            }
            callLocalCd = CallAltCd(me.Weapon.Id);
            SendWeaponDash(WeaponAlt.Calling, aimAt);
            return true;
        }

        void SendWeaponDash(byte kind, V2 aimAt)
        {
            if (IsHost)
            {
                HostWeaponDash(MyId, kind, aimAt);
                return;
            }
            var w = Proto.Begin(Msg.WeaponDash);
            w.Write(kind);
            w.Write(aimAt);
            session.SendToHost(Proto.End(w));
        }

        /// Host, from HostLateAlts.
        bool HostCallingAlts(Player p, int kind, V2 target)
        {
            if (kind != WeaponAlt.Calling)
                return false;
            var id = p.Weapon.Id;
            if (!HasCallAlt(id) || p.Downed || p.StunT > 0f || p.ParryActive || p.CallT > 0f || hostClock < p.CallAt || State == MatchState.GameOver)
                return true;
            p.CallAt = hostClock + CallAltCd(id) - 0.1f;  // (a little slack for the caster's own timer)
            p.CallT = 0.001f;
            p.CallGun = id;
            p.FireCd = Math.Max(p.FireCd, CallAltTime(id));
            p.Run.ShotsFired++;
            switch (id)
            {
                case WeaponId.SiegeCannon: HostBall(p, target); break;
                case WeaponId.SlugBreacher: p.CallTo = target; break;
                case WeaponId.RocketPod: HostCircus(p, target); break;
            }
            return true;
        }

        /// Host, every tick, from TickLateAlts.
        void TickCallingAlts(float dt)
        {
            foreach (var p in Players.Values)
            {
                bool can = !p.Downed && State != MatchState.GameOver;
                if (p.KickT >= 0f)
                    TickKick(p, dt, can);
                TickSlugBat(p, dt, can);
                TickNails(p, dt);
                if (p.CallT <= 0f)
                    continue;
                float was = p.CallT;
                p.CallT += dt;
                if (!can || p.StunT > 0f || p.Weapon.Id != p.CallGun)
                {
                    p.CallT = 0f;
                    p.FireCd = Math.Min(p.FireCd, 0.3f);
                    continue;
                }
                switch (p.CallGun)
                {
                    case WeaponId.SiegeCannon: TickBall(p, was); break;
                    case WeaponId.SlugBreacher: TickBoots(p, was); break;
                    case WeaponId.DefibCannon: TickClear(p, was); break;
                    case WeaponId.NanoSprayer: TickStatue(p, was); break;
                    case WeaponId.Railspike: TickMagnet(p, was); break;
                    case WeaponId.RocketPod: TickCircusCast(p, was); break;
                }
                if (p.CallT >= CallAltTime(p.CallGun))
                    p.CallT = 0f;
            }
        }

        // --- Your own game: an Alt that moves you ---

        float callMoveT = -1f;  // s since you pressed it, under 0: not in it
        V2 callMoveWay, callMoveDir;         // (the whole way it goes: CallAlong times this)
        WeaponId callMoveGun;

        bool CallMoveReady(Player me) => callMoveT < 0f && DashT <= 0f && !me.Parrying && !HoldControls;

        void BeginCallMove(Player me, V2 way, float time)
        {
            callMoveWay = way;
            DashDir = callMoveDir = way.Length > 0.01f ? way.Normalized() : V2.FromAngle(me.Aim);
            dashSpeed = 0f;
            DashT = time;
            kickDash = false;
            callMoveT = 0f;
            callMoveGun = me.Weapon.Id;
        }

        /// How far along its way the move has you `t` s in (times BeginCallMove's way).
        static float CallAlong(WeaponId id, float t) => id == WeaponId.SlugBreacher ? BootAlong(t) : BallAlong(t);

        /// Every tick (LocalWeaponDash, Ninja.cs). True: you're in it. Over pits you fly, walls stop you, a stun or going down ends it.
        bool LocalCallMove(Player me, float dt)
        {
            if (callMoveT < 0f)
                return false;
            float was = CallAlong(callMoveGun, callMoveT);
            callMoveT += dt;
            bool other = DashDir.DistanceTo(callMoveDir) > 0.01f;  // (an ability's own dash has taken over)
            if (other || DashT <= 0f || me.Weapon.Id != callMoveGun || me.Downed || me.StunT > 0f)
            {
                callMoveT = -1f;
                if (!other)
                    DashT = 0f;
                return false;
            }
            dashSpeed = dt > 0f ? (CallAlong(callMoveGun, callMoveT) - was) * callMoveWay.Length / dt : 0f;
            return true;
        }

        void SyncCallingAlt(NetSync s, Player p)
        {
            s.Float(ref p.CallT);
            s.Vec(ref p.CallTo);
        }
    }

    public partial class Player
    {
        public float CallT;      // a Calling weapon's Alt: s into the move, 0 not in one (replicated; CallingAlts.cs)
        public V2 CallTo;        // ...and where it goes (replicated)
        public float CallAt;     // host: when the Alt is back (hostClock)
        public WeaponId CallGun; // host: the weapon the move is of
    }
}
