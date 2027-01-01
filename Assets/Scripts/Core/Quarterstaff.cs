using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Quarterstaff (Healer Knight; Docs/Mockups/quarterstaff-combo.html, the Beacon look; the motion is QuarterstaffMotion.cs).
    ///   - Chain: Sweep, Return Sweep, Lantern Slam, then it starts over. The next press counts once a step is Next of the way
    ///     through; StaffChainWindow after a step ends without one, the chain starts over. The sweeps bat enemy bullets back
    ///     as your holy shots (big orbs too, never red aimed shots) and knock enemies back; the Slam is a ring in front of you
    ///     that stuns, shoves outward, bats every bullet in it back out and heals allies near you. Each enemy hit heals you and
    ///     allies near you. The step is Player.Combo's low bits, as the Censer keeps its (the high bits count steps).
    ///   - Radiance (Player.Radiance, replicated, 0 to RadianceMax): each enemy a sweep hits adds StaffSweepGain, each the Slam hits
    ///     StaffSlamGain. It never fades, and goes when the staff is put away.
    ///   - Alt (the weapon-action key) with full Radiance: the Lighthouse. The staff is planted upright (LhPlant), then the
    ///     lantern throws a beam LhLength long for LhTime that follows your aim (turning at most LhTurn a second): it
    ///     burns enemies in it, heals allies in it, and erases enemy bullets that cross it (not red aimed shots). You can't
    ///     move or swing while it burns (Player.StaffBeam, replicated, roots your own game). Your game sends Msg.WeaponDash
    ///     (WeaponAlt.Beam); the host does the rest.
    /// Each step is one effect (FxKind.StaffStep) and each Lighthouse one (FxKind.StaffBeam), drawn from their age (Game/QuarterstaffLook.cs).
    public partial class Game
    {
        public const float StaffChainWindow = 0.8f;
        public static readonly float[] StaffMult = { 1f, 14f / 12f, 40f / 12f };     // each step's damage against the weapon's Damage (12, 14, 40)
        public static readonly float[] StaffArc = { 130f, 150f };                    // the sweeps' arcs in degrees
        public static readonly float[] StaffKnockOf = { 70f, 80f, 120f };            // each step's knockback (the Slam's outward from its ring)
        public const float StaffReturnReach = 15f;                                   // the Return Sweep reaches this much further
        public const float StaffSlamAt = 100f, StaffSlamRadius = 115f, StaffSlamStun = 0.6f, StaffSlamHeal = 6f, StaffSlamGrowPerShot = 0.1f;  // the ring's centre ahead of you, its size (+10% per extra projectile), the stun, the heal for allies near you
        public const float StaffHealRange = 220f, StaffSlamLinger = 1.6f;  // ...; how long the Slam's mark stays on the floor after it lands (its effect lasts that long)
        public const int RadianceMax = 100, StaffSweepGain = 6, StaffSlamGain = 10;
        public const float LhPlant = 0.25f, LhTime = 2f, LhRecover = 0.3f, LhTick = 0.25f;
        public const float LhLength = 440f, LhHalf = 14f * MathX.Pi / 180f, LhNear = 16f, LhTurn = 2.6f;  // the cone's half angle, its half width at the lantern, the most it turns a second
        public const float LhDps = 45f, LhHealPs = 18f, LhKnock = 6f;
        public static readonly Rgba StaffGold = new Rgba(1f, 0.83f, 0.42f);

        float staffBeamLocalCd;   // your own game: the key's repeat guard (the host checks its own)

        /// The Lantern Slam's ring: 115 px and 10% more for each extra projectile.
        public float SlamRadiusOf(Player p) => StaffSlamRadius * (1f + StaffSlamGrowPerShot * ExtraShots(p));

        /// The chain step a player is on (1 to 3; 0 at rest).
        public static int QuarterstaffStepOf(Player p) => QuarterstaffMotion.StepOf(p.Combo);

        /// How full the gauge is, 0 to 1.
        public static float RadianceFrac(Player p) => Math.Min(1f, p.Radiance / (float)RadianceMax);

        /// Host: one press of the primary with the Quarterstaff (from FireKnightWeapon): the next step of the chain.
        void FireQuarterstaff(Player p, float aim, float dmg, int extra)
        {
            if (p.StaffBeam)
                return;  // the Lighthouse holds the staff
            var w = p.Weapon;
            int last = QuarterstaffMotion.StepOf(p.Combo);
            int step = last >= 1 && last < 3 && p.ComboT > 0f ? last + 1 : 1;
            int count = ((p.Combo >> 3) + 1) & 31;
            p.Combo = (byte)((count << 3) | step);
            var d = QuarterstaffMotion.Steps[step - 1];
            p.ComboT = d.Dur + StaffChainWindow;
            p.FireCd = d.Dur * d.Next / FireRate(p);
            bool slam = step == 3;
            float reach = w.Reach + (step == 2 ? StaffReturnReach : 0f);
            Swing s;
            if (slam)
            {
                s = NewSwing(p, aim, reach, 0f, w.Damage * dmg * StaffMult[2]);
                s.Circle = SlamRadiusOf(p);
                s.CircleAt = StaffSlamAt;
                s.Stun = StaffSlamStun;
                s.StarStun = true;  // dazed, stars over its head (not frozen)
                s.Launch = LaunchAir;  // up in the air (Launch.cs)
                s.Heavy = true;
                s.Thrust = true;
                s.NoCut = true;  // its ring bats the bullets instead (StaffLanded)
                s.HealSpin = StaffSlamHeal + p.Stats.StaffHealBonus;
                s.Sound = Sfx.QuarterstaffSlam;
            }
            else
            {
                s = NewSwing(p, aim, reach, StaffArc[step - 1], w.Damage * dmg * StaffMult[step - 1]);
                s.Deflect = true;
                s.Sound = Sfx.QuarterstaffSwipe;
            }
            s.Knock = StaffKnockOf[step - 1];
            s.HealPerHit = 2f + p.Stats.StaffHealBonus;  // each enemy hit heals you and allies near you (Pilgrim's Staff: more)
            s.HealRange = StaffHealRange;
            s.HealHits = 4;
            s.Delay = d.Dur * d.Land;
            s.NoFx = true;  // the step's own effect draws it
            s.StaffStep = (byte)step;
            QueueSwing(s);
            // The whole move, drawn from its age: Radius carries who and which step.
            BroadcastFx(FxKind.StaffStep, p.Pos, p.Pos + V2.FromAngle(aim) * reach, StaffGold, p.Id * 10 + step, slam ? d.Dur * d.Land + StaffSlamLinger : d.Dur + QuarterstaffMotion.Recover, Sfx.None);
        }

        /// Host: a step landed on `hits` enemies (from the swing resolution, Knight.cs): Radiance for each, and the Slam's ring
        /// bats every bullet in it back out.
        void StaffLanded(Player p, Swing s, V2 circleAt, int hits)
        {
            if (hits > 0)
            {
                float gain = hits * (s.StaffStep == 3 ? StaffSlamGain : StaffSweepGain) * p.Stats.StaffGainMult;
                p.Radiance = (byte)Math.Min(RadianceMax, p.Radiance + (int)Math.Round(gain));
            }
            if (s.StaffStep == 3)
                DeflectInCircle(p, circleAt, s.Circle);
        }

        readonly List<Bullet> staffBatted = new List<Bullet>();

        /// Enemy bullets in a ring (big orbs too, never red aimed shots) batted straight out from its centre as your own shots of `kind`.
        int DeflectInCircle(Player p, V2 at, float radius, byte kind = Defs.HolyShot)
        {
            var hit = staffBatted;
            hit.Clear();
            foreach (var b in Bullets.Values)
                if (Defs.IsEnemyShot(b.Kind) && !Defs.Unblockable(b.Kind) && b.Pos.WithinReach(at, radius + b.Radius))
                    hit.Add(b);
            foreach (var b in hit)
            {
                KillBullet(b.Id);
                V2 away = b.Pos - at;
                away = away.IsZero ? V2.FromAngle(p.Aim) : away.Normalized();
                SpawnBullet(kind, b.Pos, away * DeflectSpeed, 0f, 1f, DeflectDamage * p.Stats.DmgMult, p.Id);
            }
            return hit.Count;
        }

        /// Host: the weapon-action key with the Quarterstaff: plant the Lighthouse, if the gauge is full.
        void HostLighthouse(Player p, V2 aimAt)
        {
            if (p.Weapon.Id != WeaponId.Quarterstaff || p.StaffBeam || p.Radiance < RadianceMax || p.Downed || p.StunT > 0f || p.SwallowT > 0f || State == MatchState.GameOver)
                return;
            V2 to = aimAt - p.Pos;
            p.Radiance = 0;
            p.StaffBeam = true;
            p.StaffBeamT = 0f;
            p.StaffBeamAim = to.Length > 1f ? to.Angle : p.Aim;
            ResetStaffChain(p);
            p.FireCd = LhPlant + LhTime + LhRecover;
            BroadcastFx(FxKind.StaffBeam, p.Pos, p.Pos + V2.FromAngle(p.StaffBeamAim), StaffGold, p.Id, LhPlant + LhTime + LhRecover, Sfx.QuarterstaffBeam);
        }

        /// Is `at` (with a body `r` px round) inside a beam from `o` along `aim`? Its distance along the beam comes out.
        public static bool InLighthouse(V2 o, float aim, V2 at, float r, out float along)
        {
            V2 dir = V2.FromAngle(aim), rel = at - o;
            along = rel.X * dir.X + rel.Y * dir.Y;
            if (along < -r || along > LhLength + r)
                return false;
            float across = Math.Abs(rel.X * dir.Y - rel.Y * dir.X);
            return across < LhNear + Math.Max(0f, along) * (float)Math.Tan(LhHalf) + r;
        }

        /// Host, every tick: the chain forgets its place, Radiance goes with the staff, the Lighthouse burns.
        void TickStaff(float dt)
        {
            foreach (var p in Players.Values)
            {
                if (p.Weapon.Id != WeaponId.Quarterstaff)
                {
                    p.Radiance = 0;
                    p.StaffBeam = false;
                    continue;
                }
                if (QuarterstaffMotion.StepOf(p.Combo) != 0 && ((p.ComboT -= dt) <= 0f || p.Downed))
                    p.Combo = (byte)(p.Combo & ~7);  // back to the Sweep (the swing count stays)
                if (p.StaffBeam)
                    TickBeam(p, dt);
            }
        }

        void TickBeam(Player p, float dt)
        {
            float t0 = p.StaffBeamT, t1 = t0 + dt;
            p.StaffBeamT = t1;
            if (p.Downed || p.StunT > 0f || t1 >= LhPlant + LhTime + LhRecover)
            {
                p.StaffBeam = false;
                return;
            }
            if (t1 < LhPlant || t0 >= LhPlant + LhTime)
                return;  // swinging it up, or the beam already out
            float diff = MathX.WrapPi(p.Aim - p.StaffBeamAim), turn = LhTurn * dt;
            p.StaffBeamAim = MathX.WrapPi(p.StaffBeamAim + (diff > turn ? turn : diff < -turn ? -turn : diff));
            // bullets that cross the beam turn to light
            foreach (var b in Bullets.Values)
            {
                float along;
                if (Defs.IsEnemyShot(b.Kind) && !Defs.Unblockable(b.Kind) && InLighthouse(p.Pos, p.StaffBeamAim, b.Pos, b.Radius, out along))
                    staffBatted.Add(b);
            }
            foreach (var b in staffBatted)
                KillBullet(b.Id);
            staffBatted.Clear();
            // a tick of burning and healing every LhTick
            int k0 = (int)Math.Floor((Math.Max(t0, LhPlant) - LhPlant) / LhTick), k1 = (int)Math.Floor((t1 - LhPlant) / LhTick);
            if (k1 <= k0 && t0 >= LhPlant)
                return;
            float dmg = LhDps * LhTick * p.Stats.DmgMult, heal = LhHealPs * LhTick;
            V2 dir = V2.FromAngle(p.StaffBeamAim);
            foreach (var e in FoesInCircle(p.Pos, LhLength + 60f, by: p.Id))
            {
                float along;
                if (!InLighthouse(p.Pos, p.StaffBeamAim, e.Pos, e.Radius, out along))
                    continue;
                HurtEnemy(e, dmg, p.Id);
                ModHit(e, p.Id, dmg, Defs.KnightSlash, dir);
                if (!Heavy(e))
                    KnockEnemy(e, dir * LhKnock);
            }
            foreach (var q in Players.Values)
            {
                float along;
                if (q.Id != p.Id && !q.Downed && InLighthouse(p.Pos, p.StaffBeamAim, q.Pos, q.Def.BodyR, out along))
                    Heal(q, heal, p);
            }
        }

        /// Raising the parry cancels the chain (ResetAttackChains): back to the Sweep, a step still winding up never lands.
        void ResetStaffChain(Player p)
        {
            p.Combo = (byte)(p.Combo & ~7);
            p.ComboT = 0f;
            if (!p.StaffBeam)
                p.FireCd = 0f;
            pendingSwings.RemoveAll(s => s.Owner == p.Id && s.StaffStep > 0 && s.Delay > 0f);
        }

        /// Your own game: the weapon-action key with the Quarterstaff plants the Lighthouse once the gauge is full.
        void LocalStaffKey(Player me, bool weaponAction, V2 aimAt, float dt)
        {
            staffBeamLocalCd -= dt;
            if (me.Weapon.Id != WeaponId.Quarterstaff || !weaponAction || staffBeamLocalCd > 0f || me.Radiance < RadianceMax || me.StaffBeam)
                return;
            staffBeamLocalCd = 0.4f;  // (until the host's answer comes back)
            SendWeaponAlt(WeaponAlt.Beam, aimAt);
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): the Lighthouse with full Radiance, at a few enemies ahead or an ally in front to heal.
        static bool QuarterstaffBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            if (me.Radiance < RadianceMax || me.StaffBeam || late || v.ShootAt == null || v.ShootD > LhLength * 0.8f)
                return false;
            if (!g.Tap(g.EnemiesAhead(me, LhLength * 0.8f, 0.5f) >= 2 || v.Lowest != null && v.Lowest.Hp < v.Lowest.MaxHp * 0.6f, 0.5f))
                return false;
            aimAt = v.ShootAt.Pos;
            return true;
        }
    }
}
