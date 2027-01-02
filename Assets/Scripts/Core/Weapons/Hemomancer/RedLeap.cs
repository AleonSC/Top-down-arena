using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Red Leap, the Gore Mortar's Alt (picked from Docs/GoreMortarRework.md; WeaponAlt.RedLeap, RedLeapCd): he swells, fires the mortar into the floor and goes up on it, at most
    /// RedLeapFar px toward the cursor. On the way down he fires once more, at where he'll land: RedLeapShot to everyone within RedLeapR there, held and dragged in. Then he comes
    /// down on them: RedLeapDamage, thrown out and up, taunted RedLeapTaunt s, and a pool. Heavies and bosses are hurt and taunted, not moved.
    ///   - Your own game moves you (LocalRedLeap: a dash whose speed it sets, as Downpour's) and sends Msg.WeaponDash with the place; the host has the blows, the landing wherever you
    ///     are by then. Nothing can hit you in the air. Over pits you fly; walls stop you; a stun or going down ends it.
    ///   - Its key and cooldown: HemomancerAlts.cs. The look: three FxKind.RedLeap (RedLeapOff, RedLeapShotDown, RedLeapDown; Game/Views/Models/GoreMoves.cs).
    public partial class Game
    {
        public const float RedLeapCd = 9f, RedLeapFar = 300f, RedLeapR = 110f, RedLeapShot = 25f, RedLeapDamage = 55f, RedLeapTaunt = 2f;
        public const float RedLeapUp = 0.33f, RedLeapFire = 0.84f, RedLeapHit = 0.95f, RedLeapLand = 1.21f, RedLeapTime = 1.32f, RedLeapRest = 1.45f;  // s after the press: off the floor, the shot, it lands, he lands, he can walk, he can fire
        public const int RedLeapOff = 0, RedLeapShotDown = 1, RedLeapDown = 2;  // FxKind.RedLeap's parts
        public const float RedLeapTail = 1.5f;
        const float RedLeapNear = 60f, RedLeapPull = 0.3f, RedLeapShove = 62f, RedLeapAir = 0.6f;

        class LeapRun { public int Owner; public float T; public V2 Spot; }

        readonly List<LeapRun> redLeaps = new List<LeapRun>();

        public static float RedLeapRadius(Player p) => RedLeapR * AreaMult(p);

        /// How far along (0-1) he is, `t` s after the press.
        public static float RedLeapAt(float t)
        {
            float u = MathX.Clamp01((t - RedLeapUp) / (RedLeapLand - RedLeapUp));
            return u * u * (3f - 2f * u);
        }

        /// FxKind.RedLeap's Radius: whose, and which part.
        static float RedLeapId(int owner, int part) => owner * 16 + part;
        void RedLeapFx(Player p, int part, V2 from, V2 to, float dur, Sfx sound) =>
            BroadcastFx(FxKind.RedLeap, from, to, GoreRed.WithAlpha(Math.Min(1f, RedLeapRadius(p) / 400f)), RedLeapId(p.Id, part), dur + RedLeapTail, sound);

        /// Where he'll come down: the cursor, no farther than he goes, and this side of a wall.
        public V2 RedLeapSpot(Player p, V2 aimAt) => LeapSpot(p, aimAt, RedLeapNear, RedLeapFar);

        /// Where a leap toward the cursor comes down, `near` to `farthest` px on.
        V2 LeapSpot(Player p, V2 aimAt, float near, float farthest)
        {
            V2 d = aimAt - p.Pos;
            V2 dir = d.Length > 1f ? d.Normalized() : V2.FromAngle(p.Aim);
            float far = Math.Max(near, Math.Min(farthest, d.Length)), r = p.Def.BodyR;
            V2 at = ClampToArena(p.Pos + dir * far, r);
            if (!LayoutOn)
                return at;
            V2 way = at - p.Pos;
            for (float q = 12f; q < way.Length; q += 12f)
                if (NearSolid(p.Pos + way.Normalized() * q, r))
                    return p.Pos + way.Normalized() * Math.Max(0f, q - 12f);
            return at;
        }

        /// Host, from HostHemomancerAlts.
        void HostRedLeap(Player p, V2 aimAt)
        {
            if (hostClock < p.HmLeapAt || redLeaps.Exists(r => r.Owner == p.Id))
                return;
            p.HmLeapAt = hostClock + RedLeapCd - 0.1f;  // (a little slack for the caster's own timer)
            ResetGoreMortar(p);
            p.Combo &= ~7;  // (the chain starts over)
            p.FireCd = Math.Max(p.FireCd, RedLeapRest);
            p.Run.ShotsFired++;
            var run = new LeapRun { Owner = p.Id, Spot = RedLeapSpot(p, aimAt) };
            redLeaps.Add(run);
            RedLeapFx(p, RedLeapOff, p.Pos, run.Spot, RedLeapLand, Sfx.RedLeapSwell);
        }

        void TickRedLeaps(float dt)
        {
            for (int i = redLeaps.Count - 1; i >= 0; i--)
            {
                var r = redLeaps[i];
                Player p;
                if (!Players.TryGetValue(r.Owner, out p) || p.Downed || p.StunT > 0f || p.Weapon.Id != WeaponId.GoreMortar)
                {
                    redLeaps.RemoveAt(i);
                    continue;
                }
                float was = r.T;
                r.T += dt;
                if (was < RedLeapUp && r.T >= RedLeapUp)
                {
                    p.InvulnT = Math.Max(p.InvulnT, RedLeapLand - RedLeapUp + 0.1f);
                    BroadcastSound(Sfx.RedLeapBlast);
                }
                if (was < RedLeapFire && r.T >= RedLeapFire)
                    RedLeapFx(p, RedLeapShotDown, p.Pos, r.Spot, RedLeapHit - RedLeapFire, Sfx.GoreMortarLob);
                if (was < RedLeapHit && r.T >= RedLeapHit)
                    LeapHits(p, r.Spot, false);
                if (r.T < RedLeapLand)
                    continue;
                RedLeapFx(p, RedLeapDown, p.Pos, p.Pos, 0f, Sfx.RedLeapLand);
                LeapHits(p, p.Pos, true);
                AddZone(ZoneKind.BloodPool, p, p.Pos, ClotPoolRadius * AreaMult(p) * p.Stats.PoolSizeMult, ClotPoolTime + p.Stats.PoolBonusTime);
                redLeaps.RemoveAt(i);
            }
        }

        /// The shot down at them, or him.
        void LeapHits(Player p, V2 at, bool him)
        {
            float r = RedLeapRadius(p), dmg = (him ? RedLeapDamage : RedLeapShot) * p.Stats.DmgMult;
            string src = CreditTo("weapon");
            if (!him)
                BroadcastSound(Sfx.GoreSplat);
            bool any = false;
            foreach (var e in FoesInCircle(at, r, by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                any = true;
                HurtEnemy(e, dmg, p.Id);
                ModHit(e, p.Id, dmg, Defs.ClotShot, AwayFrom(e.Pos, at, V2.FromAngle(p.Aim)));
                if (e.Hp <= 0f)
                    continue;
                if (him)
                    TauntEnemy(p, e, RedLeapTaunt);
                if (Heavy(e))
                    RockBack(e, him ? AwayFrom(e.Pos, at, V2.FromAngle(p.Aim)) * RedLeapShove : (at - e.Pos) * RedLeapPull);
                if (e.Stand != null && !him || StaysDown(e))
                    continue;
                if (him)
                {
                    ShoveFrom(e, at, RedLeapShove);
                    Launch(e, RedLeapAir, true);
                }
                else
                {
                    KnockEnemy(e, (at - e.Pos) * RedLeapPull);
                    Stun(e, RedLeapLand - RedLeapHit + 0.05f);
                }
            }
            if (any && him)
                p.Run.ShotsHit++;
            PropBlast(at, r, p.Id);
            GateLockBlast(at, r, p.Id);  // Warden.cs
            dmgSrc = src;
        }

        // --- Your own game: the press (HemomancerAlts.cs), and the leap ---

        float leapT = -1f, leapDist;  // s since you pressed it, under 0: not in it
        V2 leapDir;

        /// How far into your own Red Leap you are, s (the body's clock on your screen; under 0: not in it).
        public float RedLeapNow => leapT;

        bool RedLeapReady(Player me) => leapT < 0f && DashT <= 0f && !me.Parrying && !HoldControls;

        void BeginRedLeap(Player me, V2 spot)
        {
            V2 way = spot - me.Pos;
            leapDist = way.Length;
            DashDir = leapDir = leapDist > 0.5f ? way.Normalized() : V2.FromAngle(me.Aim);
            dashSpeed = 0f;
            DashT = RedLeapTime;
            kickDash = false;
            leapT = 0f;
        }

        /// Every tick (LocalWeaponDash, Ninja.cs). True: you're in it.
        bool LocalRedLeap(Player me, float dt)
        {
            if (leapT < 0f)
                return false;
            float was = RedLeapAt(leapT);
            leapT += dt;
            if (DashDir.DistanceTo(leapDir) > 0.01f)
            {
                leapT = -1f;  // (an ability's own dash has taken over)
                return false;
            }
            if (DashT <= 0f || me.Weapon.Id != WeaponId.GoreMortar || me.Downed || me.StunT > 0f)  // (landed, or cut short)
            {
                leapT = -1f;
                DashT = 0f;
                return false;
            }
            dashSpeed = dt > 0f ? (RedLeapAt(leapT) - was) * leapDist / dt : 0f;
            return true;
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): onto two or more, or something big, with floor to land on.
        static bool GoreMortarBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var e = v.ShootAt;
            if (late || e == null || g.HemomancerAltCd(WeaponId.GoreMortar) > 0f || v.ShootD > RedLeapFar + 20f || v.ShootD < 80f || !g.RedLeapReady(v.Me))
                return false;
            V2 land = g.RedLeapSpot(v.Me, e.Pos);
            if (!g.Tap((Heavy(e) || g.EnemiesNear(e.Pos, RedLeapR * 0.9f) >= 2) && land.CloserThan(e.Pos, 60f) && g.VoidAt(land) < 0, 1f))
                return false;
            aimAt = e.Pos;
            return true;
        }
    }
}
