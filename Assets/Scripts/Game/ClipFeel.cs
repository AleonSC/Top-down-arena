using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// How your own hits, shots and landings feel with the reworked weapons (Clipped) and the Tank Soldier's Barrier and Roar, as the owner's picked clips had it: the
    /// same numbers, in the same units (seconds of hit-stop, world px of camera). Every weapon's are in the tables here.
    ///   ClipBlow a hit-stop and a rattle: the camera shaken round fast (about 15 turns a second), gone in RattleTime. It runs
    ///            on real time, so it goes on while the picture holds (the held frame is moved: JoltHeld). Trauma (Juice.cs
    ///            Shake) can't do either: it drifts slowly, and stops with the picture.
    ///   Recoil   a shot's push on the camera, all there at once and gone in a moment.
    /// The Screen shake setting: Low is the clips' own, Full JoltFull times that, Off (and Reduced effects) none.
    public partial class ArenaApp
    {
        const float RattleTime = 0.22f, RattleSpin = 95f, JoltFull = 1.6f, JoltMost = 20f;  // (JoltMost: world px, all of them together)
        const float ClipHoldGap = 0.05f;  // between two hit-stops, so a crowd's hits don't run into one long freeze
        const float FreezeGap = 1f, FreezeBig = 0.06f;  // s between two small hit-stops, whatever they're from; one this long is a big hit's and always holds

        struct Jolt
        {
            public float T, Life, Px, Seed;
            public V2 Way;       // a recoil's (a rattle's: zero)
            public bool Square;  // a recoil dying away faster at first
        }

        readonly List<Jolt> jolts = new List<Jolt>();
        float clipGap, freezeGap;
        int freezeFrame = -1;
        V2 joltBase;  // this frame's shake in screen px, without the jolts

        static bool Clipped(WeaponId w)
        {
            switch (w)
            {
                case WeaponId.AcupunctureNeedles: case WeaponId.BloodLash:
                case WeaponId.BulwarkBarrier: case WeaponId.BurstSmg: case WeaponId.Censer: case WeaponId.DoubleBarrel: case WeaponId.EmbolusSpears: case WeaponId.FlakCannon: case WeaponId.GoreMortar: case WeaponId.GrenadeLauncher: case WeaponId.Halberd: case WeaponId.HoneybeeStaff: case WeaponId.Implosion: case WeaponId.Kusarigama: case WeaponId.LeechTendrils: case WeaponId.OutOfAmmo:
                case WeaponId.RadiantOrb: case WeaponId.Rapier: case WeaponId.RiotRepeater: case WeaponId.SanguineOrb: case WeaponId.Scattergun: case WeaponId.Shuriken: case WeaponId.SpiritFan: case WeaponId.TransfusionDarts: case WeaponId.TwinPistols: case WeaponId.TwinRifle: case WeaponId.Warhammer:
                    return true;
            }
            return false;
        }

        /// You hold one of them.
        bool ClippedNow => game.Me != null && game.Me.Weapon != null && Clipped(game.Me.Weapon.Id);

        // --- The camera ----------------------------------------------------------------------------------------------------------

        void ClipBlow(float hold, float px, float life = RattleTime)
        {
            ClipHold(hold);
            Rattle(px, life);
        }

        /// The picture holds for `seconds`; one that comes while it holds only makes up the longer of the two.
        void ClipHold(float seconds)
        {
            if (seconds > 0f && (clipGap <= 0f || holdT > 0f) && Freeze(seconds))
                clipGap = ClipHoldGap;
        }

        /// Every hit-stop goes through here (ClipHold; Hold, Juice.cs; ChargeCameraFx.cs): the game runs on under a held picture, so enemy shots jump ahead when it ends,
        /// and a run of them looks like lag. A small one holds only FreezeGap s after the last; a big hit's (FreezeBig, or `always`) whenever it comes. Of one frame's, the longest.
        /// False: not this one (its shake and sound play all the same).
        bool Freeze(float seconds, bool always = false)
        {
            if (fxReduced || !always && seconds < FreezeBig - 1e-4f && freezeGap > 0f && Time.frameCount != freezeFrame)
                return false;
            holdT = Mathf.Max(holdT, seconds);
            freezeGap = FreezeGap;
            freezeFrame = Time.frameCount;
            return true;
        }

        void Rattle(float px, float life = RattleTime) => AddJolt(new Jolt { Life = life, Px = px, Seed = Rnd(0f, MathX.Tau) });

        /// The picture is pushed `px` along `way`.
        void Recoil(V2 way, float px, float life, bool square = false) => AddJolt(new Jolt { Life = life, Px = px, Way = way, Square = square });

        void AddJolt(Jolt j)
        {
            if (fxShake == 0 || fxReduced || j.Px <= 0f || jolts.Count >= 32)
                return;
            j.Px *= fxShake == 1 ? 1f : JoltFull;
            jolts.Add(j);
        }

        void ClearJolts()
        {
            jolts.Clear();
            clipGap = freezeGap = 0f;
        }

        /// UpdateJuice, held picture or not: `realDt` s went by.
        void JoltStep(float realDt)
        {
            if (holdT <= 0f)
            {
                clipGap = Mathf.Max(0f, clipGap - realDt);
                freezeGap = Mathf.Max(0f, freezeGap - realDt);
            }
            for (int i = jolts.Count - 1; i >= 0; i--)
            {
                var j = jolts[i];
                j.T += realDt;
                if (j.T >= j.Life)
                    jolts.RemoveAt(i);
                else
                    jolts[i] = j;
            }
        }

        /// How far the picture is off now, in world px (y down, before the camera's turn).
        V2 JoltNow()
        {
            V2 at = V2.Zero;
            foreach (var j in jolts)
            {
                float left = 1f - j.T / j.Life;
                at += j.Way.IsZero ? V2.FromAngle(j.T * RattleSpin + j.Seed) * (j.Px * left) : j.Way * (j.Px * (j.Square ? left * left : left));
            }
            return at.LimitLength(JoltMost * (fxShake == 2 ? JoltFull : 1f));
        }

        /// ... in screen px (y up): as if the camera itself had moved, so it grows with the zoom and the tilt flattens it.
        V2 JoltPx()
        {
            if (jolts.Count == 0)
                return V2.Zero;
            V2 at = RotateView(JoltNow()) * (drawScale * (CamZoomed ? camZoom : 1f));
            return new V2(at.X, -at.Y * (In3D ? Mathf.Cos(tdTiltV * Mathf.Deg2Rad) : 1f));
        }

        /// BeginJuiceFrame, last: added to the frame's shake.
        void BeginJolts()
        {
            joltBase = new V2(shakeX, shakeY);
            V2 px = JoltPx();
            shakeX += px.X;
            shakeY += px.Y;
        }

        /// ReplayHeldFrame: the held 3D picture goes on rattling.
        void JoltHeld()
        {
            V2 px = JoltPx();
            pvShakeX = joltBase.X + px.X;
            pvShakeY = joltBase.Y + px.Y;
        }

        // --- The weapons: what each move does ------------------------------------------------------------------------------------

        /// FxKind.MeleeHit, your own: a hit of the Kusarigama's, the Bulwark Barrier's or the Warhammer's. False: another weapon's (MeleeWeightFeel).
        /// What strikes the floor rattles hit or not (KsFloor, BbSpiked), once: whichever comes first, the blow seen or the hit's word.
        bool ClipMelee()
        {
            var me = game.Me;
            if (me == null || me.Weapon == null)
                return false;
            if (me.Weapon.Id == WeaponId.Kusarigama)
            {
                switch (me.KusariMove)
                {
                    case Game.KusariBackhand: ClipBlow(0.03f, 2.5f); break;
                    case Game.KusariOut: ClipBlow(0.025f, 2.5f); break;
                    case Game.KusariSlam: FloorBlow(0.12f, 11f); break;
                    case Game.KusariChop: FloorBlow(0.1f, 8f); break;
                    case Game.KusariDragnet: ClipBlow(0.05f, 4f); ksNetted = juiceClock; break;
                    default: ClipBlow(0.04f, 2.5f); break;
                }
                return true;
            }
            if (me.Weapon.Id == WeaponId.BulwarkBarrier)
            {
                switch (BbStepNow())
                {
                    case 2: ClipBlow(0.05f, 3.5f); break;
                    case 3: FloorBlow(0.09f, 8f); break;
                    case 4: ClipBlow(0.12f, 9f); break;
                    case Game.BbBlastStep: break;  // (Repulse: with its blast)
                    default: ClipBlow(0.04f, 3f); break;
                }
                return true;
            }
            if (me.Weapon.Id == WeaponId.Warhammer || me.Weapon.Id == WeaponId.Halberd || me.Weapon.Id == WeaponId.Quarterstaff || me.Weapon.Id == WeaponId.Censer || me.Weapon.Id == WeaponId.Rapier || me.Weapon.Id == WeaponId.WindClash)
                return true;  // (with its own effects: ClipEffect)
            return false;
        }

        void FloorBlow(float hold, float px)
        {
            ClipHold(hold);
            if (juiceClock - floorAt < 0.3f)
                return;
            floorAt = juiceClock;
            Rattle(px);
        }

        float floorAt = -9f;
        float ksNetted = -9f;  // when your Dragnet last caught somebody

        /// Your own Kusarigama strikes the floor (KsNow): the Slam's ball, the Chop, the Dragnet's catch thrown at your feet.
        void KsFloor(byte move)
        {
            if (move == Game.KusariDragnet)
                ClipBlow(juiceClock - ksNetted < 1.2f ? 0.1f : 0f, 8f);
            else
                FloorBlow(0f, move == Game.KusariSlam ? 11f : 8f);
        }

        /// Your last Bulwark step (FxKind.BulwarkStep), 0 none.
        int BbStepNow()
        {
            var fx = BbLatest(FxKind.BulwarkStep, game.MyId, 10);
            return fx == null ? 0 : BbStepOf(fx);
        }

        /// Your own shield driven into the floor (BkNow).
        void BbSpiked() => FloorBlow(0f, 8f);

        /// Juice's new-effects pass (EffectFeel): the moves that send an effect of their own.
        void ClipEffect(Effect fx, Player me)
        {
            if (me == null)
                return;
            switch (fx.Kind)
            {
                case FxKind.BarrierBlast:
                    BpWentOff(fx);  // (Views/Models/BarrierPlates.cs)
                    if ((int)fx.Pos2.X == game.MyId)
                        ClipBlow(0.06f + 0.06f * Mathf.Clamp01(fx.Pos2.Y), 8f + 6f * Mathf.Clamp01(fx.Pos2.Y));
                    return;
                case FxKind.CoverToss:
                    if ((int)fx.Pos2.X == game.MyId)
                        ClipBlow(0.014f, 3.4f);  // somebody thrown by your cover (Views/Models/RampartMoves.cs)
                    return;
                case FxKind.BullHit:
                    if ((int)fx.Pos2.X == game.MyId)
                        DzBlow(Mathf.RoundToInt(fx.Pos2.Y));  // (Views/Models/BulldozeMoves.cs)
                    return;
                case FxKind.IronLion:
                    IlWentOff(fx);  // (Views/Models/IronLion.cs)
                    if (fx.Radius > 0f && (int)fx.Pos2.X == game.MyId)
                        ClipBlow(0.07f, 9f, 0.45f);
                    return;
                case FxKind.BulwarkBlock:
                    if ((int)fx.Pos2.X != game.MyId || (int)fx.Pos2.Y != 3)
                        return;
                    if (SameRgb(fx.Color, Game.BbGold))
                        ClipBlow(0.012f, 3f);  // a shot sent back
                    else if (BbStepNow() == 5)
                        ClipBlow(0.035f, 3f);  // the thrown shield
                    return;
                case FxKind.BulwarkRepulse:
                    if (Mathf.FloorToInt(fx.Radius / 1000f + 0.0001f) == game.MyId)
                        ClipBlow(0.09f, 9f);
                    return;
                case FxKind.CenserHit:
                    if ((int)fx.Pos2.X == game.MyId)
                        CnBlow(Mathf.RoundToInt(fx.Pos2.Y));  // (Views/Models/CenserMoves.cs)
                    return;
                case FxKind.LashHit:
                    if ((int)fx.Pos2.X == game.MyId)
                        BlBlow(Mathf.RoundToInt(fx.Pos2.Y));  // (Views/Models/LashMoves.cs)
                    return;
                case FxKind.LashRip:
                    if ((int)fx.Pos2.X == game.MyId)
                        ClipBlow(0.03f, 3f + fx.Pos2.Y);
                    return;
                case FxKind.Excalibur:
                    ExkFeel(fx);  // (Views/Models/ExcaliburMoves.cs)
                    return;
                case FxKind.FumaHit:
                    if ((int)fx.Pos2.X == game.MyId)
                        FumaBlow(Mathf.RoundToInt(fx.Pos2.Y));  // (Views/Models/FumaMoves.cs)
                    return;
                case FxKind.FumaBlow:
                    if ((int)fx.Pos2.X == game.MyId)
                        FumaGround(Mathf.RoundToInt(fx.Pos2.Y));
                    return;
                case FxKind.HalberdHit:
                    if ((int)fx.Pos2.X == game.MyId)
                        HbBlow(Mathf.RoundToInt(fx.Pos2.Y));  // (Views/Models/HalberdMoves.cs)
                    return;
                case FxKind.StaffHit:
                    if ((int)fx.Pos2.X == game.MyId)
                        QlBlow(Mathf.RoundToInt(fx.Pos2.Y));  // (Views/Models/StaffMoves.cs)
                    return;
                case FxKind.WindHit:
                    if ((int)fx.Pos2.X == game.MyId)
                        WgBlow(Mathf.RoundToInt(fx.Pos2.Y));  // (WindClashLook.cs)
                    return;
                case FxKind.RapierHit:
                    if ((int)fx.Pos2.X == game.MyId)
                        RpBlow(fx);  // (Views/Models/RapierMoves.cs)
                    return;
                case FxKind.EmbolusHit:
                    if (Mathf.RoundToInt(fx.Pos2.Y) / 100 == game.MyId)
                        EmFelt(Mathf.RoundToInt(fx.Pos2.Y) % 100);  // (EmbolusLook.cs)
                    return;
                case FxKind.HammerHit:
                    if (Mathf.RoundToInt(fx.Pos2.Y) / 100 == game.MyId)
                        ShBlow(Mathf.RoundToInt(fx.Pos2.Y) % 100);  // (Views/Models/StormMoves.cs)
                    return;
                case FxKind.HammerSwingHit:
                    if ((int)fx.Pos2.X != game.MyId)
                        return;
                    switch (Mathf.RoundToInt(fx.Pos2.Y))
                    {
                        case 1: ClipBlow(0.018f, 2f); break;
                        case 2: ClipBlow(0.07f, 5f); break;
                        case 3: break;  // (with the Slam itself, below)
                        case Game.HamBat: ClipBlow(0.15f, 9f); break;
                        default: ClipBlow(0.012f, 3.5f); break;  // the ball going through somebody
                    }
                    return;
                case FxKind.Jab:
                    if (IsHammerSlam(fx) && me.Weapon != null && me.Weapon.Id == WeaponId.Warhammer && me.Pos.DistanceTo(fx.Pos) < 44f)
                        FloorBlow(0.12f, 13f);  // your own Slam
                    return;
                case FxKind.SmgPop:
                    SgEffect(fx);  // the Burst SMG's (SmgMoves.cs)
                    return;
                case FxKind.AmmoHit:
                    if ((int)fx.Pos2.X == game.MyId)
                        AmmoBlow(Mathf.RoundToInt(fx.Pos2.Y), me);
                    return;
                case FxKind.AmmoSwat:
                    if (me.Weapon != null && me.Weapon.Id == WeaponId.OutOfAmmo && me.Pos.DistanceTo(fx.Pos) < Game.AmmoSwatReach * me.Stats.SwatReachMult + 40f)
                        Rattle(0.6f);
                    return;
                case FxKind.AmmoWave:
                    if (me.Pos.DistanceTo(fx.Pos) < 40f)
                        ClipBlow(0.11f, 10f);  // the Mincer flung open
                    return;
                case FxKind.NadeBlast:
                    if ((int)fx.Pos2.X == game.MyId)
                        NadeBlow((int)fx.Pos2.Y);
                    return;
                case FxKind.DragonBreath:
                    if ((int)fx.Radius == game.MyId)
                    {
                        dbHotAt = juiceClock;
                        Recoil(V2.FromAngle(me.Aim), DbPushPx * 0.2f, DbPushTime);  // (on top of the shot's own)
                    }
                    return;
            }
        }

        /// Your own Barrier's plates down round you, your fist in the floor.
        void BarrierLands() => ClipBlow(0.05f, 8f);

        /// Out of Ammo's blows (Core/OutOfAmmo.cs), and the Beanbag's (Core/RiotRepeater.cs) and Mag Dump's (Core/MagDump.cs), which bowl people over the same way.
        void AmmoBlow(int code, Player me)
        {
            switch (code)
            {
                case 1: ClipBlow(0.035f, 2.5f); break;
                case 2: case AmmoMotion.Pincer: ClipBlow(0.05f, 4f); break;
                case AmmoMotion.Carve: ClipBlow(0.018f, 2f); break;
                case AmmoMotion.Boot: ClipBlow(0.12f, 9f); break;
                case Game.AmmoFxBowl:
                    if (me.Weapon != null && me.Weapon.Id == WeaponId.RiotRepeater)
                        ClipBlow(0.03f, 5f);
                    else if (me.Weapon != null && me.Weapon.Id == WeaponId.BurstSmg)
                        OrbBlow(0f, 5f);  // (Mag Dump's boot)
                    else
                        ClipBlow(0.02f, 3f);
                    break;
                case Game.AmmoFxBag: ClipBlow(0.12f, 13f); break;
                default: ClipBlow(0.008f, 1.6f); break;  // a turn of the Mincer
            }
        }

        const float TwinPushRound = 1.1f, TwinPushLife = 0.06f, DbPushPx = 4f, DbPushTime = 0.12f, RiotPush = 0.7f, RiotPushTime = 0.06f, ScatPushPx = 9f, ScatPushTime = 0.3f, FlakPushPx = 9.9f, FlakPushTime = 0.3f, FlakRattle = 0.26f;

        /// Your own Twin Rifle: a round out along `dir`; `last`, one of the last burst's.
        void TwinRound(V2 dir, bool last) => Recoil(dir, TwinPushRound * (last ? 1.35f : 1.15f), TwinPushLife);

        /// ... the last burst starting (0), both magazines caught (1), and Blowback going off (2) and landing (3).
        void TwinBeat(int beat)
        {
            switch (beat)
            {
                case 0: Rattle(4f); break;
                case 1: ClipBlow(0.04f, 3f); break;
                case 2: ClipBlow(0.1f, 13f); break;
                case 3: ClipBlow(0.02f, 5f); break;
            }
        }

        /// Your own Twin Pistols: a round out of a hand along `dir`; `both`, one of the pair after the catch.
        void PistolShot(V2 dir, bool both) => Recoil(dir * -1f, both ? 2.6f : 0.9f, both ? 0.12f : 0.06f, true);

        /// ... Downpour leaving the floor (0) and coming down (1).
        void PistolBeat(int beat) => ClipBlow(beat == 0 ? 0f : 0.05f, beat == 0 ? 2f : 6f);

        /// Your own Double Barrel: a barrel, `kick` 1 (Both Barrels 1.8, and what they do to whoever's in front).
        void DbBlast(V2 dir, float kick)
        {
            Recoil(dir, DbPushPx * kick, DbPushTime);
            if (kick <= 1.5f)
                return;
            pelletAt = juiceClock;
            ClipBlow(0.11f, 13f);
        }

        /// ... the gun shut: on the snap, or by itself.
        void DbShut(bool snap)
        {
            if (snap)
                ClipBlow(0.05f, 2f);
            else
                ClipBlow(0.015f, 1f);
        }

        /// Your own Riot Repeater: a ball or a bag out.
        void RiotOut(V2 dir, bool bag) => Recoil(dir, RiotPush * (bag ? 5f : 2.6f), RiotPushTime);

        /// Your own Scattergun: blast `num` of Slamfire's six (0: Skeet's, and its grenade going off), kicking `kick`. The view is thrown back, not along.
        void ScatBlast(V2 dir, int num, float kick)
        {
            Recoil(dir * -1f, ScatPushPx * kick, ScatPushTime, true);
            if (num == 0)
                ClipBlow(0.11f, 9f);
            else
                ClipHold(num == Game.ScatBlasts ? 0.11f : 0.02f);
        }

        const float NadePushPx = 6f, NadePushTime = 0.3f;

        /// How hard the Grenade Launcher kicks: a grenade swung out low, or straight `up`.
        static float NadeKick(bool up) => up ? 0.9f : 1.1f;

        /// Your own Grenade Launcher: a shot. The view is thrown back.
        void NadeShot(V2 dir, bool up) => Recoil(dir * -1f, NadePushPx * NadeKick(up), NadePushTime, true);

        /// ... and one going off (Game.NadeSkip, ...).
        void NadeBlow(int kind)
        {
            switch (kind)
            {
                case Game.NadeSkip: ClipBlow(0.012f, 3f, 0.3f); break;
                case Game.NadeLast: ClipBlow(0.012f, 5f, 0.3f); break;
                case Game.NadeRain: ClipBlow(0.012f, 4f, 0.3f); break;
                case Game.NadeRainLast: ClipBlow(0.08f, 12f, 0.3f); break;
            }
        }

        /// FxKind.StarHit, your own: a skipping star's cut, or the Great Star going through someone under you (Game.StarHitRide).
        void StarFeel(int what)
        {
            if (what >= Game.StarHitRide)
                ClipBlow(0.028f, 3.6f);
            else
                ClipBlow(0.022f, 2.4f);
        }

        /// Your own Flak Cannon: a shell out along `dir` (`skip`), or one of Fire for Effect's up.
        void FlakOut(V2 dir, bool skip)
        {
            Recoil(dir, FlakPushPx, FlakPushTime, true);
            ClipHold(skip ? 0.03f : 0.02f);
        }

        /// FxKind.FlakBurst: yours holds the picture if it caught somebody; anybody's shakes a little when it's near.
        void FlakBurstFeel(Effect fx, Player me)
        {
            if (!In3D)
                FlakBurstParts(fx);
            int what = Mathf.RoundToInt(fx.Pos2.Y);
            if (what >= Game.FlakEffect)
            {
                Scorch(fx.Pos, fx.Radius * 1.4f);
                ripples.Add(new Ripple { Pos = fx.Pos, Power = fx.Radius / 110f });
            }
            if (me == null)
                return;
            if (Mathf.RoundToInt(fx.Pos2.X) != me.Id)
            {
                Shake(0.05f * Mathf.Clamp01(1.2f - me.Pos.DistanceTo(fx.Pos) / 500f) * fx.Radius / 60f);
                return;
            }
            bool hit = false;
            foreach (var e in game.Enemies.Values)
                hit |= e.Disp.DistanceTo(fx.Pos) < fx.Radius + e.Radius;
            float px = what == Game.FlakSkip ? 4f : what == Game.FlakSkipLast ? 6f : what == Game.FlakEffect ? 7f : 12f;
            if (hit)
                ClipHold(what == Game.FlakSkip ? 0.025f : what == Game.FlakSkipLast ? 0.05f : what == Game.FlakEffect ? 0.04f : 0.11f);
            Rattle(hit ? px : px * 0.5f, FlakRattle);
        }

        /// The Radiant Orb's and the Burst SMG's (their clips shook 0.6 as far as they said, a little longer).
        void OrbBlow(float hold, float px) => ClipBlow(hold, px * 0.6f, 0.25f);

        float dbHotAt = -9f, pelletAt = -9f;

        /// ShotsGone: a shot of yours ended in an enemy: the Riot Repeater's balls.
        void ClipShotHit(ShotSeen s)
        {
            if (s.Owner != game.MyId || s.Kind != Defs.RubberBall)
                return;
            if (s.Bounced)
                Rattle(1f);
            else
                ClipBlow(0.03f, 3f);
        }

        /// Flinch: your shots just hurt an enemy: the Double Barrel's pellets (they go on through, so no shot ends there), one blow a barrel.
        void ClipPellets()
        {
            var me = game.Me;
            if (me.Weapon == null || me.Weapon.Id != WeaponId.DoubleBarrel || juiceClock - pelletAt < 0.15f)
                return;
            pelletAt = juiceClock;
            if (juiceClock - dbHotAt < 0.4f)
                ClipBlow(0.05f, 4f);
            else
                ClipBlow(0.03f, 2.5f);
        }
    }
}
