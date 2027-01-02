using System;
using System.Collections.Generic;

namespace Arena
{
    /// The tank Hemomancer's Blood Blast (the 4th weapon key; Docs/BloodBlast.md, Docs/BloodBlastRework.md; the moves' times and numbers:
    /// BloodBlastMotion.cs): his own blood forged into another weapon every step, a chain that never times out:
    ///   1 Reaper's Hook: a scythe right round in front of him that hauls them in.
    ///   2 Red Talons: two rakes that leave wounds hanging in the air; those burst.
    ///   3 Bonesaws: two toothed wheels weave out through the crowd and burst at the end.
    ///   4 Briar Patch: fists into the floor, and ranks of thorns run out and throw up what they reach.
    ///   5 Blood Moon: a somersault with a crescent as tall as he is, down along a line: thrown up and stunned. Then 1 again.
    /// Every press costs its step's share of max health (PayHealth). Every press adds one blood stack (Enemy.BlastStacks, up to
    /// BlastStackMax) to each enemy it hits, however many of its cuts land (Enemy.BlastPress). The stacks are the last Blood Blast
    /// user's to hit it (Enemy.BlastOwner); when the enemy dies (BlastKill, the Hemomancer's KitDef.OnKill) its blood flies back
    /// to them as a Blood Vortex and heals BlastHealPerStack a stack as it arrives, BlastReturnTime later (TickBloodBlast).
    /// The step is the host's (Player.BlastStep) and is mirrored in Player.Combo for the look: the step in the low 3 bits, a count of presses in
    /// the next 4, and the top bit turns over with every Crimson Tide. What a step has going after its swings is a BlastRun.
    /// The parry takes back a step that hasn't landed: the next press plays it again.
    /// Alt (the weapon-action key, Msg.WeaponDash WeaponAlt.Tide), Crimson Tide: TideCost of max health and a TideCd cooldown. A wave rises under
    /// him and carries him TideFar px along his aim (your own game moves you: LocalTideRide); everyone it meets is hit, stacked and swept along in
    /// front (Heavies are hit and left behind), and where it comes down it hits again, throws them up and stuns them. Blood out of each of them
    /// then flies home and heals TideDrink of max health, from TideDrinks enemies at most.
    /// Extra projectiles: +15% damage and reach each (BlastGrow), the Tide's too.
    public partial class Game
    {
        /// Its entry (HemomancerWeapons, Hemomancer.cs): its numbers, its place in the lobby and its text.
        static WeaponDef BloodBlastDef() => new WeaponDef
        {
            Damage = 36f, FireInterval = 0.8f, Reach = 152f, BotRange = 120f,
            Id = WeaponId.BloodBlast, Kit = Kit.Hemomancer, Role = Role.Tank, Choice = 3, Melee = true,
            BotAlt = BloodBlastBotAlt,
            Range = (g, p, w, x) => g.BlastNextReach(p),
            Name = "Blood Blast",
            Desc = "Primary Fire: Your blood takes another shape every click: a scythe that hauls them in, claws, bonesaws, a patch of thorns and a falling blood moon. Every click marks the enemies it hits, and their deaths heal you.\n\nAlternative Fire: Crimson Tide: spend health to ride a wave of blood that sweeps enemies along, breaks over them and brings their blood home to you.",
            ExtraDesc = "+15% damage and reach",
        };

        /// Its upgrade card (HemomancerCards, Hemomancer.cs).
        static UpgradeDef BloodBlastCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.BloodBlast }, MaxStacks = 2, Name = "Blood Harvest", Desc = "The Blood Blast's stacks heal 1 more each, and an enemy holds 5 more",
            Apply = s => { s.BlastHealBonus += 1f; s.BlastCapBonus += 5; } };

        public const int BlastSteps = BlastMotion.Steps, BlastStackMax = 10, BlastTideBit = 128;
        public const float BlastHealPerStack = 2f, BlastReturnTime = 0.97f, BlastGrow = 0.15f;
        public const float BlastFxTail = 0.45f, BlastReturnFx = 1.15f;  // how long a step's effect outlasts it; the Blood Vortex's whole show (it lands at BlastReturnTime)
        public const float BlastHitFx = 0.5f, BlastDrinkTime = 0.36f, BlastDrinkFx = 0.62f;  // a hit's blood; blood flying home from a Tide, and its whole show
        static readonly Sfx[] BlastSfx = { Sfx.None, Sfx.BlastHook, Sfx.BlastTalons, Sfx.BlastSaws, Sfx.BlastBriar, Sfx.BlastMoon };
        static readonly Rgba BlastRed = new Rgba(0.88f, 0.12f, 0.24f);

        class BlastReturn
        {
            public int Owner, Stacks;
            public float T, Heal;  // Heal > 0: a Tide's drink, this much
        }

        /// A step being played: what it does between and after its swings.
        sealed class BlastRun
        {
            public int Owner, Step, Press, Done;  // Done: how many of its moments have been
            public float T, Pace, Aim, Dmg, Far;
            public V2 O;
            public bool Hit;
            public readonly Dictionary<int, float> Last = new Dictionary<int, float>();  // who it has struck, and when last
            public readonly Dictionary<int, int> Bites = new Dictionary<int, int>();
        }

        readonly List<BlastReturn> blastReturns = new List<BlastReturn>();
        readonly List<BlastRun> blastRuns = new List<BlastRun>();
        int blastPresses;  // host: every Blood Blast press gets its own number (Swing.BlastPress), so one press stacks an enemy once

        /// The Blood Blast step in `combo` (1-5; 0 none yet).
        public static int BlastStepOf(int combo) => combo & 7;

        /// The step the next press plays (from the replicated Combo, so every game agrees).
        public static int BlastNextStep(Player p) => BlastStepOf(p.Combo) % BlastSteps + 1;

        /// How far its moves go against their base: reach upgrades, and +15% for each extra projectile.
        public float BlastFar(Player p) => MeleeReach(p, 1f + BlastGrow * ExtraShots(p));

        /// How far the next press reaches (the aim line).
        public float BlastNextReach(Player p) => BlastMotion.Of(BlastNextStep(p)).Reach * BlastFar(p);

        /// What a step costs `p` (step 1-5).
        public static float BlastCost(Player p, int step) => p.MaxHp * BlastMotion.Of(step).Cost;

        static void SetBlastStep(Player p, int step)
        {
            p.BlastStep = (byte)step;
            p.Combo = p.Combo & ~7 | step;
        }

        /// Host: one press of fire with the Blood Blast (from FireBloodWeapon): the next step of the chain.
        void FireBloodBlast(Player p, float aim, float dmg, int extra)
        {
            var w = p.Weapon;
            int step = p.BlastStep == 0 ? 1 : BlastNextStep(p);  // never times out: always the next step (fresh: the first)
            var m = BlastMotion.Of(step);
            p.Combo = p.Combo & BlastTideBit | (((p.Combo >> 3) + 1) & 15) << 3;
            SetBlastStep(p, step);
            float pace = FireRate(p), far = BlastFar(p);
            p.FireCd = m.Dur / pace;
            if (!casting)  // the weapon is your own blood
            {
                float paid = PayHealth(p, BlastCost(p, step), w.Name);
                if (paid >= 1f)
                    BroadcastFx(FxKind.Bleed, p.Pos, new V2(p.Id, 0f), BlastRed, paid, 0.55f, Sfx.None);
            }
            var run = new BlastRun { Owner = p.Id, Step = step, Press = ++blastPresses, Pace = pace, Aim = aim, Dmg = w.Damage * dmg * (1f + BlastGrow * extra), Far = far, O = p.Pos };
            blastRuns.Add(run);
            BroadcastFx(FxKind.BlastCut, p.Pos, p.Pos + V2.FromAngle(aim) * (m.Reach * far), BlastRed, p.Id * 10 + step, m.Dur / pace + BlastFxTail, BlastSfx[step]);
            switch (step)
            {
                case BlastMotion.Hook:
                {
                    int sweep = ++sweepCount;
                    for (int i = 0; i < BlastMotion.HookSlices; i++)  // from his right to his left, as the blade goes
                    {
                        float u = i / (BlastMotion.HookSlices - 1f), each = BlastMotion.HookHalf * 2f / BlastMotion.HookSlices;
                        var s = BlastSwing(p, run, (BlastMotion.HookHalf - each * (i + 0.5f)) * MathX.Pi / 180f, m.Reach, each + 2f, BlastMotion.HookMult, BlastMotion.HookFrom + (BlastMotion.HookTo - BlastMotion.HookFrom) * u);
                        s.NoKnock = true;  // (it hauls them in: BlastLanded)
                        s.Sweep = sweep;
                        s.Slice = i > 0;
                        QueueSwing(s);
                    }
                    break;
                }
                case BlastMotion.Talons:
                    for (int i = 0; i < 2; i++)
                    {
                        var s = BlastSwing(p, run, 0f, m.Reach, BlastMotion.RakeHalf * 2f, BlastMotion.RakeMult, i == 0 ? BlastMotion.RakeOne : BlastMotion.RakeTwo);
                        s.Knock = 8f;
                        s.Slice = i > 0;
                        QueueSwing(s);
                    }
                    break;
                case BlastMotion.Moon:
                {
                    var s = BlastSwing(p, run, 0f, m.Reach, 0f, BlastMotion.MoonMult, BlastMotion.MoonAt);
                    s.HalfWidth = BlastMotion.MoonHalf;
                    s.Heavy = s.StarStun = s.LaunchAgain = true;
                    s.Knock = 30f;
                    s.Launch = BlastMotion.MoonLaunch;
                    s.Stun = BlastMotion.MoonLaunch + BlastMotion.MoonStun;
                    QueueSwing(s);
                    break;
                }
                default:
                    p.Run.ShotsFired++;  // (its run does the hitting)
                    break;
            }
        }

        Swing BlastSwing(Player p, BlastRun r, float aim, float reach, float arc, float mult, float at)
        {
            var s = NewSwing(p, aim, reach * (1f + BlastGrow * ExtraShots(p)), arc, r.Dmg * mult);
            s.BlastPress = r.Press;
            s.NoFx = s.Silent = true;  // drawn and heard from the press's FxKind.BlastCut
            s.FollowAim = true;  // (`aim` is off where he aims as it lands)
            s.Delay = at / r.Pace;
            return s;
        }

        /// Host: a Blood Blast cut hit `e` (from LandSwing): one stack per press, up to BlastStackMax; the stacks go to `p`. The Hook hauls it in.
        void BlastLanded(Player p, Enemy e, Swing s)
        {
            V2 dir = V2.FromAngle(s.Aim), way = s.HalfWidth > 0f ? dir : AwayFrom(e.Pos, p.Pos, dir);
            if (s.Sweep > 0)
            {
                float room = e.Pos.DistanceTo(p.Pos) - e.Radius - p.Def.BodyR - 6f;
                if (Heavy(e))
                    RockBack(e, way * -BlastMotion.HookPull);
                else if (room > 0f)
                    KnockEnemy(e, way * -Math.Min(BlastMotion.HookPull, room));
                way = way.Orthogonal();  // (the way the blade goes)
            }
            BlastBlood(e, way, s.HalfWidth > 0f ? 1.3f : 1f, s.BlastPress);
            StackBlast(p, e, s.BlastPress);
        }

        /// What a hit throws out of `e` along `way` (FxKind.BlastHit), and one wet splat a press that lands.
        void BlastBlood(Enemy e, V2 way, float much, int press)
        {
            BroadcastFx(FxKind.BlastHit, e.Pos, e.Pos + way, BlastRed, much, BlastHitFx, press != blastHitSfx ? Sfx.BlastHit : Sfx.None);
            blastHitSfx = press;
        }

        int blastHitSfx;

        /// A hit with no swing of its own: the wounds bursting, a wheel's bite, a thorn, the Tide. False: its shield took it.
        bool BlastStrike(Player p, Enemy e, float dmg, V2 from, V2 way, float knock, float launch, int press, float much = 1f, bool again = false)
        {
            if (BlocksShot(e, from))
            {
                WearShield(e, dmg);
                return false;
            }
            HurtEnemy(e, dmg, p.Id);
            ModHit(e, p.Id, dmg, Defs.KnightSlash, way);
            Daze(e);
            if (launch > 0f)
                Launch(e, launch, again && e.Stand == null);
            if (knock > 0f)
                PushFoe(e, way * knock);
            p.MeleeGraceT = Math.Max(p.MeleeGraceT, MeleeContactGrace);
            BlastBlood(e, way, much, press);
            StackBlast(p, e, press);
            return true;
        }

        /// Host, every tick: what the steps have going.
        void TickBlastRuns(float dt)
        {
            if (blastRuns.Count == 0)
                return;
            string was = CreditTo("weapon");
            for (int i = blastRuns.Count - 1; i >= 0; i--)
            {
                var r = blastRuns[i];
                var p = PlayerOrNull(r.Owner);
                r.T += dt * r.Pace;
                if (p == null || p.Downed || p.Weapon.Id != WeaponId.BloodBlast && r.T < BlastMotion.Of(r.Step).Lands || !RunBlast(p, r))
                    blastRuns.RemoveAt(i);
            }
            CreditTo(was);
        }

        bool RunBlast(Player p, BlastRun r)
        {
            if (r.T < (r.Step == BlastMotion.Talons ? BlastMotion.RakeTwo : r.Step == BlastMotion.Saws ? BlastMotion.SawGo : BlastMotion.BriarAt))
            {
                r.O = p.Pos;  // (it goes from where he is, and where he aims, as it leaves him)
                r.Aim = p.Aim;
            }
            V2 dir = V2.FromAngle(r.Aim), right = -dir.Orthogonal();
            switch (r.Step)
            {
                case BlastMotion.Talons:
                    if (r.T < BlastMotion.RakePop)
                        return true;
                    BlastBurst(p, r, r.O + dir * (BlastMotion.PopX * r.Far), BlastMotion.PopR * r.Far, BlastMotion.PopMult, BlastMotion.PopKnock, 0f);
                    return false;
                case BlastMotion.Saws:
                    if (r.T < BlastMotion.SawGo)
                        return true;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        BlastMotion.SawAt(r.T, side, out float x, out float y);
                        V2 at = r.O + (dir * x + right * y) * r.Far;
                        CutBulletsInCircle(at, BlastMotion.SawR);
                        foreach (var e in FoesInCircle(at, BlastMotion.SawR, by: p.Id))
                        {
                            r.Bites.TryGetValue(e.Id, out int bites);
                            if (bites >= BlastMotion.SawBites || r.Last.TryGetValue(e.Id, out float last) && r.T - last < BlastMotion.SawGap || WallCuts(r.O, e.Pos, e.Radius))
                                continue;
                            r.Last[e.Id] = r.T;
                            if (!BlastStrike(p, e, r.Dmg * BlastMotion.SawMult, r.O, dir, 5f, 0f, r.Press, 0.6f))
                                continue;
                            r.Bites[e.Id] = bites + 1;
                            BlastCounts(p, r, 1, BlastMotion.SawMult);
                        }
                    }
                    if (r.T < BlastMotion.SawEnd)
                        return true;
                    BlastBurst(p, r, r.O + dir * (BlastMotion.SawBurstX * r.Far), BlastMotion.SawBurstR * r.Far, BlastMotion.SawBurstMult, 20f, 0.3f);
                    return false;
                case BlastMotion.Briar:
                    while (r.Done < BlastMotion.BriarRanks && r.T >= BlastMotion.BriarWhen(r.Done))
                    {
                        int i = r.Done++;
                        float x = BlastMotion.BriarX + BlastMotion.BriarStep * i, wide = BlastMotion.BriarWide(i) + 10f;
                        V2 a = r.O + dir * (i == 0 ? 0f : (x - BlastMotion.BriarStep) * r.Far), b = r.O + dir * ((x + 16f) * r.Far);
                        CutBulletsInCircle((a + b) * 0.5f, wide * r.Far);
                        int hits = 0;
                        foreach (var e in FoesInBox(a, b, wide * r.Far, by: p.Id))
                            if (!r.Last.ContainsKey(e.Id) && !WallCuts(r.O, e.Pos, e.Radius))
                            {
                                r.Last[e.Id] = r.T;
                                if (BlastStrike(p, e, r.Dmg * BlastMotion.BriarMult, r.O, AwayFrom(e.Pos, r.O, dir), 14f, BlastMotion.BriarLaunch, r.Press, 1.1f))
                                    hits++;
                            }
                        BlastCounts(p, r, hits, BlastMotion.BriarMult);
                    }
                    return r.Done < BlastMotion.BriarRanks;
                default:
                    return r.T < BlastMotion.Of(r.Step).Dur;  // (its swings do it)
            }
        }

        /// Everything round `at` thrown out from it.
        void BlastBurst(Player p, BlastRun r, V2 at, float reach, float mult, float knock, float launch)
        {
            int hits = 0;
            CutBulletsInCircle(at, reach);
            foreach (var e in FoesInCircle(at, reach, by: p.Id))
                if (!WallCuts(r.O, e.Pos, e.Radius) && BlastStrike(p, e, r.Dmg * mult, r.O, AwayFrom(e.Pos, at, V2.FromAngle(r.Aim)), knock, launch, r.Press))
                    hits++;
            BlastCounts(p, r, hits, mult);
        }

        /// A run's strike landed on `hits` of them: the feel of it, and (Bonesaws, Briar Patch) once for the accuracy.
        void BlastCounts(Player p, BlastRun r, int hits, float mult)
        {
            if (hits == 0)
                return;
            MeleeWeightCue(p, hits, r.Dmg * mult);
            if (!r.Hit && r.Step != BlastMotion.Talons)
                p.Run.ShotsHit++;
            r.Hit = true;
        }

        /// The step under way goes no further. One that hadn't landed yet is played again by the next press.
        void StopBlastStep(Player p)
        {
            var r = blastRuns.FindLast(q => q.Owner == p.Id);
            if (r == null)
                return;
            if (r.T < BlastMotion.Of(r.Step).Lands)
            {
                SetBlastStep(p, r.Step - 1);
                p.FireCd = 0f;
                blastRuns.Remove(r);
                pendingSwings.RemoveAll(s => s.Owner == p.Id && s.BlastPress == r.Press);
            }
        }

        /// The most stacks one enemy can hold for `p` (Blood Harvest: +5 a card).
        public static int BlastStackCap(Player p) => BlastStackMax + p.Stats.BlastCapBonus;

        /// What each stack heals `p` (Blood Harvest: +1 a card).
        public static float BlastHealOf(Player p) => BlastHealPerStack + p.Stats.BlastHealBonus;

        /// One blood stack on `e` for press number `press` (once a press), the stacks now `p`'s.
        void StackBlast(Player p, Enemy e, int press)
        {
            if (e.BlastPress == press || e.Hp <= 0f)
                return;  // this press already stacked it
            e.BlastPress = press;
            e.BlastOwner = p.Id;
            if (e.BlastStacks < BlastStackCap(p))
                e.BlastStacks++;
        }

        /// Host, an enemy died (HemomancerKit.OnKill): its stacks' blood flies back to their owner (a Blood Vortex) and heals on arrival.
        void BlastKill(Enemy e)
        {
            int n = e.BlastStacks;
            e.BlastStacks = 0;
            var p = PlayerOrNull(e.BlastOwner);
            if (n <= 0 || p == null || p.Downed)
                return;
            blastReturns.Add(new BlastReturn { Owner = p.Id, Stacks = n, T = BlastReturnTime });
            BroadcastFx(FxKind.BlastReturn, e.Pos, new V2(p.Id, n), BlastRed, e.Radius, BlastReturnFx, Sfx.BlastReturn);  // the Blood Vortex (Game/BloodBlastLook.cs)
        }

        /// Host, every tick: the steps under way, and returning blood landing.
        void TickBloodBlast(float dt)
        {
            TickBlastRuns(dt);
            for (int i = blastReturns.Count - 1; i >= 0; i--)
            {
                var r = blastReturns[i];
                r.T -= dt;
                if (r.T > 0f)
                    continue;
                blastReturns.RemoveAt(i);
                var p = PlayerOrNull(r.Owner);
                if (p == null || p.Downed)
                    continue;
                if (r.Heal > 0f)
                    BroadcastSound(Sfx.BlastDrink);
                Heal(p, r.Heal > 0f ? r.Heal : r.Stacks * BlastHealOf(p), p, "Blood Blast");
            }
        }

        /// The weapon is put away (or you're down): the chain starts over.
        void ClearBloodBlast(Player p) => SetBlastStep(p, 0);

        // ---- Crimson Tide (Alt) ----

        public const float TideCost = 0.12f, TideCd = 8f, TideMult = 40f / 36f, TideCrashMult = 65f / 36f, TideKnock = 44f, TideLaunch = 0.58f, TideStun = 0.6f, TideDrink = 0.035f;
        public const int TideDrinks = 8;

        class TideRun
        {
            public int Owner, Press;
            public float Aim, T, Dmg, Far;
            public V2 Was;  // where he was last tick
            public readonly Dictionary<int, float> Hit = new Dictionary<int, float>();  // everyone it has hit, and how far ahead of him it carries them (below 0: it doesn't)
        }

        readonly List<TideRun> tideRuns = new List<TideRun>();
        float tideLocalCd, tideLocalT = -1f, tideLocalAim;  // your own game: until the Alt can go again (the ring under your feet; Game/TankAltLook.cs); the ride
        int tideBitSeen = -1;
        public float TideLocalCd => tideLocalCd;

        /// Your own game is on the wave: you face where it goes, and it has your feet.
        public bool TideHasMe => tideLocalT >= 0f && tideLocalT < BlastMotion.TideFree;

        /// Your own game: Alt with the Blood Blast. True when it sent something (LocalWeaponDash stops there).
        bool LocalTide(Player me, V2 aimAt, bool pressed, float dt)
        {
            tideLocalCd = Math.Max(0f, tideLocalCd - dt);
            if (!pressed || me.Weapon.Id != WeaponId.BloodBlast || tideLocalCd > 0f)
                return false;
            tideLocalCd = TideCd;
            V2 to = aimAt - me.Pos;
            tideLocalAim = to.IsZero ? me.Aim : to.Angle;
            SendWeaponAlt(WeaponAlt.Tide, aimAt);
            return true;
        }

        /// Your own game, as you would walk: the wave the host has raised (Combo's top bit has turned over) carries you.
        void LocalTideRide(Player me, float dt)
        {
            int bit = me.Weapon.Id == WeaponId.BloodBlast ? me.Combo & BlastTideBit : -1;
            if (tideBitSeen >= 0 && bit >= 0 && bit != tideBitSeen)
                tideLocalT = 0f;
            tideBitSeen = bit;
            if (tideLocalT < 0f)
                return;
            if (bit < 0 || me.Downed || me.StunT > 0f || tideLocalT >= BlastMotion.TideFree)
            {
                tideLocalT = -1f;
                return;
            }
            float was = tideLocalT, far = BlastFar(me);
            tideLocalT += dt;
            V2 dir = V2.FromAngle(tideLocalAim);
            me.Pos += dir * ((BlastMotion.TideGone(tideLocalT) - BlastMotion.TideGone(was)) * far);
            if (tideLocalT < BlastMotion.TideFrom || was >= BlastMotion.TideCrash)
                return;
            DashDir = dir;
            dashSpeed = 0f;  // (the dash adds nothing: the wave has moved you)
            DashT = dt * 2f;
        }

        /// WeaponDef.BotAlt: Crimson Tide into two or more ahead or the boss in its reach, when the health it costs can be
        /// spared and nothing is about to land as it rises.
        static bool BloodBlastBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            var e = v.ShootAt;
            if (late || e == null || me.Hp < me.MaxHp * 0.5f || g.BotDanger > 2f || v.Incoming > 3 || g.tideLocalCd > 0f)
                return false;
            const float reach = BlastMotion.TideFar + BlastMotion.TideFront;
            bool worth = g.EnemiesAhead(me, reach, 0.6f) >= 2 || e.Def.IsBoss && v.ShootD < reach;
            return g.Tap(worth, TideCd);
        }

        /// Host: Alt pressed with the Blood Blast: pay, and the wave rises (TickTide).
        void HostTide(Player p, V2 target)
        {
            if (p.Weapon.Id != WeaponId.BloodBlast || p.Downed || p.StunT > 0f || p.BlastTideCd > 0f || State == MatchState.GameOver)
                return;
            StopBlastStep(p);
            p.BlastTideCd = TideCd;
            p.Combo ^= BlastTideBit;
            float paid = PayHealth(p, p.MaxHp * TideCost, "Crimson Tide");
            if (paid >= 1f)
                BroadcastFx(FxKind.Bleed, p.Pos, new V2(p.Id, 0f), BlastRed, paid, 0.55f, Sfx.None);
            float aim = (target - p.Pos).IsZero ? p.Aim : (target - p.Pos).Angle, far = BlastFar(p);
            tideRuns.Add(new TideRun { Owner = p.Id, Press = ++blastPresses, Aim = aim, Dmg = p.Weapon.Damage * p.Stats.DmgMult * (1f + BlastGrow * ExtraShots(p)), Far = far, Was = p.Pos });
            p.FireCd = BlastMotion.TideFree + 0.2f;  // no cuts till he's down
            p.Run.ShotsFired++;
            BroadcastFx(FxKind.BlastTide, p.Pos, p.Pos + V2.FromAngle(aim) * (100f * far), BlastRed, p.Id, BlastMotion.TideDur + BlastFxTail, Sfx.BlastTide);
        }

        /// Host, every tick: the waves, from where their riders are.
        void TickTide(float dt)
        {
            foreach (var p in Players.Values)
                p.BlastTideCd = Math.Max(0f, p.BlastTideCd - dt);
            if (tideRuns.Count == 0)
                return;
            string was = CreditTo("weapon");
            for (int i = tideRuns.Count - 1; i >= 0; i--)
            {
                var r = tideRuns[i];
                var p = PlayerOrNull(r.Owner);
                r.T += dt;
                if (p == null || p.Downed || p.StunT > 0f || p.Weapon.Id != WeaponId.BloodBlast || !RideTide(p, r, dt))
                    tideRuns.RemoveAt(i);
            }
            CreditTo(was);
        }

        bool RideTide(Player p, TideRun r, float dt)
        {
            V2 dir = V2.FromAngle(r.Aim), right = -dir.Orthogonal();
            float came = Math.Max(0f, Dot(p.Pos - r.Was, dir));
            r.Was = p.Pos;
            if (r.T < BlastMotion.TideFrom)
                return true;
            p.MeleeGraceT = Math.Max(p.MeleeGraceT, MeleeContactGrace);  // (into the thick of them)
            var foes = SnapFoes(p.Id);
            if (r.T < BlastMotion.TideCrash)
            {
                CutBulletsInCircle(p.Pos + dir * (30f * r.Far), 50f * r.Far);
                foreach (var e in foes)
                {
                    if (!Targetable(e))
                        continue;
                    V2 rel = e.Pos - p.Pos;
                    float x = Dot(rel, dir), y = Dot(rel, right);
                    if (!r.Hit.TryGetValue(e.Id, out float ahead))
                    {
                        float bow = y * y * 0.002f;  // (the wave's ends hang back)
                        if (x < -30f || x > (BlastMotion.TideFront - bow) * r.Far + e.Radius || Math.Abs(y) > BlastMotion.TideHalf * r.Far + e.Radius * 0.5f || WallCuts(p.Pos, e.Pos, e.Radius))
                            continue;
                        bool took = BlastStrike(p, e, r.Dmg * TideMult, p.Pos, dir, 0f, Math.Max(0.3f, BlastMotion.TideCrash - r.T), r.Press);
                        r.Hit[e.Id] = ahead = took && !Heavy(e) && e.Def.Speed > 0f && e.Stand == null ? 30f + 6f * (e.Id * 3 % 7) : -1f;
                        MeleeWeightCue(p, 1, r.Dmg * TideMult);
                    }
                    if (ahead < 0f)
                        continue;
                    V2 move = dir * Math.Max(0f, came + (ahead - x) * Math.Min(1f, 8f * dt));
                    e.KnockLeft = V2.Zero;
                    e.Pos = ClampToArena(e.Pos + move, e.Radius);
                    if (KnockWall(e, move) || x < -60f)
                        r.Hit[e.Id] = -1f;  // (a wall has it: the wave goes on without it)
                    Stun(e, 0.15f);
                }
                Free(foes);
                return true;
            }
            V2 at = p.Pos + dir * (BlastMotion.TideCrashX * r.Far);
            int hits = 0;
            CutBulletsInCircle(at, BlastMotion.TideCrashR * r.Far);
            foreach (var e in foes)
            {
                bool carried = r.Hit.TryGetValue(e.Id, out float ahead) && ahead >= 0f;
                if (!Targetable(e) || !carried && (e.Pos.FartherThan(at, BlastMotion.TideCrashR * r.Far + e.Radius) || WallCuts(p.Pos, e.Pos, e.Radius)))
                    continue;
                if (!BlastStrike(p, e, r.Dmg * TideCrashMult, p.Pos, AwayFrom(e.Pos, at - dir * 30f, dir), TideKnock, TideLaunch, r.Press, 1.3f, true))
                    continue;
                if (!e.Def.IsBoss)
                    Stun(e, TideLaunch + TideStun);
                if (++hits > TideDrinks)
                    continue;
                float wait = 0.2f + 0.045f * (hits - 1);
                blastReturns.Add(new BlastReturn { Owner = p.Id, T = wait + BlastDrinkTime, Heal = p.MaxHp * TideDrink });
                BroadcastFx(FxKind.BlastDrink, e.Pos, new V2(p.Id, hits), BlastRed, wait, wait + BlastDrinkFx, Sfx.None);
            }
            Free(foes);
            MeleeWeightCue(p, hits, r.Dmg * TideCrashMult);
            if (r.Hit.Count > 0 || hits > 0)
                p.Run.ShotsHit++;
            return false;
        }
    }
}
