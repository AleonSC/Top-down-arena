using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Warhammer (the Tank Knight's first; Docs/WarhammerRework.md).
    ///   Fire: Hammer and Nail, three steps sharing Player.Combo (the step in the low 3 bits, a count above them, as the Halberd); held Fire
    ///     chains on, and a click during a step is kept for the next (TickKatanaFire):
    ///     1 the Sweep: low round your front, it trips them (HamTripAir), batting them along the swing
    ///     2 the Upswing: from under, it throws them up (HamUpAir)
    ///     3 the Slam: a leap, and a circle HammerCentre px ahead struck: whoever is in the air is driven back into the floor (and takes the
    ///       air's +25%: Launch.cs), the rest are thrown out from it. Extra projectiles: aftershocks further out.
    ///     HamNext of a step must play before the next starts; HamChainWindow after a step without one, the chain starts over. The parry
    ///     starts it over and takes back a blow that hasn't landed (ResetHammerChain).
    ///   Alt (Msg.WeaponDash WeaponAlt.HamBatter): Batter Up. Wound up for HamBatWind s, then the nearest enemy ahead is knocked HamBatFar px like
    ///     a ball (ThrowEnemy, OutOfAmmo.cs), and everyone in its way is hit and thrown aside. One the blow kills flies on and dies where it
    ///     comes down. HamBatCd s until the next. Heavies and bosses take the blow and stay (the next one behind them flies).
    ///   Each step moves you in on your own game (LocalHammer), and is one effect (FxKind.HammerSwing; 4 the bat), each enemy struck
    ///     another (FxKind.HammerSwingHit): Game/Views/Models/HammerMoves.cs draws them.
    public partial class Game
    {
        /// Its entry (KnightWeapons, Knight.cs): its numbers, its place in the lobby and its text.
        static WeaponDef WarhammerDef() => new WeaponDef
        {
            Damage = 60f, FireInterval = 0.52f, Reach = 110f, Grow = 75f,
            Id = WeaponId.Warhammer, Kit = Kit.Knight, Role = Role.Tank, Choice = 0, Melee = true,
            Range = WarhammerRange,
            BotAlt = WarhammerBotAlt,
            Name = "Warhammer",
            Desc = "Primary Fire: Sweep their legs, swing them up into the air, then leap and drive them back into the floor.\n\nAlternative Fire: Batter Up: knock the nearest enemy like a ball, through everyone behind it (6 s cooldown).",
            ExtraDesc = "+1 aftershock: another slam 0.2 s later, 40 px further out, at 60% damage. The swings reach 20 px further and hit 10% harder",
        };

        /// Its upgrade card (KnightCards, Knight.cs).
        static UpgradeDef WarhammerCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Warhammer }, MaxStacks = 2, Name = "Quake Hammer", Desc = "The Warhammer's Slam is 20% wider and stuns 0.3 s longer",
            Apply = s => { s.HammerAreaMult += 0.2f; s.HammerStunBonus += 0.3f; } };

        // The Warhammer's Slam: a circle in front of you.
        public const float HammerRadius = 80f;
        /// The Warhammer's blast colour: it also marks the blast as the hammer's, so the screen's melee look (MeleeLooks.cs),
        /// which draws the whole slam itself, can leave it out.
        public static readonly Rgba HammerBoomColor = new Rgba(0.85f, 0.8f, 0.7f);

        // The steps: Sweep, Upswing, Slam, and the bat (s, px, degrees)
        public static readonly float[] HamNext = { 0.44f, 0.4f, 0.92f, 0.88f };       // before the next press counts (at the base fire rate)
        public static readonly float[] HamHitAt = { 0.28f, 0.24f, 0.35f, HamBatWind };  // into the step its blow lands
        public static readonly float[] HamMult = { 0.3f, 22f / 60f, 1f, 1f };         // against the weapon's Damage (60)
        public static readonly float[] HamStepIn = { 12f, 12f, 44f, 12f };             // px you move in (your own game)
        public static readonly float[] HamStepAt = { 0.2f, 0.12f, 0.08f, 0.36f }, HamStepTime = { 0.1f, 0.12f, 0.27f, 0.14f };  // from when, and for how long
        public const float HamChainWindow = 0.9f, HamStepShy = 6f, HamExtraReach = 20f;
        public const float HamSweepArc = 170f, HamUpArc = 110f, HamTripAir = 0.19f, HamTripStun = 0.5f, HamUpAir = 0.75f, HamSweepKnock = 14f, HamUpKnock = 8f;
        public const float HamSlamStun = 0.6f, HamSlamAir = 0.42f, HamSlamKnock = 40f, HamNailAir = 0.09f, HamAfterGap = 0.2f, HamAfterMult = 0.6f;
        public const byte HamBat = 4, HamBowled = 5;  // FxKind.HammerSwing's and HammerSwingHit's codes past the chain's 1-3: the bat, and one its ball ran into

        // Batter Up
        public const float HamBatWind = 0.52f, HamBatCd = 6f, HamBatHalf = 65f * MathX.Pi / 180f;
        public const float HamBatFar = 300f, HamBatTime = 0.55f, HamBatAir = 0.55f, HamBatStun = 1.1f;
        public const float HamBowlMult = 2f / 3f, HamBowlWide = 14f, HamBowlKnock = 58f, HamBowlAir = 0.45f, HamBowlStun = 0.8f;

        public static readonly Rgba HamGold = new Rgba(1f, 0.78f, 0.36f);

        float hamBatLocalCd;  // your own game: until the bat is back (the host checks its own)

        /// How long until your Batter Up is back (the ring at your feet).
        public float HamBatLeft => hamBatLocalCd;

        /// The reach of the Sweep, the Upswing and the bat for `p` (Reach upgrades and extra projectiles lengthen it).
        public static float HamReach(Player p, int extra) => MeleeReach(p, p.Weapon.Reach + HamExtraReach * extra);

        /// Host: one press of Fire with the Warhammer (from FireKnightWeapon): the chain's next step.
        void FireHammer(Player p, float aim, float dmg, int extra)
        {
            var w = p.Weapon;
            int last = TwinBladesMotion.StepOf(p.Combo), step = last >= 1 && last < 3 && p.ComboT > 0f ? last + 1 : 1;
            HammerStep(p, step, aim);
            p.FireCd = HamNext[step - 1] / FireRate(p);
            float hit = w.Damage * dmg * HamMult[step - 1];
            if (step == 3)
            {
                for (int k = 0; k <= extra; k++)  // each extra projectile: an aftershock, further out
                {
                    var s = NewSwing(p, aim, w.Reach + w.Grow * k, 0f, hit * (k == 0 ? 1f : HamAfterMult));
                    s.Circle = HammerR(p);  // (Reach upgrades widen it, and Quake Hammer)
                    s.CircleAt = HammerCentre(s.Reach);
                    s.Power = k == 0 ? 1f : 0.5f;
                    s.Stun = HamSlamStun + p.Stats.HammerStunBonus;  // (Quake Hammer: longer)
                    s.Launch = HamSlamAir;
                    s.Knock = HamSlamKnock;
                    s.StarStun = s.Heavy = s.Thrust = true;
                    s.Sound = Sfx.HammerSlam;
                    s.Ham = 3;
                    s.Delay = HamHitAt[2] + HamAfterGap * k;
                    QueueSwing(s);
                }
                return;
            }
            var sw = NewSwing(p, aim, w.Reach + HamExtraReach * extra, step == 1 ? HamSweepArc : HamUpArc, hit * (1f + 0.1f * extra));
            sw.Delay = HamHitAt[step - 1];
            sw.Stun = step == 1 ? HamTripStun : 0.1f;  // (the Upswing's: as long as it's up)
            sw.Launch = step == 1 ? HamTripAir : HamUpAir;
            sw.LaunchAgain = true;  // (up off the trip, and tripped again as the chain comes round)
            sw.Knock = step == 1 ? HamSweepKnock : HamUpKnock;
            sw.StarStun = sw.Heavy = sw.NoFx = true;  // (the step's own effect draws it)
            sw.Silent = false;
            sw.Ham = (byte)step;
            QueueSwing(sw);
        }

        /// Host: `p` starts step `step` (4: the bat): every screen draws it from its age, and your own game steps in.
        void HammerStep(Player p, int step, float aim)
        {
            p.Combo = ((((p.Combo >> 3) + 1) & 31) << 3) | step;
            p.ComboT = HamNext[step - 1] + (step == HamBat ? 0f : HamChainWindow);
            // Radius carries who and which step, Pos2 the reach along the aim.
            BroadcastFx(FxKind.HammerSwing, p.Pos, p.Pos + V2.FromAngle(aim) * HamReach(p, ExtraShots(p)), HamGold, p.Id * 10 + step, HamNext[step - 1] + 0.6f,
                step == HamBat ? Sfx.HammerMill : Sfx.HammerSwing);
        }

        /// Host, from LandSwing: which way a hit pushes: the Sweep bats along the swing (it runs from your right to your left), the Slam out from its middle.
        static V2 HamKnockDir(Swing s, V2 away, V2 dir)
        {
            if (s.Ham == 1)
                return (dir.Orthogonal() * (dir.Orthogonal().Dot(V2.FromAngle(s.Aim - MathX.Pi / 2f)) > 0f ? 1f : -1f) + dir * 0.5f).Normalized();
            return s.Ham == 2 || away.IsZero ? dir : away;
        }

        /// Host, from LandSwing, after its damage: the Slam drives one in the air straight down. False: it stood on the floor.
        static bool HamNail(Enemy e)
        {
            if (!Airborne(e))
                return false;
            SetAir(e, HamNailAir, HamNailAir);
            return true;
        }

        /// Host: a blow landed on `e`, for every screen: Pos2 who and which (1-3 the chain, HamBat, HamBowled), Radius the way it went.
        void HamHitCue(Player p, Enemy e, V2 way, int code, Sfx sound) =>
            BroadcastFx(FxKind.HammerSwingHit, e.Pos - way * (e.Radius * 0.6f), new V2(p.Id, code), HamGold, way.Angle, 0.6f, sound);

        /// Host: a chain step landed: a mark on the nearest few it struck and one sound, and the Slam's boom.
        void HammerLands(Player p, Swing s, List<Enemy> hits)
        {
            if (s.Ham == 3 && s.Power >= 1f)
                BroadcastSound(Sfx.BigExplode);
            for (int i = 0; i < hits.Count && i < 6; i++)
                HamHitCue(p, hits[i], HamKnockDir(s, AwayFrom(hits[i].Pos, p.Pos, V2.FromAngle(s.Aim)), V2.FromAngle(s.Aim)), s.Ham, i > 0 ? Sfx.None : s.Ham == 1 ? Sfx.KnuckleImpact : Sfx.KnuckleImpactHeavy);
        }

        /// Raising the parry starts the chain over, a blow still winding up never lands, and a bat still winding up is ready again.
        void ResetHammerChain(Player p)
        {
            p.Combo &= ~7;
            p.ComboT = 0f;
            p.FireCd = 0f;
            p.TapQueued = false;
            if (p.HamBatT > 0f)
                p.HamBatT = p.HamBatCd = 0f;
            pendingSwings.RemoveAll(s => s.Owner == p.Id && s.Ham > 0 && s.Delay > 0f);
        }

        // --- Batter Up --------------------------------------------------------------------------------------------------

        static bool CanBat(Player p) => p.Weapon != null && p.Weapon.Id == WeaponId.Warhammer && !p.Downed && p.StunT <= 0f && p.SwallowT <= 0f && !p.ParryActive;

        /// Host: the weapon-action key with the Warhammer: the wind-up.
        void HostHammerBat(Player p)
        {
            if (!CanBat(p) || p.HamBatT > 0f || p.HamBatCd > 0.1f || State == MatchState.GameOver)  // (a little slack for a guest's clock)
                return;
            pendingSwings.RemoveAll(s => s.Owner == p.Id && s.Ham > 0 && s.Ham < 3 && s.Delay > 0f);  // (it takes over from a swing still winding up)
            p.HamBatCd = HamBatCd;
            p.HamBatT = HamBatWind;
            p.TapQueued = false;
            HammerStep(p, HamBat, p.Aim);
            p.FireCd = HamNext[HamBat - 1];
        }

        /// Host, every tick for every player: the wind-up, and the cooldown.
        void TickHammer(Player p, float dt)
        {
            p.HamBatCd = Math.Max(0f, p.HamBatCd - dt);
            if (p.HamBatT <= 0f)
                return;
            if (!CanBat(p) || State == MatchState.GameOver)
                p.HamBatT = 0f;  // (broken off)
            else if ((p.HamBatT -= dt) <= 0f)
                HammerBatLands(p);
        }

        /// Host: the bat comes round: the nearest one ahead takes it, and the nearest that can fly, flies.
        void HammerBatLands(Player p)
        {
            int extra = ExtraShots(p);
            V2 dir = V2.FromAngle(p.Aim);
            float reach = HamReach(p, extra), dmg = p.Weapon.Damage * HamMult[HamBat - 1] * p.Stats.DmgMult * (1f + 0.1f * extra);
            string src = CreditTo("weapon");
            Enemy first = null, ball = null;
            float fd = 0f, bd = 0f;
            foreach (var e in AllFoes(by: p.Id))
            {
                float d = e.Pos.DistanceTo(p.Pos);
                if (!Targetable(e) || d - e.Radius > reach || AngleTo(p.Pos, e.Pos, p.Aim) > HamBatHalf + BodySlack(d, e.Radius))
                    continue;
                if (first == null || d < fd) { first = e; fd = d; }
                if (Skewerable(e) && (ball == null || d < bd)) { ball = e; bd = d; }
            }
            if (first != null)
                p.MeleeGraceT = MeleeContactGrace;
            CutBullets(p.Pos, p.Aim, reach, HamBatHalf, false);
            if (first != null && first != ball)
                BatStruck(p, first, dir, dmg, false);
            if (ball != null)
                BatStruck(p, ball, dir, dmg, true);
            dmgSrc = src;
        }

        void BatStruck(Player p, Enemy e, V2 dir, float dmg, bool flies)
        {
            HamHitCue(p, e, dir, HamBat, Sfx.KnuckleImpactHeavy);
            WeaponHurt(e, dmg, p.Id);
            ModHit(e, p.Id, dmg, Defs.KnightSlash, dir);
            Daze(e);
            if (!flies)
            {
                RockBack(e, dir * HamBatFar);  // (only the ones too heavy to fly)
                return;
            }
            bool dead = e.Hp <= 0f && e.Stand == null;
            if (dead)
                e.Hp = 1f;  // (it dies where it comes down)
            ThrowEnemy(p, e, dir, HamBatFar, HamBatTime, HamBatAir, HamBatStun, dmg * HamBowlMult, dead, true);
        }

        /// Host, from TickAmmoKicks: the ball ran into `o` on its way along `dir`: struck, and thrown aside.
        void HamBowlOver(Player p, Enemy ball, Enemy o, V2 dir, float dmg)
        {
            V2 side = dir.Orthogonal();
            V2 way = (dir * 0.65f + side * ((o.Pos - ball.Pos).Dot(side) >= 0f ? 0.76f : -0.76f)).Normalized();
            string src = CreditTo("weapon");
            HamHitCue(p, o, way, HamBowled, Sfx.Hit);
            WeaponHurt(o, dmg, p.Id);
            Daze(o);
            dmgSrc = src;
            PushFoe(o, way * HamBowlKnock);
            if (Heavy(o))
                return;
            Launch(o, HamBowlAir);
            Stun(o, HamBowlStun);
        }

        // --- Your own game ------------------------------------------------------------------------------------------

        int hamCountSeen = -1;
        float hamStepWait = -1f;
        int hamStepNow;
        V2 hamStepDir;

        /// Your own game, every tick: each step moves you in, and the weapon-action key swings the bat. True while the Warhammer is out.
        bool LocalHammer(Player me, V2 aimAt, bool pressed, float dt)
        {
            hamBatLocalCd = Math.Max(0f, hamBatLocalCd - dt);
            bool mine = me.Weapon.Id == WeaponId.Warhammer;
            if (hamStepWait >= 0f && (hamStepWait -= dt) < 0f)
                StartHammerStep(me);
            int count = me.Combo >> 3;
            if (hamCountSeen < 0 || !mine)
            {
                hamCountSeen = count;
                hamStepWait = -1f;
            }
            else if (count != hamCountSeen)
            {
                hamCountSeen = count;
                int step = TwinBladesMotion.StepOf(me.Combo);
                if (step >= 1 && step <= HamBat && !me.Downed && me.StunT <= 0f && !me.Parrying)
                {
                    hamStepNow = step;
                    hamStepDir = V2.FromAngle(me.Aim);
                    hamStepWait = HamStepAt[step - 1];
                }
            }
            if (me.Parrying)
            {
                hamStepWait = -1f;  // (the parry takes back a step's move-in too, and a bat still winding up)
                if (hamBatLocalCd > HamBatCd - HamBatWind)
                    hamBatLocalCd = 0f;
            }
            if (!mine)
                return false;
            if (!pressed || hamBatLocalCd > 0f || me.Downed || me.StunT > 0f || me.Parrying)
                return true;
            hamBatLocalCd = HamBatCd;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.HamBatter, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.HamBatter);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        void StartHammerStep(Player me)
        {
            hamStepWait = -1f;
            if (me.Downed || me.StunT > 0f || DashT > 0f || me.Parrying || me.Weapon.Id != WeaponId.Warhammer)
                return;
            float fwd = HamStepIn[hamStepNow - 1], body = me.Def.BodyR;
            foreach (var e in Enemies.Values)  // (up to the first of them, not through it; under one in the air)
            {
                V2 d = e.Pos - me.Pos;
                float along = Dot(d, hamStepDir), off = Math.Abs(Dot(d, hamStepDir.Orthogonal()));
                if (e.Hp > 0f && along > 0f && off < e.Radius + body)
                    fwd = Math.Min(fwd, along - e.Radius - body - HamStepShy);
            }
            if (fwd < 2f)
                return;
            V2 to = ClampToArena(me.Pos + hamStepDir * fwd, body);
            DashDir = hamStepDir;
            dashSpeed = HamStepIn[hamStepNow - 1] / HamStepTime[hamStepNow - 1];
            DashT = to.DistanceTo(me.Pos) / dashSpeed;
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): Batter Up with somebody to hit and a line of others behind them.
        static bool WarhammerBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            if (g.hamBatLocalCd > 0f || g.EnemiesAhead(v.Me, HamReach(v.Me, 0), 0.8f) < 1)
                return false;
            return !late && g.Tap(g.EnemiesAhead(v.Me, HamBatFar, 0.35f) >= 3 || v.ShootAt != null && v.ShootAt.Def.IsBoss, 1f);
        }

        /// The reach the bots and tests use for the Warhammer: the swings', which the Slam's far rim just passes.
        static float WarhammerRange(Game g, Player p, WeaponDef w, int extra) => HamReach(p, extra);

        /// How far in front of you the Warhammer's circle is centred, for a weapon reach (Reach upgrades push it out and, through the radius, widen it).
        public static float HammerCentre(float reach) => 0.53f * reach;

        /// The Warhammer's slam radius for this player: Reach upgrades widen it, and Quake Hammer.
        public static float HammerR(Player p) => HammerRadius * MeleeReach(p, p.Weapon.Reach) / p.Weapon.Reach * p.Stats.HammerAreaMult;
    }
}
