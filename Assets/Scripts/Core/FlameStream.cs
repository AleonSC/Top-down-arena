using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Flamethrower and its variants, the Water Gun and the Gale Gun, as held streams (the owner's pick: the "Flamethrower
    /// Rework" mockup artifact, with its numbers).
    ///   Fire (held): after FtShow s of holding, a stream runs from your muzzle to your cursor (FtMinLen up to the weapon's
    ///     Reach) and stays on it while you hold. It is locked into a cone FtConeHalf either side of where you aimed when it
    ///     lit (Player.FtFacing); the cursor drags it round inside. It is a chain of FtSegs points that chase their place on
    ///     the line, the tip lagging most (StepFtChain), so it bends like a hose as you sweep. Every FtTick it hits each enemy
    ///     touching it (its half-width FtHalfW grows or narrows along it): the nearest to you the weapon's full rate, the rest
    ///     FlamePierced of it. Flamethrower: burns. Water Gun: soaks wet, and the tip splashes (FtSplashR: wet). Gale Gun:
    ///     much wider (a fan), slices (bleed), slows, pushes and blows wind.
    ///   Tap (a press shorter than FtTap, sent by the player's own game as WeaponAlt.FlameWave): a wave of the element flies
    ///     out and slows down (a bullet of the weapon's kind: FlameShot, WaterJet, GaleShot; FtWaveSpeed, its width growing
    ///     FtWaveR0 to FtWaveR1). Fire passes through, burning; water stops on the first enemy and splashes (also where it
    ///     ends); a gust passes through, slicing and shoving. FtTapCd apart.
    ///   Alt (WeaponAlt.FlameBall, while the stream is out): the stream breaks off at its tip into a ball (FtBallR) that
    ///     follows your cursor anywhere for as long as you keep holding Fire. It hurts what it touches every FtBallTick and
    ///     wears down (FtBallDur: FtBallDrain a second, FtBallTouch an enemy touch); let go or wear it out and it bursts
    ///     (FtBurstR), and the weapon takes FtRelight s to light again. A fireball burns, a water orb soaks and shoves, a
    ///     whirlwind pulls enemies in, slices and throws them out when it bursts.
    /// Extra projectiles: +50% damage (+100% for the Water Gun) and 25% more reach each. Replicated: Player.FtOn, FtFacing,
    /// FtLen, FtBallOn, FtBallPos, FtBall, FtCool. Every screen runs its own chain. Look: Game/FlameStreamLook.cs.
    public partial class Game
    {
        public const int FtSegs = 22;
        public const float FtConeHalf = 70f * MathX.Pi / 180f;   // the cone: 140 degrees across
        public const float FtShow = 0.12f, FtTap = 0.2f, FtTapCd = 0.22f, FtMinLen = 40f, FtGrow = 1400f;
        public const float FtTick = 0.1f, FtSplashR = 28f, FtGalePush = 18f;
        public const float FtWaveSpeed = 620f, FtWaveSlow = 0.6f;
        public const float FtBallDur = 100f, FtBallDrain = 30f, FtBallTouch = 6f, FtBallTick = 0.2f, FtBallSpeed = 900f, FtRelight = 1.2f, FtDetachMin = 30f;
        public const float FtBallPull = 60f;   // px/s a whirlwind drags enemies within FtBallPullR x its radius (not heavies)
        public const float FtBallPullR = 3.2f;

        /// The stream weapons.
        public static bool IsFlameStream(WeaponId w) => w == WeaponId.Flamethrower || w == WeaponId.WaterGun || w == WeaponId.GaleGun;

        /// The wave a tap sends: its bullet kind, how far it goes, its half-width at the start and the end, and its damage.
        public static byte FtWaveKind(WeaponId w) => w == WeaponId.WaterGun ? Defs.WaterJet : w == WeaponId.GaleGun ? Defs.GaleShot : Defs.FlameShot;
        public static float FtWaveRange(WeaponId w) => w == WeaponId.WaterGun ? 280f : w == WeaponId.GaleGun ? 230f : 200f;
        public static float FtWaveR0(byte kind) => kind == Defs.WaterJet ? 12f : kind == Defs.GaleShot ? 30f : 10f;
        public static float FtWaveR1(byte kind) => kind == Defs.WaterJet ? 26f : kind == Defs.GaleShot ? 95f : 34f;
        static float FtWaveDmg(WeaponId w) => w == WeaponId.WaterGun ? 7f : w == WeaponId.GaleGun ? 5f : 8f;
        public const float FtWaveSplashR = 55f;

        /// 0 at launch to 1 at its end: how far through its flight a wave is.
        public static float FtWaveAge(Bullet b) => 1f - MathX.Clamp01(b.Life / Math.Max(0.01f, b.Life0));

        /// A wave's speed against its launch speed: it slows as it goes (every game moves it the same: MoveBullets).
        public static float FtWaveSpeedMult(Bullet b) => IsFtWave(b.Kind) ? 1f - FtWaveSlow * FtWaveAge(b) : 1f;
        public static bool IsFtWave(byte kind) => kind == Defs.FlameShot || kind == Defs.WaterJet || kind == Defs.GaleShot;

        /// The ball's radius and its burst's.
        public static float FtBallR(Player p) => (p.Weapon.Id == WeaponId.WaterGun ? 30f : p.Weapon.Id == WeaponId.GaleGun ? 32f : 28f) * AreaMult(p);
        public static float FtBurstR(Player p) => (p.Weapon.Id == WeaponId.WaterGun ? 110f : p.Weapon.Id == WeaponId.GaleGun ? 100f : 90f) * AreaMult(p);

        /// How far the stream reaches at most: the weapon's Reach (25% more an extra projectile, Piercing Rounds; Napalm for fire).
        public float FtReach(Player p) => p.Weapon.Reach * (1f + p.Weapon.Grow * ExtraShots(p)) * PierceReach(p) * (p.Weapon.Id == WeaponId.Flamethrower ? p.Stats.FlameReachMult : 1f);

        /// The stream's half-width at t (0 the muzzle, 1 the tip): fire swells, water tapers, the gale fans out.
        public static float FtHalfW(WeaponId w, float t) => w == WeaponId.WaterGun ? 9f * (1f - 0.65f * t) + 1f : w == WeaponId.GaleGun ? 10f + 70f * t : 16f * (t + 0.3f);

        /// WeaponDef.Range of the stream weapons: as far as the stream reaches.
        static float FtRangeOf(Game g, Player p, WeaponDef w, int x) => FtMuzzleOut(p) + g.FtReach(p);

        /// Where the stream leaves the gun, and how far that is from your middle.
        public static V2 FtMuzzle(Player p, V2 at, float aim) => at + V2.FromAngle(aim) * FtMuzzleOut(p);
        public static float FtMuzzleOut(Player p) => p.Def.BodyR + 8f;

        /// How long the stream is from the muzzle to end on `cursor` (FtMinLen up to its reach).
        public float FtLenTo(Player p, V2 at, V2 cursor) => Math.Max(FtMinLen, Math.Min(FtReach(p), cursor.DistanceTo(at) - FtMuzzleOut(p)));

        /// The stream's aim: your cursor's direction, held inside the cone round `facing`.
        public static float FtAimIn(float facing, float want) => facing + Math.Max(-FtConeHalf, Math.Min(FtConeHalf, MathX.WrapPi(want - facing)));

        /// One step of the stream's chain toward the line from `mz` along `aim`, `len` long: each point eases to its place,
        /// the ones near the tip slower, so a sweep bends it (shared by the host's hits and every screen's look).
        public static void StepFtChain(V2[] c, V2 mz, float aim, float len, float dt)
        {
            V2 d = V2.FromAngle(aim);
            c[0] = mz;
            for (int i = 1; i <= FtSegs; i++)
            {
                float t = i / (float)FtSegs, k = 1f - (float)Math.Pow(1f - (0.6f - 0.42f * t), dt * 60f);
                c[i] += (mz + d * (len * t) - c[i]) * k;
            }
        }

        /// The chain drawn back into `to` (the muzzle, or the ball it broke into).
        public static void RetractFtChain(V2[] c, V2 to, float dt)
        {
            float k = 1f - (float)Math.Pow(0.78f, dt * 60f);
            for (int i = 0; i <= FtSegs; i++)
                c[i] += (to - c[i]) * k;
        }

        /// Snap the chain to one point.
        public static void ResetFtChain(V2[] c, V2 at)
        {
            for (int i = 0; i <= FtSegs; i++)
                c[i] = at;
        }

        /// The stream's length from the host's (or a screen's) ease: it grows FtGrow px a second and settles on `want`.
        public static float EaseFtLen(float len, float want, float dt)
        {
            len = Math.Min(want, len + FtGrow * dt);
            return len + (want - len) * Math.Min(1f, dt * 14f);
        }

        /// How far a body at c (radius r) is inside the chain's hit area: the chain parameter of its nearest point (0-1),
        /// or -1 when it doesn't touch.
        public static float FtTouch(V2[] c, WeaponId w, V2 at, float r)
        {
            float best = -1f, bestD = float.MaxValue;
            for (int i = 0; i < FtSegs; i++)
            {
                V2 a = c[i], d = c[i + 1] - a;
                float l2 = Math.Max(0.0001f, d.Dot(d)), u = MathX.Clamp01((at - a).Dot(d) / l2), t = (i + u) / FtSegs;
                float dist = (a + d * u).DistanceTo(at);
                if (dist < r + FtHalfW(w, t) && dist < bestD)
                {
                    bestD = dist;
                    best = t;
                }
            }
            return best;
        }

        /// The full per-second damage of the stream (the old bursts' rate: the shots of a burst over its interval).
        float FtRate(Player p)
        {
            var w = p.Weapon;
            int x = ExtraShots(p);
            float shots = w.Id == WeaponId.WaterGun ? 1f + x : 2f + x;  // (a jet or two flames a burst, +1 an extra projectile)
            return w.Damage * shots / w.FireInterval * p.Stats.DmgMult;
        }

        float ExtraMult(Player p) => p.Weapon.Id == WeaponId.WaterGun ? 1f + ExtraShots(p) : 1f + 0.5f * ExtraShots(p);

        readonly List<Enemy> ftHits = new List<Enemy>();
        readonly List<float> ftHitT = new List<float>();

        /// Host, from TickPlayers: the stream, its hits, and the ball.
        void TickFlameStream(Player p, float dt)
        {
            p.FtLive = true;
            if (p.FtChain == null)
                p.FtChain = new V2[FtSegs + 1];
            p.FtCool = Math.Max(0f, p.FtCool - dt);
            p.FtTapCd = Math.Max(0f, p.FtTapCd - dt);
            bool hold = p.Firing && !p.Downed && !p.ParryActive && p.SwallowT <= 0f && State != MatchState.GameOver;
            p.FtHoldT = hold ? p.FtHoldT + dt : 0f;
            if (p.FtBallOn)
            {
                p.FtOn = false;
                TickFtBall(p, hold, dt);
                RetractFtChain(p.FtChain, p.FtBallPos, dt);
                return;
            }
            float want = FtAimIn(p.FtFacing, (p.AimAt - p.Pos).Angle);
            bool on = hold && p.FtHoldT >= FtShow && p.FtCool <= 0f;
            if (on && !p.FtOn)
            {
                p.FtFacing = p.Aim;  // the cone locks to where you aimed as it lights
                want = FtAimIn(p.FtFacing, (p.AimAt - p.Pos).Angle);
                p.FtLen = 0f;
                ResetFtChain(p.FtChain, FtMuzzle(p, p.Pos, want));
                p.FireCd = 0f;
            }
            p.FtOn = on;
            V2 mz = FtMuzzle(p, p.Pos, on ? want : p.Aim);
            if (!on)
            {
                p.FtLen = 0f;
                RetractFtChain(p.FtChain, mz, dt);
                return;
            }
            float reach = FtLenTo(p, p.Pos, p.AimAt);
            p.FtLen = EaseFtLen(p.FtLen, reach, dt);
            StepFtChain(p.FtChain, mz, want, p.FtLen, dt);
            if (p.FireCd > 0f)
                return;
            float gap = FtTick / FireRate(p);
            p.FireCd = Math.Max(-gap, p.FireCd) + gap;
            FtStreamHits(p, want);
        }

        /// Host: one tick of the stream's hits.
        void FtStreamHits(Player p, float aim)
        {
            var w = p.Weapon.Id;
            ftHits.Clear();
            ftHitT.Clear();
            foreach (var e in AllFoes(by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                float t = FtTouch(p.FtChain, w, e.Pos, e.Radius);
                if (t >= 0f)
                {
                    ftHits.Add(e);
                    ftHitT.Add(t);
                }
            }
            int lead = -1;
            for (int i = 0; i < ftHits.Count; i++)
                if (lead < 0 || ftHitT[i] < ftHitT[lead])
                    lead = i;
            float full = FtRate(p) * FtTick;
            V2 dir = V2.FromAngle(aim);
            for (int i = 0; i < ftHits.Count; i++)
            {
                var e = ftHits[i];
                float dmg = i == lead ? full : full * FlamePierced;
                WeaponHurt(e, dmg, p.Id);
                ModHit(e, p.Id, dmg, Defs.FireShot, dir);  // weapon mods ride it
                FtElement(p, e, dir, 1f);
            }
            if (w == WeaponId.WaterGun && p.FtLen > FtDetachMin)
            {
                V2 tip = p.FtChain[FtSegs];
                foreach (var e in FoesInCircle(tip, FtSplashR, by: p.Id))
                    e.WetT = Math.Max(e.WetT, WaterGunWet);  // the splash at the tip
            }
            p.Run.ShotsFired++;
            if (ftHits.Count > 0)
                p.Run.ShotsHit++;
        }

        /// The element's touch on an enemy: fire burns, water soaks, wind slices, slows and pushes (`push` scales the shove).
        void FtElement(Player p, Enemy e, V2 dir, float push)
        {
            switch (p.Weapon.Id)
            {
                case WeaponId.Flamethrower:
                    FtIgnite(p, e);
                    break;
                case WeaponId.WaterGun:
                    e.WetT = Math.Max(e.WetT, WaterGunWet);
                    break;
                case WeaponId.GaleGun:
                    ApplyBleed(e, p.Weapon.Damage * p.Stats.DmgMult * ExtraMult(p) * GaleBleed, p.Id);
                    Slow(e, GaleSlowFor, 1f - GaleSlow);
                    WindHit(e, dir);  // Wind.cs
                    if (push > 0f && !Heavy(e) && !IceFrozen(e))
                        KnockEnemy(e, dir * FtGalePush * push);
                    break;
            }
        }

        void FtIgnite(Player p, Enemy e)
        {
            e.BurnT = Math.Max(e.BurnT, FlameBurnTime);
            e.BurnDps = Math.Max(e.BurnDps, FlameBurn * p.Stats.DmgMult * ExtraMult(p) * p.Stats.FlameBurnMult);  // (Napalm: hotter)
            e.BurnBy = p.Id;
            Cauterize(e, p.Id);  // fire on a bleed (Cauterize.cs)
        }

        // ---- the tap's wave

        float ftPressT = -1f, ftLocalTapCd;  // your own game: how long Fire has been held (-1: not), until a tap can send again

        /// Your own game, every frame: a short press with a stream weapon sends a wave when it's let go.
        void LocalFlameTap(Player me, bool firing, V2 aimAt, float dt)
        {
            ftLocalTapCd = Math.Max(0f, ftLocalTapCd - dt);
            if (!IsFlameStream(me.Weapon.Id) || me.Downed || me.ParryActive)
            {
                ftPressT = -1f;
                return;
            }
            if (firing)
            {
                ftPressT = ftPressT < 0f ? dt : ftPressT + dt;
                return;
            }
            if (ftPressT >= 0f && ftPressT < FtTap && ftLocalTapCd <= 0f && !me.FtBallOn && me.FtCool <= 0f)
            {
                ftLocalTapCd = FtTapCd;
                SendWeaponAlt(WeaponAlt.FlameWave, aimAt);
            }
            ftPressT = -1f;
        }

        /// Your own game: a weapon Alt to the host (or straight in, on the host).
        void SendWeaponAlt(byte kind, V2 aimAt)
        {
            if (IsHost)
                HostWeaponDash(MyId, kind, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(kind);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
        }

        /// Host: a tap's wave, toward `target`.
        void HostFlameWave(Player p, V2 target)
        {
            if (!IsFlameStream(p.Weapon.Id) || p.Downed || p.FtBallOn || p.FtCool > 0f || p.FtTapCd > 0f || p.SwallowT > 0f || State == MatchState.GameOver)
                return;
            p.FtTapCd = FtTapCd * 0.8f;  // (a little slack for the message's timing)
            float aim = (target - p.Pos).LengthSq > 1f ? (target - p.Pos).Angle : p.Aim;
            byte kind = FtWaveKind(p.Weapon.Id);
            float range = FtWaveRange(p.Weapon.Id) * PierceReach(p), life = range / (FtWaveSpeed * (1f - FtWaveSlow * 0.5f));
            float dmg = FtWaveDmg(p.Weapon.Id) * p.Stats.DmgMult * ExtraMult(p);
            string was = CreditTo("weapon");
            var b = SpawnBullet(kind, FtMuzzle(p, p.Pos, aim), V2.FromAngle(aim) * FtWaveSpeed, 0f, life, dmg, p.Id);
            dmgSrc = was;
            b.WeaponDmg = true;
            b.FromWeapon = true;
            if (kind != Defs.WaterJet)
                b.Pierce += 99;  // fire and wind pass through; water stops on the first enemy
            if (kind == Defs.FlameShot)
                b.Ignite = FlameBurn * p.Stats.DmgMult * ExtraMult(p) * p.Stats.FlameBurnMult;
            p.FtLen = 0f;
            ResetFtChain(p.FtChain ?? (p.FtChain = new V2[FtSegs + 1]), FtMuzzle(p, p.Pos, aim));
            p.Run.ShotsFired++;  // (its sound: each screen, FlameStreamLook.cs)
        }

        /// Every game, as a wave moves (MoveBullets): its width grows as it goes.
        static void GrowFtWave(Bullet b)
        {
            if (IsFtWave(b.Kind))
                b.Radius = MathX.Lerp(FtWaveR0(b.Kind), FtWaveR1(b.Kind), FtWaveAge(b));
        }

        /// Host: a water wave ran out without hitting anything: it splashes where it ends.
        void FtWaveEnd(Bullet b)
        {
            if (b.Kind != Defs.WaterJet)
                return;
            foreach (var e in FoesInCircle(b.Pos, FtWaveSplashR, by: b.Owner))
                e.WetT = Math.Max(e.WetT, WaterGunWet);
            BroadcastFx(FxKind.WwSplash, b.Pos, b.Pos, WwColor, FtWaveSplashR, WwSplashT, Sfx.None);
        }

        // ---- Alt: the ball

        /// Your own game: Alt with a stream weapon. True when the weapon is one (the Alt is its own).
        bool LocalFlameBall(Player me, bool pressed, V2 aimAt)
        {
            if (!IsFlameStream(me.Weapon.Id))
                return false;
            if (pressed && me.FtOn && !me.FtBallOn)
                SendWeaponAlt(WeaponAlt.FlameBall, aimAt);
            return true;
        }

        /// Host: Alt with the stream out: it breaks off at its tip into a ball.
        void HostFlameBall(Player p)
        {
            if (!IsFlameStream(p.Weapon.Id) || !p.FtOn || p.FtBallOn || p.FtLen < FtDetachMin || p.FtChain == null || p.Downed || State == MatchState.GameOver)
                return;
            p.FtBallOn = true;
            p.FtOn = false;
            p.FtBallPos = p.FtChain[FtSegs];
            p.FtBallVel = V2.Zero;
            p.FtBallDurF = FtBallDur;
            p.FtBall = (byte)FtBallDur;
            p.FtBallTouch.Clear();
            BroadcastFx(FxKind.Ring, p.FtBallPos, Defs.BulletColor(FtWaveKind(p.Weapon.Id)), FtBallR(p), 0.25f, Sfx.None);
        }

        /// Host: the ball follows your cursor while you hold Fire, touches, wears down, and bursts.
        void TickFtBall(Player p, bool hold, float dt)
        {
            V2 to = p.AimAt - p.FtBallPos;
            p.FtBallVel += (to * 40f - p.FtBallVel * 9f) * dt;
            p.FtBallVel = p.FtBallVel.LimitLength(FtBallSpeed * p.Stats.ShotSpeedMult);
            p.FtBallPos = ClampToArena(p.FtBallPos + p.FtBallVel * dt, 0f);
            p.FtBallDurF -= FtBallDrain * dt;
            float r = FtBallR(p), rate = (p.Weapon.Id == WeaponId.WaterGun ? 12f : p.Weapon.Id == WeaponId.GaleGun ? 14f : 18f) * p.Stats.DmgMult * ExtraMult(p);
            bool gale = p.Weapon.Id == WeaponId.GaleGun;
            ftGone.Clear();
            foreach (var kv in p.FtBallTouch)
                if (kv.Value - dt <= -FtBallTick)
                    ftGone.Add(kv.Key);
            foreach (int id in ftGone)
                p.FtBallTouch.Remove(id);
            ftKeys.Clear();
            ftKeys.AddRange(p.FtBallTouch.Keys);
            foreach (int id in ftKeys)
                p.FtBallTouch[id] -= dt;
            foreach (var e in AllFoes(by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                float d = e.Pos.DistanceTo(p.FtBallPos);
                if (gale && d < r * FtBallPullR && d > 1f && !Heavy(e) && !IceFrozen(e))
                    KnockEnemy(e, (p.FtBallPos - e.Pos) / d * FtBallPull * dt);  // the whirlwind drags them in
                if (d >= r + e.Radius)
                    continue;
                float left;
                if (p.FtBallTouch.TryGetValue(e.Id, out left) && left > 0f)
                    continue;
                p.FtBallTouch[e.Id] = FtBallTick;
                float dmg = rate * FtBallTick;
                V2 away = AwayFrom(e.Pos, p.FtBallPos, V2.FromAngle(p.Aim));
                WeaponHurt(e, dmg, p.Id);
                ModHit(e, p.Id, dmg, Defs.FireShot, away);
                FtElement(p, e, away, 0f);
                if (p.Weapon.Id == WeaponId.WaterGun && !Heavy(e))
                    KnockEnemy(e, away * 16f);  // the orb shoves what it rolls into
                p.FtBallDurF -= FtBallTouch;
                p.Run.ShotsHit++;
            }
            p.FtBall = (byte)Math.Max(0f, Math.Min(255f, (float)Math.Ceiling(p.FtBallDurF)));
            if (p.FtBallDurF <= 0f || !hold || !IsFlameStream(p.Weapon.Id))
                FtBallBurst(p);
        }

        readonly List<int> ftGone = new List<int>(), ftKeys = new List<int>();

        /// Host: the ball bursts.
        void FtBallBurst(Player p)
        {
            if (!p.FtBallOn)
                return;
            p.FtBallOn = false;
            p.FtBall = 0;
            p.FtCool = FtRelight;
            V2 at = p.FtBallPos;
            float r = FtBurstR(p), dmg = (p.Weapon.Id == WeaponId.Flamethrower ? 20f : 15f) * p.Stats.DmgMult * ExtraMult(p);
            bool any = false;
            foreach (var e in FoesInCircle(at, r, by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                any = true;
                V2 away = AwayFrom(e.Pos, at, V2.FromAngle(p.Aim));
                WeaponHurt(e, dmg, p.Id);
                ModHit(e, p.Id, dmg, Defs.FireShot, away);
                FtElement(p, e, away, 0f);
                if (p.Weapon.Id == WeaponId.WaterGun)
                    e.WetT = Math.Max(e.WetT, WaterGunWet);
                if (!Heavy(e) && !IceFrozen(e) && p.Weapon.Id != WeaponId.Flamethrower)
                    KnockEnemy(e, away * (p.Weapon.Id == WeaponId.GaleGun ? 80f : 40f));  // a gust throws them out, a splash shoves
            }
            MeleeHitRoomTurrets(dmg, (q, lr) => q.WithinReach(at, r + lr));  // room turrets in the burst (RoomTraps.cs)
            BroadcastFx(FxKind.FtBurst, at, new V2((float)p.Weapon.Id, p.Id), Defs.BulletColor(FtWaveKind(p.Weapon.Id)), r, 0.6f, Sfx.None);  // (its sound: each screen, FlameStreamLook.cs)
            if (p.Weapon.Id == WeaponId.WaterGun)
                BroadcastFx(FxKind.WwSplash, at, at, WwColor, r, WwSplashT, Sfx.None);
            if (any)
                p.Run.ShotsHit++;
        }

        /// Off when you put it away or go down: the stream stops and a ball bursts.
        void ClearFlameStream(Player p)
        {
            if (p.FtBallOn)
                FtBallBurst(p);
            p.FtOn = false;
            p.FtLen = 0f;
            p.FtHoldT = 0f;
        }

        /// Every screen: where to draw your own ball (it follows your cursor here, as the host's does, so it doesn't wait
        /// on snapshots); others' chase where the host has them.
        public void StepFtBallDisplay(float dt)
        {
            foreach (var p in Players.Values)
            {
                if (!p.FtBallOn)
                {
                    p.FtBallDisp = p.FtChain != null ? p.FtChain[FtSegs] : p.Pos;
                    p.FtBallDispVel = V2.Zero;
                    continue;
                }
                if (IsHost || p.Id != MyId)
                {
                    p.FtBallDisp += (p.FtBallPos - p.FtBallDisp) * Math.Min(1f, dt * 20f);
                    continue;
                }
                V2 to = p.AimAt - p.FtBallDisp;
                p.FtBallDispVel += (to * 40f - p.FtBallDispVel * 9f) * dt;
                p.FtBallDispVel = p.FtBallDispVel.LimitLength(FtBallSpeed * p.Stats.ShotSpeedMult);
                p.FtBallDisp += p.FtBallDispVel * dt;
                p.FtBallDisp += (p.FtBallPos - p.FtBallDisp) * Math.Min(1f, dt * 2f);  // (kept near the host's)
            }
        }

        // ---- the smart bot (BotBrain.cs, BotWeaponAlt.cs)

        /// The bot's trigger with a stream weapon: a ball out is held while there's something to drag it through; a lone
        /// regular enemy within a wave's range gets taps (a press of 4 ticks every FtBotTapGap s); anything else gets the
        /// stream held on it.
        public const float FtBotTapGap = 0.3f, FtBotTapDown = 0.07f;

        bool FlameBotFire(Player me, Enemy shootAt, bool firing)
        {
            if (me.FtBallOn)
                return shootAt != null && shootAt.Pos.CloserThan(me.Pos, FtReach(me) + 200f);  // keep holding: the ball follows the aim to it
            if (!firing || shootAt == null)
                return firing;
            bool lone = !shootAt.Def.IsBoss && EnemiesNear(shootAt.Pos, 130f) <= 1;
            bool inWave = shootAt.Pos.DistanceTo(me.Pos) <= FtMuzzleOut(me) + FtWaveRange(me.Weapon.Id) * 0.9f;
            if (lone && inWave && !me.FtOn)
                return MathX.Fmod(botClock, FtBotTapGap) < FtBotTapDown;  // taps: each press is let go well inside FtTap
            return true;
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): break the stream into a ball when it's on a pack (3 near its tip) or a boss.
        static bool FlameBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            if (!me.FtOn || me.FtBallOn || me.FtLen < 60f)
                return false;
            V2 tip = FtMuzzle(me, me.Pos, me.Aim) + V2.FromAngle(me.Aim) * me.FtLen;  // (the bot's own game has no chain: near enough)
            bool worth = v.ShootAt != null && v.ShootAt.Def.IsBoss || g.EnemiesNear(tip, 120f) >= 3;
            return g.Tap(worth, 3f);
        }

        // --- Network: the player's stream fields (SyncPlayer) ---

        void SyncFlameStream(NetSync s, Player p)
        {
            s.Bool(ref p.FtOn);
            s.Float(ref p.FtFacing);
            s.Float(ref p.FtLen);
            s.Bool(ref p.FtBallOn);
            s.Vec(ref p.FtBallPos);
            s.Byte(ref p.FtBall);
            s.Float(ref p.FtCool);
        }
    }
}
