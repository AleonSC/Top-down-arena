using System;

namespace Arena
{
    /// The Healer Soldier's fourth weapon (the lobby's 4th key), the Burst SMG (Docs/BurstSmgRework.md). Its Alt is Mag Dump (MagDump.cs).
    ///   Fire, Stitch: held, three bursts, over and over: from the hip, from the shoulder, then a longer one whose muzzle climbs.
    ///     - StitchRounds, StitchGap, StitchPause and StitchMore are a value a burst: its rounds, s between them, s after it, and damage over the gun's own.
    ///     - The third sews up whoever it hits: a light enemy goes up with it (StitchLift), and its last round pops them (StitchPop): shoved, stunned, and a
    ///       health orb out of them, one a string (also when the third burst kills them before its last round). Heavies and bosses stay down but drop the orb.
    ///     - A burst that has started finishes even if you let go; StitchIdle s without firing and the string starts over.
    ///     - Standing still, you step in between bursts (your own game: LocalStitchSteps).
    ///   Each extra projectile (Multishot): one more round a shot at half damage, and a wider spray. Redline: 2 more rounds a burst, and a faster string.
    /// Replicated: Player.SmgBurst (the last burst started, 1-3, 0 none) and Player.SmgSeq (rises with each). Drawn in Game/Views/Models/SmgMoves.cs.
    public partial class Game
    {
        /// Its entry (SoldierWeapons, Soldier.cs): its numbers, its place in the lobby and its text.
        static WeaponDef BurstSmgDef() => new WeaponDef
        {
            Damage = 8f, FireInterval = 0.105f, Speed = 760f, Life = 0.8f, BotRange = 280f,
            Id = WeaponId.BurstSmg, Kit = Kit.Soldier, Role = Role.Healer, Choice = 3, Sound = Sfx.ShotSmg,
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireBurstSmg(p, aim, muzzle, dmg, extra),
            BotAlt = BurstSmgBotAlt,
            Name = "Burst SMG",
            Desc = "Primary Fire: Hold for three bursts. The third sews one enemy up into the air and pops a health orb out.\n\nAlternative Fire: Grab an enemy, empty the magazine into it and boot it into the rest, for three orbs.",
            ExtraDesc = "+1 bullet per shot (half damage), with a wider spray",
        };

        /// Its upgrade card (SoldierCards, Soldier.cs).
        static UpgradeDef BurstSmgCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.BurstSmg }, MaxStacks = 2, Name = "Redline", Desc = "The Burst SMG fires 2 more rounds a burst, and its bursts come 20% faster",
            Apply = s => { s.SmgBurstBonus += 2; s.SmgPaceMult /= 1.2f; } };

        public const int StitchBursts = 3;
        public static readonly int[] StitchRounds = { 5, 5, 8 };
        public static readonly float[] StitchGap = { 0.045f, 0.045f, 0.04f };
        public static readonly float[] StitchPause = { 0.25f, 0.25f, 0.76f };  // from its last round to the next burst's first
        public static readonly float[] StitchMore = { -1f, 0f, 1f };
        public static readonly float[] StitchSpray = { 0.07f, 0.05f, 0.03f };  // radians either side of your aim
        public const float StitchIdle = 0.5f;
        public const float StitchLift = 0.36f, StitchAir = 0.5f, StitchKnock = 40f, StitchStun = 0.6f, StitchFx = 0.55f;
        public static readonly float[] StitchStep = { 12f, 18f, 0f };          // px you step in after each burst
        public const float StitchStepWait = 0.08f, StitchStepTime = 0.12f;     // s after its last round, and how long
        const byte StitchSeam = 1, StitchLast = 2;                             // Bullet.Stitch: a round of the third burst, and its last

        /// FxKind.SmgPop's codes (its Pos2.Y).
        public const byte SmgFxStitch = 1, SmgFxGrab = 2, SmgFxBoot = 3;
        public static readonly Rgba SmgGreen = new Rgba(0.42f, 1f, 0.6f);

        /// How many rounds burst `n` (0-2) fires for this player (Redline: more).
        public static int StitchRoundsOf(Player p, int n) => StitchRounds[n] + p.Stats.SmgBurstBonus;

        /// How fast this player's string runs (fire rate, and Redline).
        public float StitchRate(Player p) => FireRate(p) / p.Stats.SmgPaceMult;

        /// s from burst `n`'s first round to its last.
        public float StitchSpan(Player p, int n) => (StitchRoundsOf(p, n) - 1) * StitchGap[n] / StitchRate(p);

        /// WeaponDef.Fire: one round, and one more at half damage per extra projectile, sprayed a little wider.
        void FireBurstSmg(Player p, float aim, V2 muzzle, float dmg, int extra)
        {
            var w = p.Weapon;
            int n = Math.Min(p.SmgStep, StitchBursts - 1);
            float spray = StitchSpray[n] * (1f + 0.35f * extra), hurt = (w.Damage + StitchMore[n]) * dmg;
            for (int i = 0; i <= extra; i++)
            {
                var b = SpawnBullet(Defs.HealerShot, muzzle, V2.FromAngle(aim + Rand(-spray, spray)) * w.Speed, 0f, w.Life, i == 0 ? hurt : hurt * 0.5f, p.Id);
                if (n == StitchBursts - 1)
                    b.Stitch = i == 0 && p.SmgShot >= StitchRoundsOf(p, n) ? StitchLast : StitchSeam;
            }
        }

        /// Host, every tick the Burst SMG is out: Stitch.
        void TickBurstSmg(Player p, float dt)
        {
            if (p.ParryActive || p.StunT > 0f || p.MagT > 0f || State == MatchState.GameOver)
            {
                p.SmgStep = p.SmgShot = 0;  // cut short
                return;
            }
            if (p.FireCd > 0f)
                return;
            if (!p.Firing && p.SmgShot == 0)
            {
                p.SmgIdle += dt;
                if (p.SmgIdle >= StitchIdle)
                    p.SmgStep = 0;
                return;
            }
            float late = p.SmgIdle > 0f ? 0f : Math.Max(p.FireCd, -dt);  // (its rounds come closer together than ticks can time)
            p.SmgIdle = 0f;
            int n = p.SmgStep;
            if (p.SmgShot == 0)
            {
                p.SmgBurst = (byte)(n + 1);
                p.SmgSeq++;
                if (n == 0)
                    p.SmgOrbed = false;
            }
            p.SmgShot++;
            bool last = p.SmgShot >= StitchRoundsOf(p, n);
            FirePlayer(p);
            p.FireCd = late + (last ? StitchPause[n] : StitchGap[n]) / StitchRate(p);
            if (!last)
                return;
            p.SmgShot = 0;
            p.SmgStep = (n + 1) % StitchBursts;
        }

        /// Host, every tick: an SMG put away (or its gunner down) starts from the hip again.
        void ResetBurstSmg(Player p)
        {
            p.SmgBurst = 0;
            p.SmgStep = p.SmgShot = 0;
            p.SmgIdle = 0f;
        }

        /// OnBulletHit: a round of the third burst: up they go, and the last one pops them.
        void StitchHit(Bullet b, Enemy e)
        {
            if (b.Stitch == 0 || !Players.TryGetValue(b.Owner, out var p))
                return;
            bool last = b.Stitch == StitchLast, dead = e.Hp <= 0f;
            if ((last || dead) && !p.SmgOrbed)
            {
                p.SmgOrbed = true;
                SpawnOrb(e.Pos, false);
                last = true;
            }
            V2 dir = b.Vel.Normalized();
            if (last)
                BroadcastFx(FxKind.SmgPop, e.Pos, new V2(p.Id, SmgFxStitch), SmgGreen, dir.Angle, StitchFx, Sfx.SmgPop);
            if (last && !dead)
                RockBack(e, dir * StitchKnock);
            if (dead || StaysDown(e))
                return;
            if (last)
                KnockEnemy(e, dir * StitchKnock);
            if (e.Stand != null)
                return;  // (a player's: shoved, never held in a string of stuns)
            if (last)
            {
                Launch(e, StitchAir, true);
                Stun(e, StitchStun);
            }
            else if (Airborne(e))
            {
                SetAir(e, StitchLift, StitchLift);  // (a little higher with each)
                Stun(e, StitchLift);
            }
            else
                Launch(e, StitchLift, true);
        }

        // --- Your own game: the steps in ---

        int smgSeqSeen = -1;
        float smgStepWait = -1f;
        bool smgDash;  // the dash running now is the Burst SMG's

        /// Is the Burst SMG moving you (a step of Stitch, Mag Dump's lunge)? No dash streak for that (SoldierLooks.cs).
        public bool SmgThrown => smgDash && DashT > 0f;

        /// Your own game, every tick (LocalWeaponDash, Ninja.cs): a step in after a burst, if you're standing still and still firing.
        void LocalStitchSteps(Player me, V2 move, float dt)
        {
            if (DashT <= 0f)
                smgDash = false;
            if (me.Weapon.Id != WeaponId.BurstSmg || smgSeqSeen < 0)
            {
                smgSeqSeen = me.Weapon.Id == WeaponId.BurstSmg ? me.SmgSeq : -1;
                smgStepWait = -1f;
                return;
            }
            if (me.SmgSeq != smgSeqSeen)
            {
                smgSeqSeen = me.SmgSeq;
                smgStepWait = me.SmgBurst > 0 && StitchStep[me.SmgBurst - 1] > 0f ? StitchSpan(me, me.SmgBurst - 1) + StitchStepWait / StitchRate(me) : -1f;
            }
            if (smgStepWait < 0f || (smgStepWait -= dt) > 0f)
                return;
            smgStepWait = -1f;
            if (me.SmgBurst > 0 && me.FiringSeen && move.IsZero && !me.Downed && me.StunT <= 0f && !me.Parrying && DashT <= 0f)
                SmgStepIn(me, StitchStep[me.SmgBurst - 1], StitchStepTime / StitchRate(me));
        }

        /// Carry you `far` px along your aim in `time` s: up to the first enemy in the way, not through it, and not over an edge.
        void SmgStepIn(Player me, float far, float time)
        {
            float fwd = far, body = me.Def.BodyR;
            V2 dir = V2.FromAngle(me.Aim);
            foreach (var e in Enemies.Values)
            {
                V2 d = e.Pos - me.Pos;
                float along = d.Dot(dir), off = Math.Abs(d.X * dir.Y - d.Y * dir.X);
                if (e.Hp > 0f && along > 0f && off < e.Radius + body)
                    fwd = Math.Min(fwd, along - e.Radius - body - 8f);
            }
            V2 to = ClampToArena(me.Pos + dir * Math.Max(0f, fwd), body);
            if (fwd < 2f || VoidAt(to) >= 0)
                return;
            DashDir = dir;
            dashSpeed = far / time;
            DashT = to.DistanceTo(me.Pos) / dashSpeed;
            kickDash = false;
            smgDash = true;
        }

        // --- Network: the player's Burst SMG fields (SyncPlayer) ---

        void SyncBurstSmg(NetSync s, Player p)
        {
            s.Byte(ref p.SmgBurst);  // Stitch
            s.Byte(ref p.SmgSeq);
            s.Float(ref p.MagT);     // Mag Dump (MagDump.cs)
            s.Float(ref p.MagCd);
            s.Int(ref p.MagGrab);
        }
    }

    public partial class Player
    {
        public byte SmgBurst;      // Burst SMG: the last burst started, 1-3, 0 none (replicated; BurstSmg.cs)
        public byte SmgSeq;        // ... rises with each burst (replicated)
        public int SmgStep, SmgShot;  // host: the burst it's on (0-2) and its rounds already fired
        public float SmgIdle;      // host: s without firing
        public bool SmgOrbed;      // host: this string has dropped its orb
    }
}
