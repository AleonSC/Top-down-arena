using System;

namespace Arena
{
    /// The Double Barrel's Alt: Both Barrels (Docs/DoubleBarrelRework.md). Feet planted and the gun at the hip, DbBothWind later both triggers at
    /// once: one hit on everyone within DbBothHalf radians of your aim and DbBothReach px, DbBothDamage at your muzzle falling to DbBothFar at
    /// the end of it. Light enemies are thrown away and launched, heavies and bosses only take it; it sets barrels off and cracks a gate's lock.
    ///   - The kick slides you DbBothBack px back over DbBothSlide (your own game: a dash whose speed it sets), not over an edge; walls stop you.
    ///   - It brings its own two shells, so it works part-way through a reload, and a fresh reload follows it (with a snap to time). Every DbBothCd.
    ///   - Extra projectiles: DbBothExtra harder each.
    /// Replicated: Player.DbAlt (s of it left) and DbAltCd; the blast is FxKind.BothBarrels. Drawn in Game/Views/Models/DoubleBarrelMoves.cs.
    public partial class Game
    {
        public const float DbBothDamage = 140f, DbBothFar = 50f, DbBothHalf = 0.6f, DbBothReach = 300f, DbBothFull = 60f;  // (full damage to DbBothFull px)
        public const float DbBothKnock = 120f, DbBothAir = 0.46f, DbBothStun = 0.5f, DbBothExtra = 0.25f, DbBothCd = 5f;
        public const float DbBothWind = 0.2f, DbBothSlide = 0.5f, DbBothTime = DbBothWind + DbBothSlide, DbBothBack = 92f, DbBothFx = 1.3f;

        /// What Both Barrels does to someone `d` px off (to their edge).
        public static float DbBothAt(float d, float reach = DbBothReach) => DbBothDamage + (DbBothFar - DbBothDamage) * MathX.Clamp01((d - DbBothFull) / Math.Max(1f, reach - DbBothFull));

        /// Host: a player pressed Alt with the Double Barrel.
        void HostBothBarrels(Player p)
        {
            if (p.Weapon.Id != WeaponId.DoubleBarrel || p.Downed || p.StunT > 0f || p.SwallowT > 0f || p.ParryActive || p.DbAlt > 0f || p.DbAltCd > 0f || State == MatchState.GameOver)
                return;
            p.DbAlt = DbBothTime;
            p.DbAltCd = DbBothCd;
            p.DbReload = 0f;
            p.DbUsed = p.DbHot = 0;
            p.DbAsked = false;
        }

        /// Host, every tick: Both Barrels running and cooling down; put away, the gun is loaded again.
        void TickBothBarrels(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.DbAltCd = Math.Max(0f, p.DbAltCd - dt);
                if (p.Weapon.Id != WeaponId.DoubleBarrel)
                {
                    p.DbAlt = p.DbReload = 0f;
                    p.DbUsed = p.DbBarrel = p.DbHot = 0;
                    p.DbAsked = false;
                    continue;
                }
                if (p.DbAlt <= 0f)
                    continue;
                float was = DbBothTime - p.DbAlt;
                if (was < DbBothWind && (p.Downed || p.StunT > 0f || State == MatchState.GameOver))
                {
                    p.DbAlt = 0f;  // (cut short before it went off)
                    continue;
                }
                p.DbAlt = Math.Max(0f, p.DbAlt - dt);
                if (was < DbBothWind && was + dt >= DbBothWind)
                {
                    string src = CreditTo("weapon");
                    BothBarrels(p);
                    dmgSrc = src;
                }
            }
        }

        /// Host: both barrels go off, where `p` stands and the way they look now.
        void BothBarrels(Player p)
        {
            V2 dir = V2.FromAngle(p.Aim), muzzle = p.Pos + dir * (p.Def.BodyR + 12f);
            float reach = DbBothReach * AreaMult(p), mult = p.Stats.DmgMult * (1f + DbBothExtra * ExtraShots(p));
            foreach (var e in FoesInCone(p.Pos, p.Aim, DbBothHalf, reach, by: p.Id))
            {
                float d = Math.Max(0f, e.Pos.DistanceTo(p.Pos) - e.Radius);
                WeaponHurt(e, DbBothAt(d, reach) * mult, p.Id);
                Daze(e);
                if (Heavy(e))
                    continue;
                Stun(e, DbBothStun);
                KnockEnemy(e, AwayFrom(e.Pos, p.Pos, dir) * (DbBothKnock * (1f - 0.4f * d / reach)));
                Launch(e, DbBothAir);
            }
            p.DbUsed = DbShells;  // (the reload starts when the slide ends: TickDoubleBarrel)
            p.DbShot = (byte)(p.DbShot + 1);
            BroadcastFx(FxKind.BothBarrels, muzzle, muzzle + dir * (reach - p.Def.BodyR - 12f), DbBreathColor, p.Id, DbBothFx, Sfx.BothBarrels);  // (Radius = their id)
            V2 near = p.Pos + dir * (reach * 0.4f);
            PropBlast(near, reach * 0.4f, p.Id);      // sets barrels off (Props.cs)
            GateLockBlast(near, reach * 0.4f, p.Id);  // and cracks a Warden gate's lock (Warden.cs)
        }

        // --- Your own game: the press, the planted feet and the slide ---

        float dbBothT = -1f;  // s since you pressed it, under 0: not in it
        V2 dbBothDir;         // the way it slides you
        bool dbBothHeld;      // an edge behind you: no slide

        /// How far into your own Both Barrels you are, s (the look's clock on your screen; under 0: not in it).
        public float DbBothNow => dbBothT;

        /// Every tick (LocalWeaponDash, Ninja.cs). True: the press was its, or it is running.
        bool LocalBothBarrels(Player me, V2 aimAt, bool pressed, float dt)
        {
            if (dbBothT >= 0f)
            {
                float was = dbBothT;
                dbBothT += dt;
                if (DashDir.DistanceTo(dbBothDir) > 0.01f)
                {
                    dbBothT = -1f;  // (an ability's own dash has taken over)
                    return false;
                }
                if (DashT <= 0f || me.Weapon.Id != WeaponId.DoubleBarrel || me.Downed || me.StunT > 0f)  // (done, or cut short)
                {
                    dbBothT = -1f;
                    DashT = 0f;
                    return false;
                }
                if (was < DbBothWind && dbBothT >= DbBothWind)  // off it goes: back, away from where you look now
                {
                    DashDir = dbBothDir = AwayFrom(me.Pos, aimAt, V2.FromAngle(me.Aim + MathX.Pi));
                    dbBothHeld = false;
                    for (int i = 1; i <= 3; i++)
                        dbBothHeld |= VoidAt(ClampToArena(me.Pos + dbBothDir * (DbBothBack * i / 3f), me.Def.BodyR)) >= 0;
                }
                float left = 1f - MathX.Clamp01((dbBothT - DbBothWind) / DbBothSlide);
                dashSpeed = dbBothT < DbBothWind || dbBothHeld ? 0f : 3f * DbBothBack / DbBothSlide * left * left;
                return true;
            }
            if (!pressed || me.Weapon.Id != WeaponId.DoubleBarrel || me.DbAlt > 0f || me.DbAltCd > 0f || me.Downed || me.StunT > 0f || me.Parrying || HoldControls || DashT > 0f)
                return false;
            DashDir = dbBothDir = AwayFrom(me.Pos, aimAt, V2.FromAngle(me.Aim + MathX.Pi));
            dashSpeed = 0f;
            DashT = DbBothTime;
            kickDash = false;
            dbBothT = 0f;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.Both, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.Both);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): on a pair or more in front of it, or a boss up close.
        static bool DoubleBarrelBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            if (late || v.ShootAt == null || me.DbAltCd > 0f || me.DbAlt > 0f)
                return false;
            bool worth = g.EnemiesAhead(me, DbBothReach * 0.6f, DbBothHalf) >= 2 || v.ShootAt.Def.IsBoss && v.ShootD < DbBothReach * 0.5f;
            return g.Tap(worth, 0.5f);
        }
    }
}
