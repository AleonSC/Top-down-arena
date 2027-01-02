using System;

namespace Arena
{
    /// The Bear Totem's claws (Summoner, Tank; the owner's pick "Grizzly" from the artifact "Bear claws rework"): slow, heavy paws, and the
    /// Bear fights the big moves beside you.
    ///   - Fire: three steps. Swat (the right paw rakes across and steps you in), Swat (the left rakes back), then Maul: you rear up and slam
    ///     both paws down, everything in the cone pops up in the air. Press again within BearChainWindow of a step ending to go on, or the chain
    ///     starts over. The step and a count of steps share Player.Combo with the other chain weapons (low 3 bits: 1-3 the steps,
    ///     BearRushStep the Alt), so nothing new is sent: every screen plays the move from it (Game/Views/Models/BearMoves.cs).
    ///   - Every hit bleeds (KitWeapons.cs ApplyBleed); Deep Claws and extra projectiles reach farther and bleed more.
    ///   - Alt: Bear Rush (WeaponAlt.BearRush, a BearRushCd cooldown). Your own game charges you BearRushDist along your aim over BearRushTime,
    ///     on all fours; the host queues BearRushHits tramples that drive what they hit along ahead of you, then a double uppercut throws it
    ///     up. You take BearRushGuard less damage while it runs.
    ///   - The Bear (BearJoin): within BearJoinReach of you it runs to your side for a Maul or a Bear Rush and does the move with you
    ///     (BearRuns). Its blows are swings of yours that land from where it is (Swing.FromMinion) and share your blow's sweep: it makes the
    ///     move wider, never hits the same enemy twice.
    /// Each of your swipes is one FxKind.Claw effect (a Maul's or an uppercut's two, one a hand), drawn by Game/BearLooks.cs.
    public partial class Game
    {
        /// Its entry (SummonerWeapons, Summoner.cs): its numbers, its place in the lobby and its text.
        static WeaponDef BearTotemDef() => new WeaponDef
        {
            Damage = 11f, FireInterval = 0.45f, Reach = 85f, Grow = 15f, CompanionCount = 1,
            Id = WeaponId.BearTotem, Kit = Kit.Summoner, Role = Role.Tank, Choice = 2, Melee = true, Companion = MinionKind.Bear,
            BotAlt = BearTotemBotAlt,
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireBearClaws(p, aim, dmg, extra),
            Name = "Bear Totem",
            Desc = "Primary Fire: two heavy swats, then a Maul: you and your Bear slam down together and pop enemies into the air. Every hit bleeds. The Bear mauls nearby enemies.\n\nAlternative Fire: Bear Rush, a charge on all fours beside your Bear that drives enemies along, then throws them up.",
            ExtraDesc = "+15 px reach, 25% more bleed, and your Bear's bites hit enemies around its target",
        };

        /// Its upgrade card (SummonerCards, Summoner.cs).
        static UpgradeDef BearTotemCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.BearTotem }, MaxStacks = 2, Name = "Deep Claws", Desc = "The Bear Totem's claws reach 15% farther, and their bleed is 30% stronger",
            Apply = s => { s.ClawReachMult += 0.15f; s.ClawBleedMult += 0.3f; } };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef BearMinion() => new MinionDef { Name = "Bear", Radius = 15f, Sides = 7, Color = new Rgba(0.6f, 0.4f, 0.25f), Move = MinionMove.Chase, Speed = 200f,
            Attack = MinionAttack.Bite, Interval = 0.6f, Damage = 22f };

        public static readonly Rgba BearClawColor = new Rgba(1f, 0.86f, 0.78f);  // the claw effect's colour (the front end tells a Bear Totem's claws from other claws by it)

        public const float BearChainWindow = 0.8f;                 // after a step ends without the next press, the chain starts over
        public const int BearRushStep = 4;                         // the step in Combo while (and after) a Bear Rush
        public static readonly float[] BearStepTime = { 0.36f, 0.36f, 0.65f };  // each step, before the next can go
        public static readonly float[] BearStepDmg = { 14f, 14f, 34f };         // each step's hit (once an enemy)
        public static readonly float[] BearStepIn = { 18f, 18f, 14f };          // px it carries you forward (not if you're walking back)
        public const float BearSwatArc = 100f, BearMaulArc = 110f, BearMaulReach = 25f;  // the arcs (degrees); the Maul reaches this much further
        public const float BearSwatAt = 0.1f, BearMaulAt = 0.3f;   // when each lands after the press, at a normal fire rate
        public const float BearSwatKnock = 18f, BearMaulKnock = 14f, BearMaulAir = 0.6f;  // the shoves; how long a Maul pops them up
        const float BearBleed = 0.3f;                              // a claw hit bleeds for 30% of its damage a second (for BleedTime)

        public const float BearJoinReach = 260f, BearJoinSide = 54f, BearJoinSpeed = 1000f;  // how near it has to be to join in; beside you; how fast it comes
        public const float BearSlamR = 62f, BearSlamAhead = 40f;   // the Bear's own slam in a Maul

        public const float BearRushCd = 7f, BearRushDist = 260f, BearRushTime = 0.65f, BearRushGuard = 0.3f;
        public const int BearRushHits = 6;
        public const float BearRushDmg = 6f, BearRushFinDmg = 28f, BearRushArc = 120f, BearRushFinArc = 130f, BearRushReach = 75f, BearRushFinReach = 105f;
        public const float BearRushCarry = 42f, BearRushShove = 45f, BearRushAir = 0.8f, BearRushFinAt = 0.72f;  // each trample drives what it hits this far along; the uppercut's shove, throw and time

        float bearRushLocalCd;  // your own game: until the Alt can go again (the ring under your feet; Game/TankAltLook.cs)
        public float BearRushLocalCd => bearRushLocalCd;
        int bearCountSeen = -1;
        V2 bearPosWas;
        bool bearStepping;      // your own game: the dash under way is only a step's

        /// The step the last press played (1-3, or BearRushStep), from the replicated Combo; 0: none now.
        public static int BearStepOf(int combo) => combo & 7;

        /// How fast the steps go.
        public float BearPace(Player p) => Math.Max(0.5f, FireRate(p));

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

        /// Both paws at once, each its own half of the cone in one sweep, so an enemy is hit once; and the Bear's blow with them.
        void BearBoth(Player p, float aim, float reach, float arc, float dmg, float delay, float knock, float air, int extra, Action<Swing> bears)
        {
            float half = arc * MathX.Pi / 360f;
            int group = ++sweepCount;
            for (int k = 0; k < 3; k++)
            {
                Minion bear = null;
                if (k == 2 && (bear = JoinedBear(p)) == null)
                    break;
                float side = k == 0 ? 1f : -1f;  // the left paw from the left, the right from the right
                var s = BearSwipe(p, k == 2 ? aim : aim - side * half / 2f, reach, arc / 2f, dmg, side, extra);
                s.Delay = delay;
                s.Sweep = group;
                s.Knock = knock;
                s.Launch = air;
                s.LaunchAgain = air == BearRushAir;
                s.Sound = Sfx.BearMaul;
                s.Silent = k > 0;   // one sound for the lot
                if (k == 2)
                {
                    s.FromMinion = bear.Id;
                    s.NoFx = true;
                    bears(s);
                }
                QueueSwing(s);
            }
        }

        /// Host: one press of Fire with the Bear Totem: the next step of the chain.
        void FireBearClaws(Player p, float aim, float dmg, int extra)
        {
            p.SwingCount++;
            int last = BearStepOf(p.Combo);
            int step = last >= 1 && last < 3 && p.ComboT > 0f ? last + 1 : 1;
            float pace = BearPace(p);
            BearMoved(p, step, BearStepTime[step - 1] / pace + BearChainWindow);
            p.FireCd = BearStepTime[step - 1] / pace;
            float hit = p.Weapon.Damage * dmg * BearStepDmg[step - 1] / Defs.WeaponOf(WeaponId.BearTotem).Damage;
            if (step < 3)
            {
                var s = BearSwipe(p, aim, BearReach(p, extra), BearSwatArc, hit, step == 1 ? -1f : 1f, extra);  // the right paw rakes across (right to left), then the left rakes back
                s.Delay = BearSwatAt / pace;
                s.Knock = BearSwatKnock;
                QueueSwing(s);
                return;
            }
            BearJoin(p, aim, BearMaulAt / pace + 0.2f);
            BearBoth(p, aim, BearReach(p, extra, BearMaulReach), BearMaulArc, hit, BearMaulAt / pace, BearMaulKnock, BearMaulAir, extra, s =>
            {
                s.Circle = BearSlamR * p.Stats.ClawReachMult;
                s.CircleAt = BearSlamAhead;
            });
        }

        /// Host: a step starts: what every screen plays the move from.
        static void BearMoved(Player p, int step, float keep)
        {
            p.Combo = ((((p.Combo >> 3) + 1) & 31) << 3) | step;
            p.ComboT = keep;
        }

        // ---- The Bear beside you ----

        Minion BearOf(Player p)
        {
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Companion && m.Kind == MinionKind.Bear)
                    return m;
            return null;
        }

        /// Host: call the Bear to your side for `time` s, if it's near enough. It takes the side of you it's on.
        void BearJoin(Player p, float aim, float time)
        {
            var m = BearOf(p);
            if (m == null || m.Pos.FartherThan(p.Pos, BearJoinReach))
                return;
            p.BearJoinT = time;
            p.BearJoinAim = aim;
            p.BearJoinSide = Dot(m.Pos - p.Pos, V2.FromAngle(aim).Orthogonal()) >= 0f ? 1 : -1;
        }

        Minion JoinedBear(Player p) => p.BearJoinT > 0f ? BearOf(p) : null;

        /// Host, from the minions' tick: the Bear is doing a move with you: it runs at your side. False: it does as it likes.
        bool BearRuns(Minion m, Player owner, float dt)
        {
            if (owner.BearJoinT <= 0f || !m.Companion || owner.Downed || owner.Weapon.Id != WeaponId.BearTotem)
                return false;
            V2 dir = V2.FromAngle(owner.BearJoinAim), goal = owner.Pos + dir * 10f + dir.Orthogonal() * (BearJoinSide * owner.BearJoinSide);
            m.Pos = ClampToArena(m.Pos + (goal - m.Pos).LimitLength(BearJoinSpeed * dt), m.Def.Radius);
            m.Aim = owner.BearJoinAim;
            return true;
        }

        /// Host, every tick: the chain forgets its place, the Bear Rush's guard and cooldown and the Bear's part in a move run down.
        void TickBearClaws(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.BearRushT = Math.Max(0f, p.BearRushT - dt);
                p.BearRushWait = Math.Max(0f, p.BearRushWait - dt);
                p.BearJoinT = Math.Max(0f, p.BearJoinT - dt);
                if (p.Weapon.Id == WeaponId.BearTotem && BearStepOf(p.Combo) != 0 && ((p.ComboT -= dt) <= 0f || p.Downed))
                    p.Combo &= ~7;  // back to the first Swat (the step count stays)
            }
        }

        /// How much less damage `p` takes now (a Bear Rush running).
        public static float BearRushCut(Player p) => p.BearRushT > 0f ? BearRushGuard : 0f;

        // ---- Your own game ----

        /// Each step carries you in as it plays (a change in Combo's count is a new one), unless you're backing away.
        void LocalBearStep(Player me)
        {
            int count = me.Combo >> 3;
            bool step = bearCountSeen >= 0 && me.Weapon.Id == WeaponId.BearTotem && count != bearCountSeen;
            bearCountSeen = me.Weapon.Id == WeaponId.BearTotem ? count : -1;
            if (DashT <= 0f)
                bearStepping = false;
            int now = BearStepOf(me.Combo);
            V2 dir = V2.FromAngle(me.Aim), moved = me.Pos - bearPosWas;
            bearPosWas = me.Pos;
            if (!step || now < 1 || now > 3 || me.Downed || me.StunT > 0f || DashT > 0f || me.Parrying || Dot(moved, dir) < -1f)
                return;
            float time = (now == 3 ? BearMaulAt : BearSwatAt) / BearPace(me);
            V2 to = ClampToArena(me.Pos + dir * BearStepIn[now - 1], me.Def.BodyR);
            DashDir = dir;
            dashSpeed = BearStepIn[now - 1] / time;
            DashT = to.DistanceTo(me.Pos) / dashSpeed;
            bearStepping = true;
        }

        /// Your own game: Alt with the Bear Totem. Charges you along your aim and tells the host. True when it used the key.
        bool LocalBearRush(Player me, V2 aimAt, bool pressed, float dt)
        {
            bearRushLocalCd = Math.Max(0f, bearRushLocalCd - dt);
            if (!pressed || me.Weapon.Id != WeaponId.BearTotem || bearRushLocalCd > 0f || DashT > 0f && !bearStepping)
                return false;
            bearRushLocalCd = BearRushCd;
            V2 d = aimAt - me.Pos;
            DashDir = d.IsZero ? V2.FromAngle(me.Aim) : d.Normalized();
            dashSpeed = BearRushDist / BearRushTime;
            DashT = BearRushTime;
            bearStepping = false;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.BearRush, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.BearRush);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        // ---- Bear Rush (Alt), on the host ----

        /// Host: Alt pressed with the Bear Totem: the tramples as the charge carries you (each lands wherever you are, or the Bear is, by
        /// then), then the double uppercut.
        void HostBearRush(Player p, V2 target)
        {
            if (p.Weapon.Id != WeaponId.BearTotem || p.Downed || p.StunT > 0f || p.BearRushWait > 0f || State == MatchState.GameOver)
                return;
            p.BearRushWait = BearRushCd;
            p.BearRushT = BearRushFinAt + 0.15f;
            BearMoved(p, BearRushStep, BearRushFinAt + 0.45f);  // (Fire starts its chain over after it)
            int extra = ExtraShots(p);
            float aim = (target - p.Pos).IsZero ? p.Aim : (target - p.Pos).Angle;
            float k = p.Weapon.Damage * p.Stats.DmgMult / Defs.WeaponOf(WeaponId.BearTotem).Damage;
            p.FireCd = Math.Max(p.FireCd, BearRushFinAt + 0.2f);  // no Fire while it runs
            pendingSwings.RemoveAll(s => s.Owner == p.Id && s.ClawSide != 0f && s.Delay > 0f);  // (a step still winding up never lands)
            BearJoin(p, aim, BearRushFinAt + 0.2f);
            var bear = JoinedBear(p);
            for (int i = 0; i < BearRushHits; i++)
            {
                int group = ++sweepCount;
                for (int j = 0; j < (bear == null ? 1 : 2); j++)
                {
                    var s = BearSwipe(p, aim, BearReach(p, extra, BearRushReach - p.Weapon.Reach), BearRushArc, BearRushDmg * k, i % 2 == 0 ? -1f : 1f, extra);
                    s.Delay = BearRushTime * (i + 0.15f) / BearRushHits;
                    s.Sweep = group;
                    s.Knock = BearRushCarry;
                    s.Drive = true;
                    if (j == 1)
                    {
                        s.FromMinion = bear.Id;
                        s.NoFx = s.Silent = true;
                    }
                    QueueSwing(s);
                }
            }
            BearBoth(p, aim, BearReach(p, extra, BearRushFinReach - p.Weapon.Reach), BearRushFinArc, BearRushFinDmg * k, BearRushFinAt, BearRushShove, BearRushAir, extra, s => s.HalfArc = BearRushFinArc * MathX.Pi / 360f);
        }

        /// Host, from LandSwing: a trample drives `e` along `dir`, far enough that it's still in front when the next one lands.
        void RushDrive(Enemy e, V2 from, V2 dir, float far, float body)
        {
            float ahead = Dot(e.Pos + e.KnockLeft - from, dir), room = body + e.Radius + BearRushDist / BearRushTime * KnockTime;  // (as far as you run while it slides)
            KnockEnemy(e, dir * Math.Max(0f, Math.Min(room - ahead, far * 3f)));
        }

        /// WeaponDef.BotAlt: a Bear Rush into two or more enemies just ahead, or a boss in reach.
        static bool BearTotemBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            var e = v.ShootAt;
            if (late || e == null || g.bearRushLocalCd > 0f || g.BotDanger > 2f)
                return false;
            bool worth = g.EnemiesAhead(me, BearRushDist * 0.7f, 0.6f) >= 2 || e.Def.IsBoss && v.ShootD < BearRushDist * 0.7f;
            return g.Tap(worth, BearRushCd);
        }
    }
}
