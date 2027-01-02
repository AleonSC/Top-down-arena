using System;
using System.Collections.Generic;

namespace Arena
{
    /// Out of Ammo (the Twin Rifle's second variant, Variants window tier II; Choice 4; Docs/OutOfAmmoRework.md). Two sets of arms: your own hold a knife, and
    /// two more on your shoulders the rifles, which don't shoot any more.
    ///  - Fire: Pin and Carve, a string of five beats run while Fire is held (Player.AmmoMove 1-5, AmmoMotion): Cross Cut with the knife, Rifle Jab with the
    ///    right rifle, Pincer (both rifles shut on the nearest enemy in front and lift it: Player.AmmoGrab), Carve (four cuts while they hold it) and Boot
    ///    (it's kicked AmmoKickFar px, bowling over whoever it runs into). Once the rifles have someone the string goes on to the Boot by itself.
    ///    Letting go of Fire otherwise ends it after the beat it's in; AmmoChainGap later it starts over. Heavies, bosses, what never moves and
    ///    other players take the damage but aren't lifted or kicked (Skewerable). A stun, a parry, going down or Alt lets go of who's held.
    ///  - Swat: each rifle, by itself, knocks the nearest enemy bullet within reach out of the air, then takes AmmoSwatCd to recover.
    ///  - Alt (Msg.WeaponDash, WeaponAlt.Spin): the Mincer. For AmmoSpinTime you whirl with everything held out (walk it into them): a hit on
    ///    everyone round you every AmmoSpinTick, every enemy bullet in reach batted away, and as it stops the arms are flung open: a last
    ///    blow that shoves (AmmoLastDamage, AmmoLastKnock). Then AmmoSpinCd.
    /// Replicated: AmmoMove/AmmoSeq (the look restarts its clock when the Seq rises), AmmoGrab, SwatSeqL/R and SwatAngL/R, AmmoSpin.
    /// The effects FxKind.AmmoHit, AmmoSwat and AmmoWave, the moves and who's held are drawn in Game/Views/Models/AmmoMoves.cs.
    public static class AmmoMotion
    {
        // Pin and Carve, a value a beat: Cross Cut, Rifle Jab, Pincer, Carve, Boot
        public static readonly float[] From = { 0f, 0.30f, 0.56f, 0.80f, 1.34f };         // s into the string each begins (one clip plays through them all)
        public static readonly float[] Total = { 0.30f, 0.26f, 0.24f, 0.54f, 0.41f };     // how long each is
        public static readonly float[][] Hits = { new[] { 0.185f }, new[] { 0.14f }, new[] { 0.18f }, new[] { 0.06f, 0.18f, 0.30f, 0.42f }, new[] { 0.21f } };  // s into the beat it lands
        public static readonly float[] Damage = { 12f, 14f, 10f, 7f, 26f };               // each time it lands
        public static readonly float[] Cone = { 1.0f, 0.6f, 0.9f, 1.0f, 0.7f };           // radians either side of the way you face
        public static readonly float[] Reach = { 84f, 96f, 88f, 84f, 92f };
        public static readonly float[] Knock = { 8f, 16f, 0f, 3f, 40f };                  // px (the one who's kicked: Game.AmmoKickFar)
        public static readonly float[] StepIn = { 10f, 10f, 0f, 18f, 8f }, StepAt = { 0.1f, 0.06f, 0f, 0f, 0.1f }, StepTime = { 0.08f, 0.08f, 0.08f, 0.09f, 0.1f };  // px you move in (your own game), from when, for how long
        public const int Pincer = 3, Carve = 4, Boot = 5;
    }

    public partial class Game
    {
        /// Its entry (SoldierWeapons, Soldier.cs): its numbers, its place in the lobby and its text.
        static WeaponDef OutOfAmmoDef() => new WeaponDef
        {
            Damage = 12f, FireInterval = 0.5f, Reach = 80f,
            Id = WeaponId.OutOfAmmo, Kit = Kit.Soldier, Role = Role.Dps, Choice = 5, Variant = true, Sound = Sfx.SwingLight,
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => { if (p.AmmoMove == 0) g.AmmoStart(p); },
            Range = (g, p, w, x) => p.Def.BodyR + AmmoReach,
            BotAlt = OutOfAmmoBotAlt,
            Name = "Out of Ammo",
            Desc = "Primary Fire: Cut, pin an enemy between your empty rifles, carve it and kick it into the rest. Each rifle swats bullets by itself.\n\nAlternative Fire: Spin through them, swatting every bullet, and throw them out.",
            ExtraDesc = "+50% damage on every strike and spin tick",
        };

        /// Its upgrade card (SoldierCards, Soldier.cs).
        static UpgradeDef OutOfAmmoCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.OutOfAmmo }, MaxStacks = 2, Name = "Gun Kata", Desc = "Out of Ammo's rifle arms swat bullets 25% farther out and recover 30% faster",
            Apply = s => { s.SwatReachMult += 0.25f; s.SwatCdMult *= 0.7f; } };

        public const float AmmoReach = 78f, AmmoChainGap = 0.5f, AmmoHoldOut = 30f, AmmoHoldEase = 0.12f;  // (AmmoHoldOut: from you to the near side of who's held)
        public const float AmmoKickFar = 170f, AmmoKickTime = 0.36f, AmmoKickAir = 0.45f, AmmoKickStun = 0.5f;
        public const float AmmoBowlMult = 0.5f, AmmoBowlKnock = 55f, AmmoBowlAir = 0.35f;  // whoever the kicked one runs into: x the Boot's damage
        public const float AmmoSwatReach = 72f, AmmoSwatCd = 0.5f;
        public const float AmmoSpinTime = 1.36f, AmmoSpinCd = 6f, AmmoSpinTick = 0.2f, AmmoSpinRadius = 96f, AmmoSpinDamage = 14f, AmmoSpinKnock = 6f;
        public const float AmmoLastDamage = 30f, AmmoLastKnock = 150f, AmmoLastAir = 0.35f, AmmoLastRest = 0.2f;
        public const float AmmoHitFx = 0.55f, AmmoSwatFx = 0.4f, AmmoWaveFx = 0.4f;
        public const byte AmmoFxSpin = 6, AmmoFxBowl = 7, AmmoFxBag = 8;  // FxKind.AmmoHit's codes (its Pos2.Y) past the string's beats, 1-5
        static readonly Rgba AmmoSteel = new Rgba(0.25f, 0.88f, 0.91f), AmmoEdge = new Rgba(1f, 0.76f, 0.24f);

        class AmmoKick
        {
            public int Owner, Target;
            public float T, Time, Dmg;  // Time: how long the flight is
            public V2 Dir;
            public bool Dead;           // the blow that threw it killed it: it dies where it comes down
            public bool Ham;            // the Warhammer's ball: it strikes wider and harder (HamBowlOver, Warhammer.cs)
            public readonly HashSet<int> Hit = new HashSet<int>();
        }

        readonly List<AmmoKick> ammoKicks = new List<AmmoKick>();

        /// Host, every tick (the fire loop in Game.cs).
        void TickOutOfAmmo(Player p, float dt)
        {
            p.AmmoCd = Math.Max(0f, p.AmmoCd - dt);
            p.AmmoSwatCdL = Math.Max(0f, p.AmmoSwatCdL - dt);
            p.AmmoSwatCdR = Math.Max(0f, p.AmmoSwatCdR - dt);
            p.AmmoRest = Math.Max(0f, p.AmmoRest - dt);
            if (p.Downed || p.StunT > 0f || p.SwallowT > 0f || State == MatchState.GameOver)
            {
                StopAmmo(p);
                return;
            }
            if (p.AmmoSpin > 0f)
            {
                TickAmmoSpin(p, dt);
                return;
            }
            AmmoSwat(p);
            if (p.ParryActive)
            {
                StopAmmo(p);  // (the parry takes the string back, and lets go)
                return;
            }
            if (p.AmmoMove == 0)
            {
                p.AmmoIdle += dt;
                if (p.AmmoIdle > AmmoChainGap)
                    p.AmmoCombo = 0;  // let go for a moment: the string starts over
                if (p.Firing && p.AmmoRest <= 0f)
                    AmmoStart(p);
                return;
            }
            int m = p.AmmoMove - 1;
            p.AmmoT += dt * FireRate(p);
            HoldAmmo(p, dt);
            var hits = AmmoMotion.Hits[m];
            while (p.AmmoHits < hits.Length && p.AmmoT >= hits[p.AmmoHits])
            {
                p.AmmoHits++;
                AmmoLand(p, m);
            }
            if (p.AmmoT < AmmoMotion.Total[m])
                return;
            float over = p.AmmoT - AmmoMotion.Total[m];
            p.AmmoMove = 0;
            p.AmmoIdle = 0f;
            p.AmmoCombo = m == 4 ? 0 : m + 1;
            if (p.Firing || p.AmmoGrab != 0)  // (someone in the rifles: it goes on to the Boot)
            {
                AmmoStart(p);
                p.AmmoT = over;
            }
        }

        /// Host: start the string's next beat now (also what firing the weapon by hand does).
        void AmmoStart(Player p)
        {
            p.AmmoMove = (byte)(p.AmmoCombo + 1);
            p.AmmoT = 0f;
            p.AmmoHits = 0;
            p.AmmoSeq++;
        }

        /// The string and the spin stop where they are, and whoever is held falls.
        void StopAmmo(Player p)
        {
            LetGoAmmo(p);
            p.AmmoMove = 0;
            p.AmmoCombo = 0;
            p.AmmoSpin = 0f;
        }

        bool AmmoInCone(Player p, Enemy e, float cone, float reach)
        {
            V2 to = e.Pos - p.Pos;
            float d = to.Length - e.Radius;
            if (d > reach)
                return false;
            if (to.Length < 1f)
                return true;
            float a = Math.Abs(MathX.WrapPi(to.Angle - p.Aim));
            return a <= cone + (e.Radius / Math.Max(20f, to.Length));
        }

        /// The nearest enemy beat `m` can reach; `lifts`: only one that can be picked up.
        Enemy AmmoNearest(Player p, int m, bool lifts)
        {
            Enemy best = null;
            float near = 0f;
            foreach (var e in AllFoes(by: p.Id))
            {
                if (!Targetable(e) || lifts && !Skewerable(e) || !AmmoInCone(p, e, AmmoMotion.Cone[m], AmmoMotion.Reach[m]))
                    continue;
                float d = e.Pos.DistanceTo(p.Pos) - e.Radius;
                if (best == null || d < near)
                {
                    best = e;
                    near = d;
                }
            }
            return best;
        }

        /// Is it between some player's rifles, or in a Mag Dump's grip (MagDump.cs)?
        bool IsPinned(int id)
        {
            foreach (var p in Players.Values)
                if (id != 0 && (p.AmmoGrab == id && p.AmmoLifts || p.MagGrab == id && p.MagLifts))
                    return true;
            return false;
        }

        /// Who `p`'s rifles have shut on (null: nobody, or it's gone).
        Enemy AmmoHeld(Player p) => p.AmmoGrab != 0 && TryFoe(p.AmmoGrab, out var e) && e.Hp > 0f ? e : null;

        /// Host, every tick: who the rifles have stays ahead of you, off the floor and harmless.
        void HoldAmmo(Player p, float dt)
        {
            if (p.AmmoGrab == 0)
                return;
            var e = AmmoHeld(p);
            if (e == null)
            {
                p.AmmoGrab = 0;
                return;
            }
            p.AmmoGrabT += dt;
            if (!p.AmmoLifts)
            {
                if (!AmmoInCone(p, e, MathX.Pi, AmmoMotion.Reach[2] + 30f))
                    p.AmmoGrab = 0;  // (a big one walked out of them)
                return;
            }
            V2 to = p.Pos + V2.FromAngle(p.Aim) * (AmmoHoldOut + e.Radius);
            to = ClampToArena(to, e.Radius);
            if (LayoutOn)
                to = PushOutOfSolids(to, e.Radius * 0.8f);
            e.Pos = V2.Lerp(e.Pos, to, MathX.Clamp01(p.AmmoGrabT / AmmoHoldEase));
            e.AirT = e.AirMax = 0.3f;
            e.AirFrom = 0f;  // (the look has how high it is)
            e.AirRestT = 0f;
            e.KnockLeft = V2.Zero;
            e.KnockSpeed = 0f;
            Stun(e, 0.2f);
        }

        /// Host: whoever is held is put down.
        void LetGoAmmo(Player p)
        {
            var e = AmmoHeld(p);
            if (e != null && p.AmmoLifts)
                e.AirT = Math.Min(e.AirT, 0.08f);
            p.AmmoGrab = 0;
            p.AmmoLifts = false;
        }

        float AmmoPower(Player p) => p.Stats.DmgMult * (1f + 0.5f * ExtraShots(p));

        /// Host: beat `m` (0-4) lands.
        void AmmoLand(Player p, int m)
        {
            float dmg = AmmoMotion.Damage[m] * AmmoPower(p);
            V2 fwd = V2.FromAngle(p.Aim);
            Enemy held = AmmoHeld(p), kicked = null;
            bool hitAny = false;
            if (m + 1 == AmmoMotion.Pincer)
            {
                var e = AmmoNearest(p, m, true) ?? AmmoNearest(p, m, false);
                if (e != null)
                {
                    hitAny = true;
                    p.AmmoLifts = Skewerable(e);
                    p.AmmoGrab = e.Id;
                    p.AmmoGrabT = 0f;
                    AmmoStrike(p, e, m, dmg, 0f, fwd);
                }
            }
            else
            {
                if (m + 1 == AmmoMotion.Boot)
                    kicked = held != null ? (p.AmmoLifts ? held : null) : AmmoNearest(p, m, true);
                var foes = SnapFoes(p.Id);
                foreach (var e in foes)
                {
                    if (!Targetable(e) || e != held && e != kicked && !AmmoInCone(p, e, AmmoMotion.Cone[m], AmmoMotion.Reach[m]))
                        continue;
                    hitAny = true;
                    AmmoStrike(p, e, m, dmg, e == held || e == kicked ? 0f : AmmoMotion.Knock[m], fwd);
                }
                Free(foes);
            }
            if (m + 1 == AmmoMotion.Boot)
            {
                if (held != null && !p.AmmoLifts)
                    RockBack(held, fwd * AmmoKickFar);  // (too heavy to kick away)
                LetGoAmmo(p);
                if (kicked != null && kicked.Hp > 0f)
                    KickAmmo(p, kicked, fwd, dmg);
            }
            BroadcastSound(AmmoSound(m, hitAny));
        }

        static Sfx AmmoSound(int m, bool hit)
        {
            switch (m)
            {
                case 1: case 2: return hit ? Sfx.Clang : Sfx.SwingLight;
                case 4: return hit ? Sfx.AmmoStab : Sfx.SwingLight;
            }
            return Sfx.AmmoKnife;
        }

        /// One enemy struck by beat `m`: hurt, dazed, shoved `knock` px, and the blow seen.
        void AmmoStrike(Player p, Enemy e, int m, float dmg, float knock, V2 fwd)
        {
            V2 away = AwayFrom(e.Pos, p.Pos, fwd);
            WeaponHurt(e, dmg, p.Id);
            if (knock > 0f)
                MeleeImpact(e, away, fwd, knock);  // (MeleeHit.cs)
            else
                Daze(e);
            AmmoHitCue(p, e, away, m + 1, m == 1 ? 0f : m == 4 ? 0f : p.AmmoHits % 2 == 1 ? -1.4f : 1.4f);
        }

        /// A blow landing on `e`, for every screen: Pos where, Pos2 who and which (1-5 the string's beats, AmmoFxSpin, AmmoFxBowl), Radius the way it went.
        void AmmoHitCue(Player p, Enemy e, V2 away, int code, float turn) =>
            BroadcastFx(FxKind.AmmoHit, e.Pos - away * (e.Radius * 0.6f), new V2(p.Id, code), code == 2 || code == 3 ? AmmoSteel : AmmoEdge, away.Angle + turn, AmmoHitFx, Sfx.None);

        /// Host: the Boot sends `e` flying.
        void KickAmmo(Player p, Enemy e, V2 dir, float dmg) => ThrowEnemy(p, e, dir, AmmoKickFar, AmmoKickTime, AmmoKickAir, AmmoKickStun, dmg * AmmoBowlMult);

        /// Host: `e` goes flying `far` px in `time` s, bowling over whoever it runs into for `bowl` each (TickAmmoKicks): the Boot, the Riot
        /// Repeater's Beanbag (RiotRepeater.cs), Mag Dump's boot (MagDump.cs) and the Warhammer's Batter Up (Warhammer.cs).
        void ThrowEnemy(Player p, Enemy e, V2 dir, float far, float time, float air, float stun, float bowl, bool dead = false, bool ham = false)
        {
            foreach (var was in ammoKicks)
                if (was.Target == e.Id)
                {
                    dead |= was.Dead;
                    was.Dead = false;  // (this throw has it now)
                }
            e.KnockLeft = V2.Zero;
            KnockEnemy(e, dir * far);
            e.KnockSpeed = far / time;  // (a flight, slower than a shove: whoever it meets sees it come)
            e.AirRestT = 0f;
            Launch(e, air, true);
            Stun(e, stun);
            ammoKicks.Add(new AmmoKick { Owner = p.Id, Target = e.Id, Dir = dir, Time = time, Dmg = bowl, Dead = dead, Ham = ham });
        }

        /// Host, every tick: kicked enemies bowl over whoever they run into, once each.
        void TickAmmoKicks(float dt)
        {
            for (int i = ammoKicks.Count - 1; i >= 0; i--)
            {
                var k = ammoKicks[i];
                k.T += dt;
                Player p;
                Enemy e;
                bool has = TryFoe(k.Target, out e);
                if (k.T > k.Time + 0.05f || !Players.TryGetValue(k.Owner, out p) || !has || e.KnockLeft.IsZero && k.T > dt * 1.5f)
                {
                    if (has && k.Dead)
                        e.Hp = Math.Min(e.Hp, 0f);
                    ammoKicks.RemoveAt(i);
                    continue;
                }
                foreach (var o in FoesInCircle(e.Pos, e.Radius + (k.Ham ? HamBowlWide : 6f), by: k.Owner))
                {
                    if (o == e || !Targetable(o) || !k.Hit.Add(o.Id))
                        continue;
                    if (k.Ham)
                    {
                        HamBowlOver(p, e, o, k.Dir, k.Dmg);
                        continue;
                    }
                    V2 side = k.Dir.Orthogonal(), off = o.Pos - e.Pos;
                    V2 way = (k.Dir + side * (off.Dot(side) >= 0f ? 0.6f : -0.6f)).Normalized();
                    WeaponHurt(o, k.Dmg, k.Owner);
                    Daze(o);
                    AmmoHitCue(p, o, way, AmmoFxBowl, 0f);
                    BroadcastSound(Sfx.Hit);
                    PushFoe(o, way * AmmoBowlKnock);
                    Launch(o, AmmoBowlAir);
                }
            }
        }

        /// Host: each rifle swats the nearest enemy bullet in reach, if it is ready (one bullet each).
        void AmmoSwat(Player p)
        {
            for (int g = 0; g < 2; g++)
            {
                if ((g == 0 ? p.AmmoSwatCdL : p.AmmoSwatCdR) > 0f)
                    continue;
                V2 left = V2.FromAngle(p.Aim).Orthogonal();
                Bullet best = null;
                float reach = AmmoSwatReach * p.Stats.SwatReachMult;  // (Gun Kata: farther, and back sooner)
                float bd = reach;
                foreach (var b in Bullets.Values)
                {
                    if (!Defs.IsEnemyShot(b.Kind) || Defs.Unblockable(b.Kind))
                        continue;
                    float d = b.Pos.DistanceTo(p.Pos);
                    bool onLeft = (b.Pos - p.Pos).Dot(left) >= 0f;
                    if (d < bd && (onLeft == (g == 0) || d < reach * 0.45f))
                    {
                        bd = d;
                        best = b;
                    }
                }
                if (best == null)
                    continue;
                float ang = (best.Pos - p.Pos).Angle;
                float cd = AmmoSwatCd * p.Stats.SwatCdMult;
                if (g == 0) { p.AmmoSwatCdL = cd; p.SwatAngL = ang; p.SwatSeqL++; }
                else { p.AmmoSwatCdR = cd; p.SwatAngR = ang; p.SwatSeqR++; }
                SwatPop(p, best);
            }
        }

        /// Host: `b` batted away (its Pos2: which way it goes, for the look; it's gone).
        void SwatPop(Player p, Bullet b)
        {
            V2 from = AwayFrom(b.Pos, p.Pos, V2.FromAngle(p.Aim));
            BroadcastFx(FxKind.AmmoSwat, b.Pos, b.Pos + from.Rotated(-0.8f) * 200f, AmmoSteel, from.Angle, AmmoSwatFx, Sfx.Clang);
            KillBullet(b.Id);
        }

        /// Host: Alt with Out of Ammo: the Mincer, if it is ready.
        void HostAmmoSpin(Player p)
        {
            if (p.Weapon.Id != WeaponId.OutOfAmmo || p.Downed || p.StunT > 0f || p.AmmoCd > 0f || p.AmmoSpin > 0f || State == MatchState.GameOver)
                return;
            StopAmmo(p);
            p.AmmoSpin = AmmoSpinTime;
            p.AmmoCd = AmmoSpinCd + AmmoSpinTime;
            p.AmmoTick = AmmoSpinTick;
            BroadcastSound(Sfx.AmmoSpin);
        }

        void TickAmmoSpin(Player p, float dt)
        {
            p.AmmoSpin = Math.Max(0f, p.AmmoSpin - dt);
            var gone = bulletLists.Rent();
            foreach (var b in Bullets.Values)
                if (Defs.IsEnemyShot(b.Kind) && !Defs.Unblockable(b.Kind) && b.Pos.WithinReach(p.Pos, AmmoSpinRadius))
                    gone.Add(b);
            foreach (var b in gone)
                SwatPop(p, b);  // every bullet that touches the spin, no limit
            bulletLists.Return(gone);
            if (p.AmmoSpin <= 0f)
            {
                p.AmmoRest = AmmoLastRest;
                AmmoRound(p, AmmoLastDamage, true);  // the arms flung open
                BroadcastFx(FxKind.AmmoWave, p.Pos, p.Pos, AmmoSteel, AmmoSpinRadius, AmmoWaveFx, Sfx.Shockwave);
                return;
            }
            p.AmmoTick -= dt;
            if (p.AmmoTick > 0f)
                return;
            p.AmmoTick += AmmoSpinTick;
            AmmoRound(p, AmmoSpinDamage, false);
        }

        /// Host: everyone round `p` is hit; `last`: and thrown out.
        void AmmoRound(Player p, float damage, bool last)
        {
            float dmg = damage * AmmoPower(p);
            var foes = SnapFoes(p.Id);
            bool any = false;
            foreach (var e in foes)
            {
                if (!Targetable(e) || e.Pos.DistanceTo(p.Pos) - e.Radius > AmmoSpinRadius)
                    continue;
                any = true;
                WeaponHurt(e, dmg, p.Id);
                Daze(e);  // a close-in hit: it can't attack for a moment (Daze.cs)
                V2 away = AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim));
                AmmoHitCue(p, e, away, AmmoFxSpin, last ? 0f : -0.7f);
                PushFoe(e, away * (last ? AmmoLastKnock : AmmoSpinKnock));
                if (last)
                    Launch(e, AmmoLastAir);
            }
            Free(foes);
            if (any && !last)
                BroadcastSound(Sfx.Hit);
        }

        // --- Your own game: each beat steps you in ---

        int ammoSeqSeen = -1;
        float ammoStepWait = -1f;

        /// Your own game, every tick: the string's beats move you in on them (LocalWeaponAlt, Ninja.cs).
        void LocalAmmoSteps(Player me, float dt)
        {
            if (me.Weapon.Id != WeaponId.OutOfAmmo || ammoSeqSeen < 0)
            {
                ammoSeqSeen = me.Weapon.Id == WeaponId.OutOfAmmo ? me.AmmoSeq : -1;
                ammoStepWait = -1f;
                return;
            }
            if (me.AmmoSeq != ammoSeqSeen)
            {
                ammoSeqSeen = me.AmmoSeq;
                ammoStepWait = me.AmmoMove > 0 && AmmoMotion.StepIn[me.AmmoMove - 1] > 0f ? AmmoMotion.StepAt[me.AmmoMove - 1] : -1f;
            }
            if (ammoStepWait < 0f || (ammoStepWait -= dt) > 0f)
                return;
            ammoStepWait = -1f;
            if (me.AmmoMove == 0 || me.Downed || me.StunT > 0f || DashT > 0f || me.Parrying)
                return;
            int m = me.AmmoMove - 1;
            float fwd = AmmoMotion.StepIn[m], body = me.Def.BodyR;
            V2 dir = V2.FromAngle(me.Aim);
            foreach (var e in Enemies.Values)  // (up to the first of them, not through it)
            {
                V2 d = e.Pos - me.Pos;
                float along = d.Dot(dir), off = Math.Abs(d.X * dir.Y - d.Y * dir.X);
                if (e.Hp > 0f && e.Id != me.AmmoGrab && along > 0f && off < e.Radius + body)
                    fwd = Math.Min(fwd, along - e.Radius - body - 8f);
            }
            if (fwd < 2f)
                return;
            V2 to = ClampToArena(me.Pos + dir * fwd, body);
            DashDir = dir;
            dashSpeed = AmmoMotion.StepIn[m] / AmmoMotion.StepTime[m];
            DashT = to.DistanceTo(me.Pos) / dashSpeed;
        }

        // --- Network: the player's Out of Ammo fields (SyncPlayer) ---

        void SyncOutOfAmmo(NetSync s, Player p)
        {
            s.Byte(ref p.AmmoMove);     // Out of Ammo's string, swats and spin
            s.Byte(ref p.AmmoSeq);
            s.Int(ref p.AmmoGrab);
            s.Byte(ref p.SwatSeqL);
            s.Byte(ref p.SwatSeqR);
            s.Float(ref p.SwatAngL);
            s.Float(ref p.SwatAngR);
            s.Float(ref p.AmmoSpin);
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): the Mincer when shots or bodies are round you, and the rifles have nobody
        static bool OutOfAmmoBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            return !late && me.AmmoSpin <= 0f && g.Tap(v.Incoming >= 3 || me.AmmoGrab == 0 && g.EnemiesNear(me.Pos, AmmoSpinRadius + 24f) >= 2, 7.4f);  // (they're a step away: it walks the spin in)
        }
    }
}
