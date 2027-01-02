using System.Collections.Generic;
using System;

namespace Arena
{
    /// The Tank Ninja's Fuma Shuriken (Docs/FumaRework.md): two stances, each a chain of four, and the switch between them is a move of its own.
    ///   Fire plays the next step of the stance you're in (Player.FumaStance; the step in Player.Combo's low 3 bits, as the Halberd):
    ///     Throw (0), into a crowd: Windmill Throw, Floor Ripsaw (throws them up), Split Stars (two halves, one round either side), Buzzsaw Drop (it digs in
    ///     ahead of you, drags everyone in and bursts). It cuts on the way out and again on the way back.
    ///     Orbit (1), for those round you: the star is on a wire, and the wire cuts too. Lash, Backlash the other way, Falling Wheel (slammed down ahead,
    ///     throwing them up) and the Cyclone (two widening laps, the last throws them out). Between moves it circles you, cutting what it passes, and small shots.
    ///     FumaChainWindow after a move without a press, the chain starts over (TwinBlades.cs runs Combo's clock).
    ///   Alt (one tap of the weapon-action key, Msg.WeaponDash WeaponAlt.FumaStance) changes stance with a move, each every FumaAltCd s:
    ///     Reel In, into Orbit: thrown out round behind them, and everyone inside its loop is hauled to your feet (FumaMotion.Ring).
    ///     Fling Off, into Throw: a fast circle, then everyone round you is kicked out into a crowd ahead (FumaMotion.Crowd) and the star goes out after them.
    ///     While that one cools down the stance changes without it. Heavies and bosses are hurt but not moved.
    ///   Raising the parry in Throw with the star out catches it into Orbit from where it is. In Orbit it's Reversal: the circle flips and spins faster for
    ///   a while, and everything in its ring is cut. With the Star Thief card a perfect parry there keeps the shot: it circles you as a small star, then flies
    ///   at whoever fired it.
    ///   Extra projectiles: another star each (up to FumaMaxStars). In Throw they fan out to the sides; in Orbit they share the circle, and each adds
    ///   FumaExtraMult to its moves' damage.
    ///   Where the star is comes from the move, a clock and an anchor (FumaPose): the host replicates those and cuts with them, and each screen runs its own copy
    ///   of the clock between snapshots (Game/FumaLook.cs). Each enemy struck is a FxKind.FumaHit, a blow on the ground a FumaBlow, one hauled in a FumaHaul.
    public partial class Game
    {
        /// Its entry (NinjaWeapons, Ninja.cs): its numbers, its place in the lobby and its text.
        static WeaponDef FumaShurikenDef() => new WeaponDef
        {
            Damage = 39f, FireInterval = 0.7f, BotRange = 280f,
            Id = WeaponId.FumaShuriken, Kit = Kit.Ninja, Role = Role.Tank, Choice = 2, Sound = Sfx.FumaThrow,
            Range = (g, p, w, x) => FumaReach * FumaThrowFar(p),
            BotAlt = FumaShurikenBotAlt,
            Name = "Fuma Shuriken",
            Desc = "Primary Fire: A giant star thrown in a chain of four, cutting everything out and back.\n\nAlternative Fire: Change stance with a move: Reel In hauls them to your feet and puts the star on a wire round you; Fling Off throws them back out.",
            ExtraDesc = "+1 shuriken (up to 4): thrown out to the side, or on the same wire for +25% damage",
        };

        /// Its upgrade card (NinjaCards, Ninja.cs).
        static UpgradeDef FumaShurikenCard() => new UpgradeDef { Kind = CardKind.WeaponMod, ShieldCard = true, Rarity = Rarity.Rare, Weapons = new[] { WeaponId.FumaShuriken }, MaxStacks = 1, Name = "Star Thief", Desc = "A perfect parry in the Fuma Shuriken's Orbit stance keeps the shot as a small star circling you (up to 5); they fly back at whoever fired them",
            Apply = s => s.StarThief = true };

        /// Another (NinjaCards, Ninja.cs).
        static UpgradeDef FumaShurikenCard2() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.FumaShuriken }, MaxStacks = 2, Name = "Long Loop", Desc = "The Fuma Shuriken's throws reach 20% farther, and its Orbit circle is 20% wider",
            Apply = s => { s.FumaLoopMult += 0.2f; s.FumaOrbitMult += 0.2f; } };

        public const float FumaOrbitR = 80f, FumaOmega = MathX.Tau / 0.75f, FumaOutTime = 0.3f, FumaStarR = 22f;  // the circle, its turn rate, how long it takes to get out to it, a star's cutting reach
        public const float FumaOrbitMult = 8f / 30f, FumaOrbitGap = 0.3f;  // a pass's damage against the weapon's own (39: 10.4 a pass); the gap between passes on one enemy
        public const float FumaReach = 312f, FumaBaseDmg = 39f;  // how far out the throws go; the weapon damage the moves' numbers are for
        public const float FumaChainWindow = 0.9f, FumaAltCd = 5f, FumaSwitchGap = 0.3f, FumaExtraMult = 0.25f, FumaFan = 18f * MathX.Pi / 180f;
        public const float FumaRevMult = 1f, FumaRevBoost = 1.5f, FumaRevTime = 2f, FumaRevCooldown = 1f, FumaRevIn = 25f, FumaRevOut = 50f;  // Reversal: damage, the speed-up and how long, its cooldown, the ring it cuts
        public const int FumaStealCap = 5;
        public const float FumaStealHold = 1.3f, FumaStealMult = 25f / 30f, FumaStealSpeed = 700f, FumaStealR = 46f;  // stolen shots: how long they circle, damage, speed back, their circle
        public const int FumaMaxStars = 4;
        public const byte FumaSlam = 0, FumaBurst = 1, FumaFall = 2, FumaKick = 3;  // FumaBlow's kinds: the Buzzsaw comes down, bursts; the Falling Wheel; Fling Off
        public static readonly string[] FumaStanceNames = { "Throw", "Orbit" };
        public static readonly Rgba FumaInk = new Rgba(0.62f, 0.5f, 1f), FumaHot = new Rgba(1f, 0.74f, 0.36f);

        const float FumaJoin = 0.16f;       // s a move takes to get the star from where it was onto its own path
        const float FumaFineStep = 0.006f;  // s of a move between two looks at what the star touches

        float fumaReelLocalCd, fumaFlingLocalCd;  // your own game: until Reel In and Fling Off are ready again

        static float FumaEase(float k) { k = MathX.Clamp01(k); return 1f - (1f - k) * (1f - k) * (1f - k); }

        /// The Orbit stance's circle for this player (Long Loop widens it).
        public static float FumaR(Player p) => FumaOrbitR * p.Stats.FumaOrbitMult;

        /// How far its throws go against the base: faster shots, Piercing Rounds and Long Loop.
        public static float FumaThrowFar(Player p) => p.Stats.ShotSpeedMult * PierceReach(p) * p.Stats.FumaLoopMult;

        static float FumaFar(Player p, FumaMotion.Move m) => m.Stance == 0 ? FumaThrowFar(p) : p.Stats.FumaOrbitMult;

        /// The orbit's base angle at a clock time (star 0, circling).
        public static float FumaBaseAng(Player p, float clock) => p.FumaAng0 + p.FumaSpin * (clock - p.FumaClk0);

        /// How far into its move it is at a clock time (s at the base fire rate).
        public static float FumaTime(Player p, float clock) => (clock - p.FumaMoveAt) * p.FumaRate;

        /// Star i of n is turned this much from where the move has the first: fanned out as it's thrown, spread round you on the wire.
        static float FumaSpread(FumaMotion.Move m, float t, int i, int n)
        {
            if (i == 0)
                return 0f;
            float ring = i * MathX.Tau / n, fan = (i + 1) / 2 * FumaFan * (i % 2 == 1 ? 1f : -1f);
            float k = m.Stance == m.To ? m.Stance : m.To == 1 ? FumaMotion.Ease(t, m.Turn, m.Home) : 1f - FumaMotion.Ease(t, 0.2f, m.Leave);
            return fan + (ring - fan) * k;
        }

        /// Where star i of n is at a clock time, from the player's centre; z: its height. The host cuts with it and every screen draws it.
        /// `lag`: from the player to where they were as the star left the hand (it flies out from there, and comes home to wherever they are).
        /// `other`: Split Stars' other half, which flies the mirrored way.
        public static V2 FumaPose(Player p, float clock, int i, int n, V2 lag, bool other, out float z)
        {
            var m = FumaMotion.Of(p.FumaMove);
            float t = m == null ? -1f : FumaTime(p, clock);
            if (m != null && m.To == 1 && t >= m.Len)  // (over: it circles on from where that left it, before the host has said so too)
            {
                z = 30f;
                return V2.FromAngle(FumaEndAng(p, m) + FumaEndSpin(p, m) * (t - m.Len) / p.FumaRate + i * MathX.Tau / Math.Max(1, n)) * FumaR(p);
            }
            if (m == null || t < 0f)
            {
                z = 30f;
                float out1 = FumaEase((clock - p.FumaOutAt) / FumaOutTime);
                return V2.FromAngle(FumaBaseAng(p, clock) + i * MathX.Tau / Math.Max(1, n)) * (p.FumaR0 + (FumaR(p) - p.FumaR0) * out1);
            }
            float join = 1f - FumaMotion.Ease(t, 0f, FumaJoin);
            V2 at;
            if (m.Stance == 1)
                at = FumaMotion.StarAt(m, t, FumaFar(p, m), p.FumaFromA * join, p.FumaFromR * join, out z);
            else
            {
                at = FumaMotion.StarAt(m, t, m.To == 1 && t > m.Turn ? FumaThrowFar(p) + (p.Stats.FumaOrbitMult - FumaThrowFar(p)) * FumaMotion.Ease(t, m.Turn, m.Home) : FumaThrowFar(p), 0f, 0f, out z);
                if (p.FumaFromR > 0f)
                    at += (V2.FromAngle(p.FumaFromA) * p.FumaFromR - at) * join;
            }
            if (other)
                at.Y = -at.Y;
            at = at.Rotated(p.FumaLashAim + FumaSpread(m, t, i, n));
            return m.Leave > 0f && t >= m.Leave ? at + lag * (1f - FumaMotion.Ease(t, m.Turn, m.Home)) : at;
        }

        /// Where round you a move leaves the star, and how fast it circles on from there.
        static float FumaEndAng(Player p, FumaMotion.Move m) => p.FumaLashAim + m.Star.At('y', 0, m.Len, 180f) * MathX.Pi / 180f;
        static float FumaEndSpin(Player p, FumaMotion.Move m) => FumaMotion.Way(m) == 0 ? p.FumaSpin : FumaMotion.Way(m) * Math.Abs(p.FumaSpin);

        public static V2 FumaPose(Player p, float clock, int i, int n) => FumaPose(p, clock, i, n, V2.Zero, false, out _);

        /// The star is out of the hand: circling, or on a move's path.
        public static bool FumaOut(Player p, float clock)
        {
            var m = FumaMotion.Of(p.FumaMove);
            if (m == null || m.Stance == 1 && m.To == 1)
                return p.FumaStance == 1;
            float t = FumaTime(p, clock);
            return p.FumaFromR > 0f && t < FumaJoin * 0.8f || m.Stance == 1 && t < m.Home || t >= m.Leave && (m.To == 1 || t < m.Home);
        }

        /// Where stolen star i circles, from the player's centre.
        public static V2 FumaMiniPose(Player p, float clock, int i) => V2.FromAngle(i * MathX.Tau / FumaStealCap + 2f * FumaOmega * clock) * FumaStealR;

        // --- Host -----------------------------------------------------------------------------------------------------

        V2 FumaLag(Player p) => p.FumaHomed ? p.FumaHome - p.Pos : V2.Zero;

        /// Where the star is now, from the player's centre (zero: in the hand).
        V2 FumaNow(Player p) => FumaOut(p, p.FumaClock) ? FumaPose(p, p.FumaClock, 0, 1, FumaLag(p), false, out _) : V2.Zero;

        /// Host: one press of Fire: the next step of the stance's chain.
        void FireFuma(Player p, float aim, float dmg)
        {
            int last = TwinBladesMotion.StepOf(p.Combo);
            int step = last >= 1 && last < 4 && p.ComboT > 0f ? last + 1 : 1;
            p.Combo = ((((p.Combo >> 3) + 1) & 31) << 3) | step;
            float dur = FumaPlay(p, FumaMotion.Of(FumaMotion.Step(p.FumaStance, step)), aim, p.Weapon.Damage / FumaBaseDmg * dmg, Math.Max(0.2f, FireRate(p)), FumaNow(p));
            p.FireCd = dur;
            p.ComboT = dur + FumaChainWindow;
            p.Run.ShotsFired++;
        }

        /// Host: a move starts with the star at `from` (from the player's centre; zero: in the hand). Returns how long it lasts.
        float FumaPlay(Player p, FumaMotion.Move m, float aim, float mult, float rate, V2 from)
        {
            p.FumaMove = (byte)m.Id;
            p.FumaMoveAt = p.FumaClock;
            p.FumaRate = rate;
            p.FumaLashAim = aim;
            p.FumaMult = mult * (m.Stance == 1 ? 1f + FumaExtraMult * (Math.Max(1, (int)p.FumaStars) - 1) : 1f);
            p.FumaFromA = from.IsZero ? 0f : MathX.WrapPi(from.Angle - aim);
            p.FumaFromR = from.Length;
            p.FumaHomed = false;
            p.FumaPass = -1;
            p.FumaCut.Clear();
            if (m.Stance == 1)  // (onto the move's own circle, the way it goes round if it can)
            {
                float far = FumaFar(p, m);
                V2 start = FumaMotion.StarAt(m, 0f, far, 0f, 0f, out _);
                float turn = MathX.WrapPi(p.FumaFromA - start.Angle), lead = MathX.Pi / 3f;
                int way = FumaMotion.Way(m);
                if (way * turn > lead)
                    turn -= way * MathX.Tau;
                p.FumaFromA = turn;
                p.FumaFromR -= start.Length;
            }
            BroadcastSound(m.Sound);
            return m.Len / rate;
        }

        /// The star circles on from `rel` (from the player's centre), easing out (or in) to its circle.
        void FumaCircle(Player p, V2 rel)
        {
            if (p.FumaStance != 1)
                p.FumaSpin = FumaOmega;
            p.FumaStance = 1;
            p.FumaMove = 0;
            p.FumaAng0 = rel.IsZero ? p.Aim : rel.Angle;
            p.FumaClk0 = p.FumaOutAt = p.FumaClock;
            p.FumaR0 = rel.Length;
            p.FumaCut.Clear();
        }

        /// A move is over: the star circles on from where that left it, the way it was going, or is back in the hand.
        void FumaEnd(Player p, FumaMotion.Move m)
        {
            if (m.To == 1)
            {
                float spin = FumaEndSpin(p, m);
                FumaCircle(p, V2.FromAngle(FumaEndAng(p, m)) * FumaR(p));
                p.FumaClk0 = p.FumaMoveAt + m.Len / p.FumaRate;
                p.FumaSpin = spin;
            }
            p.FumaMove = 0;
            p.FumaCut.Clear();
        }

        /// Host: the weapon-action key: the other stance, by Reel In or Fling Off if it's ready.
        void HostFumaSwitch(Player p)
        {
            if (p.Weapon.Id != WeaponId.FumaShuriken || p.Downed || p.StunT > 0f || p.SwallowT > 0f || p.ParryActive || p.FumaSwitchCd > 0f || State == MatchState.GameOver)
                return;
            bool reel = p.FumaStance == 0, ready = (reel ? p.FumaReelCd : p.FumaFlingCd) <= 0f;
            V2 from = FumaNow(p);
            p.Combo &= ~7;
            p.ComboT = 0f;
            p.TapQueued = false;
            p.FumaSwitchCd = FumaSwitchGap - 0.05f;  // (slack for a guest's trip, which keeps the real cooldowns)
            if (!reel)
                ReleaseFumaMinis(p);
            if (!ready)
            {
                if (reel)
                    FumaCircle(p, from);
                p.FumaStance = (byte)(reel ? 1 : 0);
                p.FumaMove = 0;
                p.FireCd = 0.15f;
                BroadcastSound(reel ? Sfx.FumaThrow : Sfx.FumaCatch);
                return;
            }
            if (reel) p.FumaReelCd = FumaAltCd - 0.05f;
            else p.FumaFlingCd = FumaAltCd - 0.05f;
            float dur = FumaPlay(p, FumaMotion.Of(reel ? FumaMove.ReelIn : FumaMove.FlingOff), p.Aim, p.Weapon.Damage / FumaBaseDmg * p.Stats.DmgMult, 1f, from);
            if (reel)
                p.FumaSpin = FumaOmega;
            p.FumaStance = (byte)(reel ? 1 : 0);
            p.FireCd = dur;
            p.FumaSwitchCd = dur - 0.05f;
        }

        /// Raising the parry with the Fuma Shuriken: in the Throw stance a star in flight is caught into orbit; in the Orbit stance it's Reversal.
        void FumaParry(Player p)
        {
            V2 at = FumaNow(p);
            p.Combo &= ~7;  // back to the chain's first step; what it was in the middle of is off
            p.ComboT = 0f;
            p.FireCd = 0f;
            if (p.FumaStance == 0)
            {
                p.FumaMove = 0;
                if (at.IsZero)
                    return;
                FumaCircle(p, at);
                p.FumaRevCd = Math.Max(p.FumaRevCd, FumaOutTime);
                p.FireCd = 0.2f;
                BroadcastFx(FxKind.Ring, p.Pos + at, FumaHot, 30f, 0.25f, Sfx.FumaCatch);
                return;
            }
            if (p.FumaMove != 0)
                FumaCircle(p, at);
            if (p.FumaRevCd > 0f)
                return;
            float sign = p.FumaSpin >= 0f ? -1f : 1f;
            FumaAnchor(p, sign * FumaOmega * FumaRevBoost);
            p.FumaFastT = FumaRevTime;
            p.FumaRevCd = FumaRevCooldown;
            p.FumaCut.Clear();
            float dmg = p.Weapon.Damage * p.Stats.DmgMult * FumaRevMult;
            foreach (var e in AllFoes(by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                float d = e.Pos.DistanceTo(p.Pos);
                if (d - e.Radius > FumaR(p) + FumaRevOut || d + e.Radius < FumaR(p) - FumaRevIn)
                    continue;
                FumaHit(p, e, dmg);
            }
            BroadcastFx(FxKind.Ring, p.Pos, FumaHot, FumaR(p) + FumaRevOut, 0.35f, Sfx.FumaCyclone);
            BroadcastFx(FxKind.Ring, p.Pos, FumaInk, FumaR(p), 0.3f, Sfx.None);
        }

        /// The orbit turns at a new rate from here on, carrying on from where it is now.
        static void FumaAnchor(Player p, float spin)
        {
            p.FumaAng0 = MathX.Fmod(FumaBaseAng(p, p.FumaClock), MathX.Tau);
            p.FumaClk0 = p.FumaClock;
            p.FumaSpin = spin;
        }

        /// A perfect parry in the Orbit stance keeps the shot as a small star (instead of a needle). False: send it back as usual.
        bool FumaSteal(Player p, Bullet b)
        {
            if (p.Weapon.Id != WeaponId.FumaShuriken || !p.Stats.StarThief || p.FumaStance != 1 || p.FumaMinis >= FumaStealCap || b.Kind == Defs.StunShot || b.Kind == Defs.TaserBolt || b.Kind == Defs.StingBolt)
                return false;
            p.FumaMiniFrom.Add(b.Shooter);
            p.FumaMinis = (byte)p.FumaMiniFrom.Count;
            p.FumaMiniAt = p.FumaClock;
            return true;
        }

        /// The stolen stars fly back at whoever fired them (or the nearest enemy, or straight ahead).
        void ReleaseFumaMinis(Player p)
        {
            for (int i = 0; i < p.FumaMiniFrom.Count; i++)
            {
                V2 from = p.Pos + FumaMiniPose(p, p.FumaClock, i);
                Enemy e;
                if (!TryFoe(p.FumaMiniFrom[i], out e) || !Targetable(e))
                    e = NearestEnemy(from, by: p.Id);
                V2 dir = e != null ? (e.Pos - from).Normalized() : V2.FromAngle(p.Aim);
                var b = SpawnBullet(Defs.StarShot, from, dir * FumaStealSpeed, 0f, 1.1f, p.Weapon.Damage * p.Stats.DmgMult * FumaStealMult, p.Id);
                b.Pierce = 0;
            }
            if (p.FumaMiniFrom.Count > 0)
                BroadcastSound(Sfx.FumaLash);
            p.FumaMiniFrom.Clear();
            p.FumaMinis = 0;
        }

        /// Cut `e`. False: a shield took it.
        bool FumaHit(Player p, Enemy e, float dmg)
        {
            if (BlocksShot(e, p.Pos))
            {
                WearShield(e, dmg);
                return false;
            }
            dmg *= NinjaHitMult(p.Id, Defs.FumaStar, e);
            p.Run.ShotsHit++;
            WeaponHurt(e, dmg, p.Id);
            V2 rel = e.Pos - p.Pos;
            ModHit(e, p.Id, dmg, Defs.FumaStar, rel.IsZero ? V2.FromAngle(p.Aim) : rel.Normalized());
            BroadcastFx(FxKind.Spark, e.Pos - rel.Normalized() * e.Radius, new Rgba(1f, 1f, 1f), 8f, 0.15f, Sfx.None);
            return true;
        }

        /// A move's hit: cut, pushed by `go`, `up` px off its feet, stunned; and a mark on it, the move's first harder than the rest. Heavies and bosses stand.
        void FumaStrike(Player p, Enemy e, float dmg, V2 go, float up, float stun)
        {
            if (!FumaHit(p, e, dmg * p.FumaMult))
                return;
            bool first = p.FumaMarks++ == 0;
            if (p.FumaMarks <= 6)
                BroadcastFx(FxKind.FumaHit, e.Pos, new V2(p.Id, p.FumaMove + (first ? 0 : 20)), p.FumaMove >= (int)FumaMove.Lash ? FumaHot : FumaInk, go.IsZero ? (e.Pos - p.Pos).Angle : go.Angle, 0.5f, Sfx.None);
            if (e.Hp <= 0f)
                return;
            if (StaysDown(e))
            {
                RockBack(e, go);
                return;
            }
            if (stun > 0f)
                Stun(e, stun);
            KnockEnemy(e, go);
            if (up > 0f)
                Launch(e, HbAir(up), e.Stand == null);
        }

        /// The star, between two looks at it: everyone it (or the wire to it) has got to is cut, once a pass.
        void FumaSaw(Player p, FumaMotion.Pass s, int i, V2 from, V2 to, V2 hand)
        {
            V2 go = (to - from).Normalized();
            foreach (var e in AllFoes(by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                int key = e.Id * FumaMaxStars + (s.Wire ? 0 : i);
                if (p.FumaCut.ContainsKey(key))
                    continue;
                bool got = FumaNear(e.Pos, from, to, 0f) < e.Radius + s.Reach || s.Wire && FumaNear(e.Pos, hand, to, 0.2f) < e.Radius;
                if (!got)
                    continue;
                p.FumaCut[key] = p.FumaClock;
                V2 away = AwayFrom(e.Pos, p.Pos, go);
                FumaStrike(p, e, s.Dmg, s.Wire ? away * s.Push + go * (s.Push * 0.4f) : go * s.Push, s.Up, s.Stun);
            }
        }

        /// How near `at` is to the line from `a` to `b`, from `k0` of the way along it.
        static float FumaNear(V2 at, V2 a, V2 b, float k0)
        {
            V2 l = b - a;
            float len = l.LengthSq, k = len < 0.01f ? 1f : Math.Max(k0, Math.Min(1f, Dot(at - a, l) / len));
            return at.DistanceTo(a + l * k);
        }

        /// A blow all round `at`: hurt and thrown out from it.
        void FumaLand(Player p, FumaMotion.Blow b, V2 at, int kind)
        {
            p.FumaMarks = 0;
            foreach (var e in AllFoes(by: p.Id))
                if (Targetable(e) && e.Pos.DistanceTo(at) < b.Reach + e.Radius)
                    FumaStrike(p, e, b.Dmg, AwayFrom(e.Pos, at, V2.FromAngle(p.Aim)) * b.Push, b.Up, b.Stun);
            BroadcastFx(FxKind.FumaBlow, at, new V2(p.Id, kind), kind == FumaFall ? FumaHot : FumaInk, b.Reach, 1.2f, kind == FumaBurst ? Sfx.FumaBurst : Sfx.FumaSlam);
        }

        /// The Buzzsaw turning in the floor at `at`: everyone near is cut and dragged in to it.
        void FumaGrind(Player p, V2 at)
        {
            foreach (var e in AllFoes(by: p.Id))
            {
                V2 rel = at - e.Pos;
                if (!Targetable(e) || rel.Length > FumaMotion.GrindReach + e.Radius)
                    continue;
                FumaStrike(p, e, FumaMotion.GrindDmg, rel * (rel.Length > 26f ? 0.3f : 0f), 0f, 0.2f);
            }
        }

        /// Reel In's wire drawn tight: everyone inside the star's loop is hauled in to a ring round you.
        void FumaHaulIn(Player p)
        {
            V2 dir = V2.FromAngle(p.FumaLashAim), side = dir.Orthogonal();
            float far = FumaThrowFar(p);
            var got = new System.Collections.Generic.List<Enemy>();
            foreach (var e in AllFoes(by: p.Id))
            {
                V2 rel = e.Pos - p.Pos;
                float x = Dot(rel, dir), y = Dot(rel, side);
                if (Targetable(e) && x > -e.Radius && x < FumaMotion.HaulReach * far + e.Radius && Math.Abs(y) < FumaMotion.HaulHalf * far + e.Radius)
                    got.Add(e);
            }
            FumaPlace(p, got, FumaMotion.Ring, p.Stats.FumaOrbitMult, FumaMotion.HaulDmg, FumaMotion.HaulUp, FumaMotion.HaulStun, true);
            BroadcastSound(Sfx.FumaReel);
        }

        /// Fling Off's kick: everyone round you is thrown into a crowd ahead.
        void FumaBlast(Player p)
        {
            var got = new System.Collections.Generic.List<Enemy>();
            foreach (var e in AllFoes(by: p.Id))
                if (Targetable(e) && e.Pos.DistanceTo(p.Pos) < FumaMotion.BlastReach * p.Stats.FumaOrbitMult + e.Radius)
                    got.Add(e);
            FumaPlace(p, got, FumaMotion.Crowd, 1f, FumaMotion.BlastDmg, FumaMotion.BlastUp, FumaMotion.BlastStun, false);
            BroadcastFx(FxKind.FumaBlow, p.Pos, new V2(p.Id, FumaKick), FumaHot, FumaMotion.BlastReach * p.Stats.FumaOrbitMult, 1.2f, Sfx.FumaSlam);
        }

        /// Each of them is struck and slides to the nearest free spot (from `p`, by the move's aim), on its own side if it can. More than there are spots: another row further out.
        void FumaPlace(Player p, System.Collections.Generic.List<Enemy> got, V2[] spots, float far, float dmg, float up, float stun, bool haul)
        {
            p.FumaMarks = 0;
            V2 dir = V2.FromAngle(p.FumaLashAim), side = dir.Orthogonal();
            got.Sort((a, b) => a.Pos.DistanceSq(p.Pos).CompareTo(b.Pos.DistanceSq(p.Pos)));
            int used = 0, row = 0, all = (1 << spots.Length) - 1;
            foreach (var e in got)
            {
                if (StaysDown(e))
                {
                    FumaStrike(p, e, dmg, V2.Zero, 0f, 0f);
                    RockBack(e, AwayFrom(e.Pos, p.Pos, dir) * (haul ? -RockHaul : RockHaul));
                    continue;
                }
                if (used == all)
                {
                    used = 0;
                    row++;
                }
                V2 rel = e.Pos - p.Pos, was = e.Pos;
                float x = Dot(rel, dir), y = Dot(rel, side), near = float.MaxValue;
                int best = 0;
                for (int i = 0; i < spots.Length; i++)
                {
                    float d = new V2(spots[i].X - x, spots[i].Y - y).Length + (y * spots[i].Y < 0f ? 60f : 0f);
                    if ((used >> i & 1) == 0 && d < near)
                    {
                        near = d;
                        best = i;
                    }
                }
                used |= 1 << best;
                V2 q = spots[best] * (far * (1f + 0.3f * row)), to = ClampToArena(p.Pos + dir * q.X + side * q.Y, e.Radius);
                e.KnockLeft = V2.Zero;
                e.ImpactBy = 0;
                FumaStrike(p, e, dmg, to - e.Pos, up, stun);
                if (haul)
                    BroadcastFx(FxKind.FumaHaul, was, to, FumaHot, p.Id, 0.5f, Sfx.None);
            }
        }

        /// Host: a move under way, from `t0` to `t1` s into it.
        void FumaRun(Player p, FumaMotion.Move m, float t0, float t1)
        {
            int n = Math.Max(1, (int)p.FumaStars), steps = Math.Max(1, (int)Math.Ceiling((t1 - t0) / FumaFineStep));
            bool can = p.StunT <= 0f && p.SwallowT <= 0f;
            for (int k = 1; k <= steps; k++)
            {
                float a = t0 + (t1 - t0) * (k - 1) / steps, b = t0 + (t1 - t0) * k / steps;
                if (m.Leave > 0f && b >= m.Leave && !p.FumaHomed)
                {
                    p.FumaHome = p.Pos;
                    p.FumaHomed = true;
                }
                if (!can)
                    continue;
                float ca = p.FumaMoveAt + a / p.FumaRate, cb = p.FumaMoveAt + b / p.FumaRate;
                int pass = -1;
                for (int j = 0; j < m.Passes.Length; j++)
                    if (b > m.Passes[j].From && b <= m.Passes[j].To)
                        pass = j;
                if (pass >= 0 && pass != p.FumaPass)
                {
                    p.FumaPass = pass;
                    p.FumaMarks = 0;
                    p.FumaCut.Clear();
                }
                V2 lag = FumaLag(p);
                for (int i = 0; i < n; i++)
                    for (int half = 0; half < (m.Id == FumaMove.Split ? 2 : 1); half++)
                    {
                        V2 from = p.Pos + FumaPose(p, ca, i, n, lag, half == 1, out _), to = p.Pos + FumaPose(p, cb, i, n, lag, half == 1, out _);
                        if (p.FumaStance == 1 && (m.Stance == 1 || b > m.Turn))
                            FumaSlice(to);
                        if (pass >= 0)
                            FumaSaw(p, m.Passes[pass], i, from, to, p.Pos);
                        for (int j = 0; j < m.Blows.Length; j++)
                            if (a < m.Blows[j].At && b >= m.Blows[j].At)
                                FumaLand(p, m.Blows[j], to, m.Id == FumaMove.Wheel ? FumaFall : j == 0 ? FumaSlam : FumaBurst);
                        if (m.Id == FumaMove.Buzzsaw)
                            for (float g = FumaMotion.GrindFrom; g < FumaMotion.GrindTo; g += FumaMotion.GrindEvery)
                                if (a < g && b >= g)
                                    FumaGrind(p, to);
                    }
                if (m.Id == FumaMove.ReelIn && a < FumaMotion.HaulAt && b >= FumaMotion.HaulAt)
                    FumaHaulIn(p);
                if (m.Id == FumaMove.FlingOff && a < FumaMotion.BlastAt && b >= FumaMotion.BlastAt)
                    FumaBlast(p);
            }
        }

        /// On the wire the star slices small enemy bullets out of the air (Knight.cs).
        void FumaSlice(V2 at)
        {
            int before = Bullets.Count;
            CutBulletsInCircle(at, FumaStarR);
            if (Bullets.Count < before)
                BroadcastFx(FxKind.Spark, at, FumaHot, 10f, 0.15f, Sfx.None);
        }

        /// Host, every tick: the clock, the move under way, Reversal's speed-up wearing off, the circling stars cutting, stolen stars flying back.
        void TickFuma(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.FumaSwitchCd = Math.Max(0f, p.FumaSwitchCd - dt);
                p.FumaReelCd = Math.Max(0f, p.FumaReelCd - dt);
                p.FumaFlingCd = Math.Max(0f, p.FumaFlingCd - dt);
                p.FumaRevCd = Math.Max(0f, p.FumaRevCd - dt);
                if (p.Weapon.Id != WeaponId.FumaShuriken || p.Downed || State == MatchState.GameOver)
                {
                    p.FumaMiniFrom.Clear();
                    p.FumaMinis = p.FumaStance = p.FumaMove = 0;
                    continue;
                }
                p.FumaStars = (byte)Math.Min(FumaMaxStars, 1 + ExtraShots(p));
                float was = p.FumaClock;
                p.FumaClock += dt;
                var m = FumaMotion.Of(p.FumaMove);
                if (m != null)
                {
                    float t0 = FumaTime(p, was), t1 = FumaTime(p, p.FumaClock);
                    FumaRun(p, m, t0, Math.Min(t1, m.Len));
                    if (t1 >= m.Len && p.FumaMove == (byte)m.Id)
                        FumaEnd(p, m);
                }
                if (p.FumaStance != 1)
                    continue;
                if (p.FumaFastT > 0f && (p.FumaFastT -= dt) <= 0f)
                    FumaAnchor(p, Math.Sign(p.FumaSpin) * FumaOmega);
                if (p.FumaMinis > 0 && p.FumaClock - p.FumaMiniAt >= FumaStealHold)
                    ReleaseFumaMinis(p);
                if (p.FumaMove != 0 || p.StunT > 0f || p.SwallowT > 0f)
                    continue;
                float orbitDmg = p.Weapon.Damage * p.Stats.DmgMult * FumaOrbitMult;
                for (int i = 0; i < p.FumaStars; i++)
                {
                    V2 at = p.Pos + FumaPose(p, p.FumaClock, i, p.FumaStars);
                    FumaSlice(at);
                    foreach (var e in AllFoes(by: p.Id))
                    {
                        if (!Targetable(e))
                            continue;
                        float reach = e.Radius + FumaStarR;
                        if (e.Pos.DistanceSq(at) > reach * reach)
                            continue;
                        float last;
                        if (p.FumaCut.TryGetValue(e.Id, out last) && p.FumaClock - last < FumaOrbitGap)
                            continue;
                        p.FumaCut[e.Id] = p.FumaClock;
                        FumaHit(p, e, orbitDmg);
                    }
                }
            }
        }

        // --- Your own game ------------------------------------------------------------------------------------------------

        /// Your own game: the weapon-action key with the Fuma Shuriken.
        void LocalFumaSwitch(Player me, V2 aimAt)
        {
            bool reel = me.FumaStance == 0, ready = (reel ? fumaReelLocalCd : fumaFlingLocalCd) <= 0f;
            fumaSwitchLocalCd = ready ? FumaMotion.Of(reel ? FumaMove.ReelIn : FumaMove.FlingOff).Len : FumaSwitchGap;
            if (ready && reel) fumaReelLocalCd = FumaAltCd;
            else if (ready) fumaFlingLocalCd = FumaAltCd;
            if (IsHost)
            {
                HostWeaponDash(MyId, WeaponAlt.FumaStance, aimAt);
                return;
            }
            var w = Proto.Begin(Msg.WeaponDash);
            w.Write(WeaponAlt.FumaStance);
            w.Write(aimAt);
            session.SendToHost(Proto.End(w));
        }

        /// Your own game: until the switch's next move (Reel In or Fling Off) is ready, s.
        public float FumaAltLocalCd(Player me) => me.FumaStance == 0 ? fumaReelLocalCd : fumaFlingLocalCd;

        // --- Network: the player's Fuma Shuriken fields (SyncPlayer) ---

        void SyncFumaOrbit(NetSync s, Player p)
        {
            s.Byte(ref p.FumaStance);  // the Fuma Shuriken's stance, and its move
            s.Byte(ref p.FumaMove);
            if (p.FumaStance == 0 && p.FumaMove == 0)  // (both ends have read those first, so they agree)
                return;
            s.Byte(ref p.FumaStars);
            s.Byte(ref p.FumaMinis);
            s.Float(ref p.FumaClock);
            s.Float(ref p.FumaAng0);
            s.Float(ref p.FumaClk0);
            s.Float(ref p.FumaSpin);
            s.Float(ref p.FumaR0);
            s.Float(ref p.FumaOutAt);
            s.Float(ref p.FumaMoveAt);
            s.Float(ref p.FumaRate);
            s.Float(ref p.FumaLashAim);
            s.Float(ref p.FumaFromA);
            s.Float(ref p.FumaFromR);
            s.Float(ref p.FumaMiniAt);
        }
    }
}
