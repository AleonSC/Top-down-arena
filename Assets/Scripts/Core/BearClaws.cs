using System;

namespace Arena
{
    /// The Bear Totem's claws (Summoner, Tank; mockup claude.ai artifact "Bear Claw Combos", the owner's pick):
    ///   - Fire: Bear Hug, three steps. Hook (the right hand rakes across), Hook (the left rakes back), then Crush: both arms
    ///     go wide and clap shut, every enemy in the cone is dragged in to a point in front of you and crushed. Press again
    ///     within BearChainWindow of a step ending to go on, or the chain starts over at the first Hook. The step and a count
    ///     of steps share Player.Combo with the other chain weapons (low 3 bits: the step, 1-3), so nothing new is sent.
    ///   - Every hit bleeds (KitWeapons.cs ApplyBleed); Deep Claws and extra projectiles reach farther and bleed more.
    ///   - Alt: Frenzy (WeaponAlt.Frenzy, a FrenzyCd cooldown). Your own game dashes you FrenzyDist along your aim over
    ///     FrenzyDash; the host queues FrenzySwipes alternating swipes as you go, each carrying what it hits along ahead of you,
    ///     then both claws cross for the finisher that shoves them off. You take FrenzyGuard less damage while it runs.
    /// Each swipe is one FxKind.Claw effect (the Crush's two, one a hand), drawn by Game/BearLooks.cs.
    public partial class Game
    {
        public const float BearChainWindow = 0.8f;                 // after a step ends without the next press, the chain starts over
        public static readonly float[] BearStepTime = { 0.3f, 0.3f, 0.55f };  // each step, before the next can go
        public static readonly float[] BearStepDmg = { 12f, 12f, 30f };       // each step's hit (the Crush counts once an enemy)
        public const float BearHookArc = 90f, BearCrushArc = 110f, BearCrushReach = 25f;  // the arcs (degrees); the Crush reaches this much further
        public const float BearCrushAt = 0.18f, BearHookAt = 0.05f;  // when each lands after the press (the arms go wide first)
        public const float HugPoint = 48f, HugPull = 45f;          // the Crush drags what it hits up to HugPull px toward a point HugPoint px ahead
        const float BearBleed = 0.3f;                              // a claw hit bleeds for 30% of its damage a second (for BleedTime)

        public const float FrenzyCd = 7f, FrenzyDist = 180f, FrenzyDash = 0.9f, FrenzyGuard = 0.3f;
        public const int FrenzySwipes = 8;
        public const float FrenzySwipeDmg = 6f, FrenzyFinDmg = 16f, FrenzyArc = 100f, FrenzyFinArc = 120f, FrenzyReach = 80f, FrenzyFinReach = 100f;
        public const float FrenzyCarry = 28f, FrenzyShove = 90f;   // each swipe carries what it hits this far; the finisher shoves this far

        float frenzyLocalCd;  // your own game: until the Alt can go again (the ring under your feet; Game/TankAltLook.cs)
        public float FrenzyLocalCd => frenzyLocalCd;

        /// The Bear Hug step the next press plays (1-3), from the replicated Combo.
        public static int BearStepOf(int combo) => combo & 7;

        /// What a claw hit bleeds, a second, for each point of its damage.
        float BearBleedOf(Player p, int extra) => BearBleed * (1f + 0.25f * extra) * p.Stats.ClawBleedMult;

        float BearReach(Player p, int extra, float more = 0f) => (p.Weapon.Reach + p.Weapon.Grow * extra + more) * p.Stats.ClawReachMult;  // (Deep Claws: farther)

        Swing BearSwipe(Player p, float aim, float reach, float arc, float dmg, float side, int extra)
        {
            var s = NewSwing(p, aim, reach, arc, dmg);
            s.ClawSide = side;
            s.Bleed = BearBleedOf(p, extra);
            s.NoCut = true;  // claws, not a blade: they don't cut bullets
            s.Sound = Sfx.BearClaw;
            return s;
        }

        /// Host: one press of Fire with the Bear Totem: the next step of the Bear Hug.
        void FireBearClaws(Player p, float aim, float dmg, int extra)
        {
            p.SwingCount++;
            int last = BearStepOf(p.Combo);
            int step = last >= 1 && last < 3 && p.ComboT > 0f ? last + 1 : 1;
            int count = ((p.Combo >> 3) + 1) & 31;
            p.Combo = (count << 3) | step;
            p.ComboT = BearStepTime[step - 1] + BearChainWindow;
            p.FireCd = BearStepTime[step - 1] / FireRate(p);
            float hit = p.Weapon.Damage * dmg * BearStepDmg[step - 1] / Defs.WeaponOf(WeaponId.BearTotem).Damage;
            if (step < 3)
            {
                float side = step == 1 ? -1f : 1f;  // the right hand rakes across (right to left), then the left rakes back
                var s = BearSwipe(p, aim, BearReach(p, extra), BearHookArc, hit, side, extra);
                s.Delay = BearHookAt;
                QueueSwing(s);
                return;
            }
            // Crush: each hand sweeps its own half of the cone in to the middle; one sweep, so an enemy is hit once.
            float half = BearCrushArc * MathX.Pi / 360f;
            int group = ++sweepCount;
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? 1f : -1f;  // the left hand from the left, the right from the right
                var s = BearSwipe(p, aim - side * half / 2f, BearReach(p, extra, BearCrushReach), BearCrushArc / 2f, hit, side, extra);
                s.Delay = BearCrushAt;
                s.Sweep = group;
                s.NoKnock = true;   // dragged in, not shoved away
                s.Hug = HugPoint;
                s.HugAim = aim;
                s.Silent = k > 0;   // one sound for the clap
                QueueSwing(s);
            }
        }

        /// Host, from LandSwing: the Crush drags `e` toward the point in front of the swinger.
        void BearHugPull(Player p, Swing s, Enemy e, V2 origin)
        {
            if (Heavy(e))
                return;
            V2 to = origin + V2.FromAngle(s.HugAim) * s.Hug, d = to - e.Pos;
            float len = d.Length;
            if (len > 1f)
                KnockEnemy(e, d / len * Math.Min(len, HugPull));
        }

        /// Host, every tick: the Bear Hug forgets its place, Frenzy's guard and cooldown run down.
        void TickBearClaws(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.BearFrenzyT = Math.Max(0f, p.BearFrenzyT - dt);
                p.BearFrenzyCd = Math.Max(0f, p.BearFrenzyCd - dt);
                if (p.Weapon.Id == WeaponId.BearTotem && BearStepOf(p.Combo) != 0 && ((p.ComboT -= dt) <= 0f || p.Downed))
                    p.Combo &= ~7;  // back to the first Hook (the step count stays)
            }
        }

        /// How much less damage `p` takes now (Frenzy running).
        public static float FrenzyCut(Player p) => p.BearFrenzyT > 0f ? FrenzyGuard : 0f;

        // ---- Frenzy (Alt) ----

        /// Your own game: Alt with the Bear Totem. Dashes you along your aim and tells the host. True when it used the key.
        bool LocalFrenzy(Player me, V2 aimAt, bool pressed, float dt)
        {
            frenzyLocalCd = Math.Max(0f, frenzyLocalCd - dt);
            if (!pressed || me.Weapon.Id != WeaponId.BearTotem || frenzyLocalCd > 0f || DashT > 0f)
                return false;
            frenzyLocalCd = FrenzyCd;
            V2 d = aimAt - me.Pos;
            DashDir = d.IsZero ? V2.FromAngle(me.Aim) : d.Normalized();
            dashSpeed = FrenzyDist / FrenzyDash;
            DashT = FrenzyDash;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.Frenzy, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.Frenzy);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// Host: Alt pressed with the Bear Totem: the barrage of swipes while the dash carries you (the swings land wherever
        /// you are by then), then the crossing finisher.
        void HostFrenzy(Player p, V2 target)
        {
            if (p.Weapon.Id != WeaponId.BearTotem || p.Downed || p.StunT > 0f || p.BearFrenzyCd > 0f || State == MatchState.GameOver)
                return;
            p.BearFrenzyCd = FrenzyCd;
            p.BearFrenzyT = FrenzyDash + 0.2f;
            p.Combo &= ~7;  // Fire starts the Bear Hug over after it
            int extra = ExtraShots(p);
            float aim = (target - p.Pos).IsZero ? p.Aim : (target - p.Pos).Angle;
            float k = p.Weapon.Damage * p.Stats.DmgMult / Defs.WeaponOf(WeaponId.BearTotem).Damage;
            float gap = FrenzyDash / (FrenzySwipes + 1);
            p.FireCd = Math.Max(p.FireCd, FrenzyDash + 0.15f);  // no Fire while it runs
            for (int i = 0; i < FrenzySwipes; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;  // right, left, right, ...
                var s = BearSwipe(p, aim, BearReach(p, extra, FrenzyReach - p.Weapon.Reach), FrenzyArc, FrenzySwipeDmg * k, side, extra);
                s.Delay = gap * (i + 0.5f);
                s.Knock = FrenzyCarry;
                QueueSwing(s);
            }
            int group = ++sweepCount;
            for (int j = 0; j < 2; j++)
            {
                var s = BearSwipe(p, aim, BearReach(p, extra, FrenzyFinReach - p.Weapon.Reach), FrenzyFinArc, FrenzyFinDmg * k, j == 0 ? 1f : -1f, extra);
                s.Delay = gap * (FrenzySwipes + 0.5f);
                s.Sweep = group;
                s.Knock = FrenzyShove;
                s.Silent = j > 0;
                QueueSwing(s);
            }
        }

        /// WeaponDef.BotAlt: Frenzy into two or more enemies just ahead, or a boss in reach.
        static bool BearTotemBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            var e = v.ShootAt;
            if (late || e == null || g.frenzyLocalCd > 0f || g.BotDanger > 2f)
                return false;
            bool worth = g.EnemiesAhead(me, FrenzyDist * 0.8f, 0.6f) >= 2 || e.Def.IsBoss && v.ShootD < FrenzyDist;
            return g.Tap(worth, FrenzyCd);
        }
    }
}
