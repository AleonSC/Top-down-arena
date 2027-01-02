using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Lance (Tank Knight): two stances, changed by a tap of Alt that is a move of its own (Docs/LanceRework.md; the motion is LanceMotion.cs, the look
    /// Game/LanceLook.cs and, in the 3D view, LanceMoves.cs and LanceFxLook.cs).
    ///   - Shield stance: Rim Jab, Shield Bash (the nearest punched back into the rest), Wide Sweep (the shaft swung flat across, batting enemies to your left),
    ///     Breaching Thrust (a wind-up, a step in, a 205 x 88 px box that shoves 160 px and stuns 1 s).
    ///   - Rush stance (Player.LanceRush): Running Thrust, Hoist (one lifted on the point and thrown into the rest: LanceRun), Ride Through (a dash that throws
    ///     them to both sides), Timber (the lance felled along a line: launches).
    ///     The next press counts once a move is Next of the way through; LanceChainWindow after a move ends without one, the chain
    ///     starts over. The step and a count of steps share Player.Combo with the Twin Blades (StepOf), and most moves carry you
    ///     forward on your own game (LocalLanceStep).
    ///   - Alt (the weapon-action key), each way ready again on its own: into Rush, Pole Vault (over their heads, landing point first); into Shield, Hook & Haul
    ///     (the lance shoots out to the enemy nearest your cursor, up to HookRange, and hauls it onto the shield: a bash; your next press is then the
    ///     Breaching Thrust, Player.LancePrimed). One too heavy to haul (HookFlies) hauls you: in the air and untouchable, to its edge, shield first (LocalHookFly).
    ///   - Impact: an enemy a Lance swing shoved that is still sliding fast (ImpactArmed px or more of the push left) and meets
    ///     another enemy: both take ImpactDmg and the one it hits slides on with ImpactCarry of the push (armed too, so a good
    ///     shove bowls a line). Into a wall: WallImpactDmg and a WallImpactStun. Heavy enemies and bosses aren't
    ///     shoved, so they never take it (Knock.cs calls in from TickKnock).
    public partial class Game
    {
        /// Its entry (KnightWeapons, Knight.cs): its numbers, its place in the lobby and its text.
        static WeaponDef LanceDef() => new WeaponDef
        {
            Damage = 14f, FireInterval = 0.24f, Reach = 178f, Grow = 30f,
            Id = WeaponId.Lance, Kit = Kit.Knight, Role = Role.Tank, Choice = 1, Melee = true,
            Range = LanceRange,
            BotAlt = LanceBotAlt,
            Name = "Lance",
            Desc = "Primary Fire: A four-step combo for each stance: the Shield stance keeps them off you, the Rush stance drives through them.\n\nAlternative Fire: Change stance with a move: vault over them into Rush, hook one onto your shield to go back (a boss hauls you in instead).",
            ExtraDesc = "The Breaching Thrust and Timber: +30 px reach, 24 px wider and +60 px knockback (Timber +30 px)",
        };

        /// Its upgrade card (KnightCards, Knight.cs).
        static UpgradeDef LanceCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Lance }, MaxStacks = 2, Name = "Breacher", Desc = "Breaching Thrust shoves 30% farther, and Impact damage is 50% higher",
            Apply = s => { s.BreachKnockMult += 0.3f; s.ImpactMult += 0.5f; } };

        public const float LanceChainWindow = 0.7f;
        public const float LanceJabHalfWidth = 16f, LanceJabKnock = 30f, LanceSweepKnock = 85f;
        public const int LanceSweepSteps = 8, LanceRideSteps = 7;
        public const float BreachExtraReach = 27f, BreachHalfWidth = 44f, BreachKnock = 160f, BreachStun = 1f;
        public const float LanceBashReach = 130f, LanceBashArc = 70f, LanceBashKnock = 80f, LanceBashStun = 0.4f, LanceRunHalfWidth = 20f, LanceRunKnock = 55f;
        public const float HoistReach = 156f, HoistHalfWidth = 26f, HoistRadius = 62f, HoistKnock = 50f, LanceRideReach = 120f, LanceRideHalfWidth = 32f, LanceRideKnock = 72f, LanceRideStun = 0.5f;
        public const float TimberExtraReach = 72f, TimberHalfWidth = 30f, TimberKnock = 44f, TimberLaunch = 0.6f, VaultReach = 104f, VaultHalfWidth = 40f, VaultKnock = 76f, VaultStun = 0.5f;
        /// Each move against the weapon's Damage (14), by LanceMove - 1: 14, 12, 16, 40; 16, 20, 24, 44; Pole Vault 22; Hook & Haul 10, and 10 more with the bash.
        public static readonly float[] LanceMult = { 1f, 12f / 14f, 16f / 14f, 40f / 14f, 16f / 14f, 20f / 14f, 24f / 14f, 44f / 14f, 22f / 14f, 10f / 14f };
        public const float HookStand = 14f, HookIn = 10f;  // on one too heavy to haul: how far off its edge you land, past your own; how deep the point sits
        public const float HookRange = 260f, HookStun = 0.8f, HookHold = 62f, HookCooldown = 4f, HookMiss = 200f, VaultCooldown = 4f;
        public const float ImpactArmed = 34f, ImpactDmg = 10f, ImpactCarry = 0.7f, WallImpactDmg = 18f, WallImpactStun = 0.8f, ImpactFxTime = 1.1f;
        public static readonly Rgba LanceGlow = new Rgba(0.59f, 0.83f, 1f), LanceEmber = new Rgba(1f, 0.68f, 0.32f), LanceImpactCol = new Rgba(1f, 0.65f, 0.28f);

        /// A hook out after an enemy, or one on the Hoist's point.
        class LanceRun
        {
            public int Owner, Target;
            public LanceMove Move;
            public V2 Dir;
            public float T, Dmg;
            public bool Caught, Fly;  // on the point; the hook hauls its owner to who it caught
        }

        readonly List<LanceRun> lanceRuns = new List<LanceRun>();
        float hookLocalCd, vaultLocalCd, lanceSwitchT;  // your own game: until the key does each again, and until the one playing is over (the host checks its own)
        /// How long until a tap of Alt works (your own game): the move it would do now.
        public float LanceAltCd(Player me) => me.LanceRush ? hookLocalCd : vaultLocalCd;
        public static float LanceAltCooldown(Player p) => p.LanceRush ? HookCooldown : VaultCooldown;
        static Rgba LanceColor(Player p) => p.LanceRush ? LanceEmber : LanceGlow;

        /// WeaponDef.Range: how far the next press reaches.
        static float LanceRange(Game g, Player p, WeaponDef w, int extra)
        {
            int last = TwinBladesMotion.StepOf(p.Combo);
            switch (LanceMotion.Chain(p.LanceRush, p.LancePrimed ? 4 : last >= 1 && last < 4 ? last + 1 : 1))
            {
                case LanceMove.ShieldBash: return MeleeReach(p, LanceBashReach);
                case LanceMove.BreachingThrust: return MeleeReach(p, w.Reach + BreachExtraReach + w.Grow * extra);
                case LanceMove.Hoist: return MeleeReach(p, HoistReach);
                case LanceMove.Timber: return MeleeReach(p, w.Reach + TimberExtraReach + w.Grow * extra);
                default: return MeleeReach(p, w.Reach);
            }
        }

        /// Host: one press of the primary with the Lance (from FireKnightWeapon): the next move of the stance's chain.
        void FireLance(Player p, float aim, float dmg, int extra)
        {
            var w = p.Weapon;
            int last = TwinBladesMotion.StepOf(p.Combo);
            int step = p.LancePrimed ? 4 : last >= 1 && last < 4 && p.ComboT > 0f ? last + 1 : 1;
            p.LancePrimed = false;
            var m = LanceMotion.Chain(p.LanceRush, step);
            int count = ((p.Combo >> 3) + 1) & 31;
            p.Combo = (count << 3) | step;
            var d = LanceMotion.Of(m);
            p.ComboT = d.Dur + LanceChainWindow;
            p.FireCd = d.Dur * d.Next / FireRate(p);
            float hit = w.Damage * dmg * LanceMult[(int)m - 1], reach = w.Reach, half = 0f;
            var cry = Sfx.None;  // (the move's own sound, from the press)
            switch (m)
            {
                case LanceMove.RimJab:
                    LanceBox(p, aim, reach, LanceJabHalfWidth, hit, LanceMotion.JabHit, m, LanceJabKnock, Sfx.LanceJab);
                    break;
                case LanceMove.ShieldBash:
                    reach = LanceBashReach;
                    LanceBash(p, aim, hit, LanceMotion.BashHit, m, LanceBashKnock);
                    break;
                case LanceMove.WideSweep:
                    reach = LanceSweep(p, aim, hit, d);
                    break;
                case LanceMove.BreachingThrust:
                {
                    reach += BreachExtraReach + w.Grow * extra;
                    half = BreachHalfWidth + 12f * extra;
                    var s = LanceBox(p, aim, reach, half, hit, LanceMotion.BreachHit, m, (BreachKnock + 60f * extra) * p.Stats.BreachKnockMult, Sfx.None);  // Breacher: farther
                    s.Stun = BreachStun;
                    s.Heavy = true;
                    cry = Sfx.LanceBreach;
                    break;
                }
                case LanceMove.RunningThrust:
                    LanceBox(p, aim, reach, LanceRunHalfWidth, hit, LanceMotion.RunHit, m, LanceRunKnock, Sfx.LanceJab);
                    break;
                case LanceMove.Hoist:
                    reach = HoistReach;
                    lanceRuns.Add(new LanceRun { Owner = p.Id, Move = m, Target = -1, Dir = V2.FromAngle(aim), Dmg = hit });
                    break;
                case LanceMove.RideThrough:
                {
                    int group = ++sweepCount;  // (each enemy is hit once, as the point gets to it)
                    reach = LanceRideReach;
                    for (int i = 0; i < LanceRideSteps; i++)
                    {
                        var s = LanceBox(p, aim, reach, LanceRideHalfWidth, hit, LanceMotion.RideFrom + (LanceMotion.RideTo - LanceMotion.RideFrom) * i / (LanceRideSteps - 1), m, LanceRideKnock,
                            i == 0 ? Sfx.LanceSweep : Sfx.None);
                        s.Sweep = group;
                        s.Stun = LanceRideStun;
                    }
                    break;
                }
                default:
                {
                    reach += TimberExtraReach + w.Grow * extra;
                    half = TimberHalfWidth + 12f * extra;
                    var s = LanceBox(p, aim, reach, half, hit, LanceMotion.TimberHit, m, TimberKnock + 30f * extra, Sfx.HammerSlam);
                    s.Launch = TimberLaunch;
                    s.Heavy = true;
                    break;
                }
            }
            LanceStepFx(p, aim, reach, half, m, cry);
        }

        /// The whole move, drawn from its age: Radius carries who and which move, the colour's alpha the half width of a finisher.
        void LanceStepFx(Player p, float aim, float reach, float half, LanceMove m, Sfx sound)
        {
            BroadcastFx(FxKind.LanceStep, p.Pos, p.Pos + V2.FromAngle(aim) * MeleeReach(p, reach), LanceColor(p).WithAlpha(half / 100f), p.Id * 16 + (int)m,
                LanceMotion.Of(m).Dur + (m == LanceMove.Timber ? 1f : LanceMotion.Recover), sound);
        }

        /// One hit of a move, `at` of the move's own time in. `sound` plays as it lands (Sfx.None: nothing).
        Swing LanceSwing(Player p, float aim, float reach, float arcDeg, float dmg, float at, LanceMove m, Sfx sound)
        {
            var s = NewSwing(p, aim, reach, arcDeg, dmg);
            s.Delay = LanceMotion.At(m, at);
            s.NoFx = true;  // the move's own effect draws it
            s.LanceKind = (byte)m;
            s.Sound = sound;
            s.StarStun = true;
            QueueSwing(s);
            return s;
        }

        /// A hit down the lance: a box `half` either side of the aim.
        Swing LanceBox(Player p, float aim, float reach, float half, float dmg, float at, LanceMove m, float knock, Sfx sound)
        {
            var s = LanceSwing(p, aim, reach, 0f, dmg, at, m, sound);
            s.HalfWidth = half;
            s.Knock = knock;
            s.Thrust = true;
            return s;
        }

        /// The shield punched out at what's in front.
        void LanceBash(Player p, float aim, float dmg, float at, LanceMove m, float knock)
        {
            var s = LanceSwing(p, aim, LanceBashReach, LanceBashArc, dmg, at, m, Sfx.VowBash);
            s.Knock = knock;
            s.Stun = LanceBashStun;
        }

        /// The Wide Sweep: LanceSweepSteps cones that follow the lance across, each landing when the motion has the lance there
        /// (LanceMotion's Wide Sweep), each enemy hit once. What they hit is batted along the sweep (LanceAcross). Returns the
        /// lance's reach from your centre.
        float LanceSweep(Player p, float aim, float hit, TwinBladesMotion.Step d)
        {
            int group = ++sweepCount;
            float from = LanceMotion.At(LanceMove.WideSweep, LanceMotion.SweepFrom), to = LanceMotion.At(LanceMove.WideSweep, LanceMotion.SweepTo);
            float a0 = LanceMotion.At(d, from).Rb, a1 = LanceMotion.At(d, to).Rb;
            float gap = Math.Abs(a1 - a0) / (LanceSweepSteps - 1), t = from, reach = 0f;
            for (int i = 0; i < LanceSweepSteps; i++)
            {
                float target = a0 + (a1 - a0) * i / (LanceSweepSteps - 1);
                while (t < to && (a1 < a0 ? LanceMotion.At(d, t).Rb > target : LanceMotion.At(d, t).Rb < target))
                    t += 0.002f;
                var m = LanceMotion.At(d, t);
                V2 tip = V2.FromAngle(m.Ra) * m.Rr + V2.FromAngle(m.Rb) * LanceMotion.Len;  // off the aim, from your centre
                reach = Math.Max(reach, tip.Length);
                var s = LanceSwing(p, aim + tip.Angle, tip.Length, gap * 1.15f * 180f / MathX.Pi, hit, t * LanceMotion.ShieldPace, LanceMove.WideSweep, i == 0 ? Sfx.LanceSweep : Sfx.None);
                s.Sweep = group;
                s.Knock = LanceSweepKnock;
                s.LanceAcross = aim + m.Rb + (a1 < a0 ? -1f : 1f) * MathX.Pi / 2f;
            }
            return reach;
        }

        /// Host, from LandSwing: which way a Lance swing pushes what it hit. The thrusts drive straight ahead; the Wide Sweep bats
        /// along its swing, a little outward; Ride Through and Timber throw to both sides of their line.
        static V2 LanceKnockDir(Swing s, V2 away, V2 dir)
        {
            switch ((LanceMove)s.LanceKind)
            {
                case LanceMove.WideSweep:
                    return (V2.FromAngle(s.LanceAcross) * 0.7f + (away.IsZero ? dir : away) * 0.45f).Normalized();
                case LanceMove.ShieldBash:
                case LanceMove.HookHaul:
                    return (dir + (away.IsZero ? dir : away) * 0.5f).Normalized();
                case LanceMove.RideThrough:
                case LanceMove.Timber:
                {
                    V2 side = new V2(-dir.Y, dir.X);
                    return (side * (Dot(away, side) < 0f ? -0.88f : 0.88f) + dir * 0.45f).Normalized();
                }
                default:
                    return dir;
            }
        }

        static bool LanceHeavy(LanceMove m) => m == LanceMove.BreachingThrust || m == LanceMove.Timber || m == LanceMove.PoleVault;

        /// Host: a Lance move (LanceMove; HookHaul: the hook catching) hit `hits` enemies. Sent as an effect that draws nothing: it carries the hit's
        /// sound, and the knight's own game holds the picture and shakes (Game/Juice.cs, LanceHitFeel).
        void LanceHitCue(Player p, LanceMove m, int hits, bool haul = false)
        {
            BroadcastFx(FxKind.LanceHit, p.Pos, new V2(p.Id, (int)m), LanceGlow, hits, 0.2f, haul ? Sfx.LanceHaul : LanceHeavy(m) ? Sfx.LanceHitHeavy : Sfx.LanceHitSfx);
        }

        /// Host, every tick: the Alt's cooldowns, hooks landing, one on the Hoist's point.
        void TickLance(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.LanceHookCd = Math.Max(0f, p.LanceHookCd - dt);
                p.LanceVaultCd = Math.Max(0f, p.LanceVaultCd - dt);
                if (p.LancePrimed && (p.Downed || p.Weapon.Id != WeaponId.Lance))
                    p.LancePrimed = false;
                if (p.LanceRush && p.Weapon.Id != WeaponId.Lance)
                    p.LanceRush = false;
            }
            for (int i = lanceRuns.Count - 1; i >= 0; i--)
            {
                var r = lanceRuns[i];
                r.T += dt;
                Player p;
                if (!Players.TryGetValue(r.Owner, out p) || p.Downed || p.Weapon.Id != WeaponId.Lance || (r.Move == LanceMove.Hoist ? TickHoist(r, p) : TickHook(r, p)))
                    lanceRuns.RemoveAt(i);
            }
        }

        /// True once it's over.
        bool TickHook(LanceRun r, Player p)
        {
            if (r.T < LanceMotion.At(LanceMove.HookHaul, LanceMotion.HookHit))
                return false;
            Enemy e;
            if (r.Target >= 0 && TryFoe(r.Target, out e) && e.Hp > 0f)
                LandHook(p, e, r.Dir, r.Fly);
            return true;
        }

        /// Hoist: the nearest on the lance's line is caught, heaved up over your head and thrown down into whoever is ahead: an Impact for all of them. Heavy
        /// enemies and bosses stay where they are, and take the Impact there.
        bool TickHoist(LanceRun r, Player p)
        {
            Enemy e;
            if (r.Target < 0)
            {
                if (r.T < LanceMotion.At(LanceMove.Hoist, LanceMotion.HoistCatch))
                    return false;
                e = HoistTarget(p, r.Dir);
                if (e == null)
                    return true;
                r.Target = e.Id;
                r.Caught = !Heavy(e) && e.Stand == null;
                WeaponHurt(e, r.Dmg, p.Id);
                ModHit(e, p.Id, r.Dmg, Defs.KnightSlash, r.Dir);
                if (r.Caught)
                    BroadcastFx(FxKind.LanceHoist, e.Pos, new V2(e.Id, p.Id), LanceEmber, 1f, LanceMotion.Of(LanceMove.Hoist).Dur, Sfx.LanceSweep);
                LanceHitCue(p, LanceMove.Hoist, 1);
            }
            V2 at = ClampToArena(p.Pos + r.Dir * LanceMotion.HoistAt(r.T).X, 14f);
            bool there = TryFoe(r.Target, out e) && e.Hp > 0f;
            if (!r.Caught && there)
                at = e.Pos;
            else if (there)
            {
                e.KnockLeft = V2.Zero;
                e.ImpactBy = 0;
                Stun(e, 0.25f);
                e.Pos = PushOutOfSolids(at, e.Radius * 0.8f);
            }
            if (r.T < LanceMotion.At(LanceMove.Hoist, LanceMotion.HoistLand))
                return false;
            float dmg = ImpactDmg * p.Stats.DmgMult * p.Stats.ImpactMult;
            foreach (var g in FoesInCircle(at, HoistRadius, by: p.Id))
            {
                WeaponHurt(g, dmg, p.Id);
                if (Heavy(g))
                {
                    PushFoeFrom(g, at, HoistKnock, r.Dir);
                    continue;
                }
                Stun(g, LanceBashStun);
                if (g != e)
                {
                    ShoveFrom(g, at, HoistKnock, r.Dir);
                    g.ImpactBy = p.Id + 1;
                    g.ImpactLast = there ? e.Id : -1;
                }
            }
            BroadcastFx(FxKind.LanceImpact, at, new V2(r.Target, -3), LanceImpactCol, dmg, ImpactFxTime, Sfx.LanceImpactSfx);
            return true;
        }

        /// The nearest enemy on the lance's line, within HoistReach.
        Enemy HoistTarget(Player p, V2 dir)
        {
            Enemy best = null;
            float bd = float.MaxValue, reach = MeleeReach(p, HoistReach);
            foreach (var e in AllFoes(by: p.Id))
            {
                if (!Targetable(e) || e.SpawnT > 0f)
                    continue;
                V2 d = e.Pos - p.Pos;
                float along = Dot(d, dir), off = Math.Abs(d.X * dir.Y - d.Y * dir.X);
                if (along < -e.Radius || along > reach + e.Radius || off > HoistHalfWidth + e.Radius || along >= bd || BlocksShot(e, p.Pos))
                    continue;
                bd = along;
                best = e;
            }
            return best;
        }

        /// The hook catches: the enemy is hurt, stunned (not bosses) and hauled to your shield (not heavies or bosses: those haul you, `fly`), and your
        /// next press is the Breaching Thrust.
        void LandHook(Player p, Enemy e, V2 dir, bool fly)
        {
            if (fly)
                p.InvulnT = Math.Max(p.InvulnT, LanceMotion.At(LanceMove.HookHaul, LanceMotion.HookHome - LanceMotion.HookHit) + 0.04f);
            float dmg = p.Weapon.Damage * p.Stats.DmgMult * LanceMult[(int)LanceMove.HookHaul - 1];
            WeaponHurt(e, dmg, p.Id);
            ModHit(e, p.Id, dmg, Defs.KnightSlash, dir * -1f);
            if (!e.Def.IsBoss)
                Stun(e, HookStun);
            if (!Heavy(e))
            {
                V2 to = ClampToArena(p.Pos + dir * HookHold, e.Radius);
                e.KnockLeft = V2.Zero;
                e.ImpactBy = 0;
                KnockEnemy(e, to - e.Pos);
            }
            else
                RockBack(e, dir * -RockHaul);
            p.LancePrimed = true;
            LanceHitCue(p, LanceMove.HookHaul, 1, true);
        }

        /// The enemy Hook & Haul from `p` aimed at `aimAt` goes for: the one nearest the aim point within HookRange of `p`, or null.
        Enemy HookTarget(Player p, V2 aimAt)
        {
            Enemy best = null;
            float bd = float.MaxValue;
            foreach (var e in Enemies.Values)
            {
                if (!Targetable(e) || e.Pos.FartherThan(p.Pos, HookRange + (Anchors(e) ? e.Radius : 0f)))  // (to the edge of a big one)
                    continue;
                float d = e.Pos.DistanceSq(aimAt);
                if (d < bd)
                {
                    bd = d;
                    best = e;
                }
            }
            return best;
        }

        /// Where a hook in `e` hauls `p` to: its edge, on the side `p` is on.
        V2 HookSpot(Player p, Enemy e, V2 side) => ClampToArena(e.Pos + side * (e.Radius + p.Def.BodyR + HookStand), p.Def.BodyR);

        /// Does a hook in `e` haul `p` to it, and not the other way? (Too heavy to haul, far enough off, and nothing in between.)
        bool HookFlies(Player p, Enemy e)
        {
            if (!Anchors(e) || OffTheFloor(e) || e.Pos.CloserThan(p.Pos, e.Radius + p.Def.BodyR + HookStand + 20f))
                return false;
            V2 to = HookSpot(p, e, (p.Pos - e.Pos).Normalized());
            return VoidAt(to) < 0 && !WallBetween(ActiveLayout, ShiftWallsNow, p.Pos, to);
        }

        /// Host: a tap of the weapon-action key with the Lance, aimed at `aimAt`: the move that changes stance, if it is ready.
        void HostLanceAlt(Player p, V2 aimAt)
        {
            if (p.Weapon.Id != WeaponId.Lance || (p.LanceRush ? p.LanceHookCd : p.LanceVaultCd) > 0f || p.Downed || p.StunT > 0f || p.ParryActive || State == MatchState.GameOver)
                return;
            LanceCancel(p);  // a move still winding up never lands
            p.LanceRush = !p.LanceRush;
            p.Combo &= ~7;
            p.ComboT = 0f;
            p.LancePrimed = false;
            var m = p.LanceRush ? LanceMove.PoleVault : LanceMove.HookHaul;
            var d = LanceMotion.Of(m);
            p.FireCd = Math.Max(p.FireCd, d.Dur * d.Next);
            V2 to = aimAt - p.Pos;
            float unit = p.Weapon.Damage * p.Stats.DmgMult;
            if (m == LanceMove.PoleVault)
            {
                V2 ahead = to.Length > 1f ? to.Normalized() : V2.FromAngle(p.Aim);
                p.LanceVaultCd = VaultCooldown;
                p.InvulnT = Math.Max(p.InvulnT, LanceMotion.At(m, LanceMotion.VaultHit));  // (over their heads)
                var s = LanceBox(p, ahead.Angle, VaultReach, VaultHalfWidth, unit * LanceMult[(int)m - 1], LanceMotion.VaultHit, m, VaultKnock, Sfx.LeapSlamLand);
                s.Stun = VaultStun;
                s.Heavy = true;
                LanceStepFx(p, ahead.Angle, VaultReach, 0f, m, Sfx.LeapSlamJump);
                return;
            }
            var e = HookTarget(p, aimAt);
            if (e != null)
                to = e.Pos - p.Pos;
            V2 dir = to.Length > 1f ? to.Normalized() : V2.FromAngle(p.Aim);
            p.LanceHookCd = HookCooldown;
            bool fly = e != null && HookFlies(p, e);
            lanceRuns.Add(new LanceRun { Owner = p.Id, Move = m, Target = e != null ? e.Id : -1, Dir = dir, Fly = fly });
            LanceBash(p, dir.Angle, unit * LanceMult[(int)m - 1], LanceMotion.HookBash, m, LanceBashKnock);
            // The throw and the haul, drawn from its age: Pos2 is where the enemy stood (HookIn px in from its edge, if it hauls you; the aim point on a miss).
            BroadcastFx(FxKind.LanceHook, p.Pos, fly ? e.Pos - dir * (e.Radius - HookIn) : e != null ? e.Pos : p.Pos + dir * HookMiss, LanceGlow, p.Id * 16 + (fly ? 2 : e != null ? 1 : 0),
                d.Dur + LanceMotion.Recover, Sfx.LanceHookOut);
        }

        /// What `p` has still winding up never lands, and nobody is on the point.
        void LanceCancel(Player p)
        {
            pendingSwings.RemoveAll(s => s.Owner == p.Id && s.LanceKind > 0 && s.Delay > 0f);
            lanceRuns.RemoveAll(r => r.Owner == p.Id && !r.Caught);
        }

        /// Raising the parry cancels the chain: back to its first move, one still winding up never lands (a primed thrust is kept).
        void ResetLanceChain(Player p)
        {
            p.Combo &= ~7;
            p.ComboT = 0f;
            p.FireCd = 0f;
            LanceCancel(p);
        }

        // --- Impact (from TickKnock) ------------------------------------------------------------------------------

        /// A Lance-shoved enemy still sliding fast meets another: both take ImpactDmg (a heavy one or a boss doesn't, and isn't
        /// moved), and the one it hits slides on with ImpactCarry of the push, armed in turn. Each pair meets once.
        void LanceBump(Enemy e)
        {
            foreach (var g in FoesInCircle(e.Pos, e.Radius + 1f, by: e.ImpactBy - 1))
            {
                if (g == e || g.Id == e.ImpactLast)
                    continue;
                Player owner;
                Players.TryGetValue(e.ImpactBy - 1, out owner);
                float dmg = ImpactDmg * (owner != null ? owner.Stats.DmgMult * owner.Stats.ImpactMult : 1f);  // (Breacher: harder)
                e.ImpactLast = g.Id;
                g.ImpactLast = e.Id;
                V2 left = e.KnockLeft;
                bool heavy = Heavy(g);
                if (!heavy)
                {
                    KnockEnemy(g, left * ImpactCarry);
                    g.ImpactBy = e.ImpactBy;
                }
                else
                    RockBack(g, left);
                e.KnockLeft = left * (1f - ImpactCarry);
                e.KnockSpeed *= 1f - ImpactCarry;
                WeaponHurt(e, dmg, e.ImpactBy - 1);
                if (!heavy)
                    WeaponHurt(g, dmg, e.ImpactBy - 1);
                BroadcastFx(FxKind.LanceImpact, (e.Pos + g.Pos) * 0.5f, new V2(e.Id, heavy ? -2 : g.Id), LanceImpactCol, dmg, ImpactFxTime, Sfx.LanceImpactSfx);
                return;
            }
        }

        /// A Lance-shoved enemy still sliding fast hits a wall at `at`: WallImpactDmg and a WallImpactStun (in place of the
        /// ordinary wall slam), and the slide stops.
        void LanceWallImpact(Enemy e, V2 at)
        {
            Player owner;
            Players.TryGetValue(e.ImpactBy - 1, out owner);
            float dmg = WallImpactDmg * (owner != null ? owner.Stats.DmgMult * owner.Stats.ImpactMult : 1f);
            e.KnockLeft = V2.Zero;
            e.KnockSpeed = 0f;
            Stun(e, WallImpactStun);
            WeaponHurt(e, dmg, e.ImpactBy - 1);
            BroadcastFx(FxKind.LanceImpact, at, new V2(e.Id, -1), LanceImpactCol, dmg, ImpactFxTime, Sfx.LanceWall);
            e.ImpactBy = 0;
            e.ImpactLast = -1;
        }

        // --- Your own game ------------------------------------------------------------------------------------------

        int lanceCountSeen = -1;
        float lanceStepWait = -1f, lanceStepFwd, lanceStepTime;
        V2 lanceStepDir;

        /// Most moves carry you forward while they play (the host counts the steps; a change in the count is a new one).
        void LocalLanceStep(Player me, float dt)
        {
            hookLocalCd = Math.Max(0f, hookLocalCd - dt);
            vaultLocalCd = Math.Max(0f, vaultLocalCd - dt);
            lanceSwitchT = Math.Max(0f, lanceSwitchT - dt);
            if (lanceStepWait >= 0f && (lanceStepWait -= dt) < 0f)
                StartLanceStep(me);
            int count = me.Combo >> 3;
            if (lanceCountSeen < 0 || me.Weapon.Id != WeaponId.Lance)
            {
                lanceCountSeen = count;
                lanceStepWait = -1f;
                return;
            }
            if (count == lanceCountSeen)
                return;
            lanceCountSeen = count;
            int step = TwinBladesMotion.StepOf(me.Combo);
            if (step < 1 || step > 4 || me.Downed || me.StunT > 0f || me.Parrying || KatanaStriking)
                return;
            LanceCarries(LanceMotion.Chain(me.LanceRush, step), V2.FromAngle(me.Aim));
        }

        /// A move of yours that has begun: when and how far it takes you.
        void LanceCarries(LanceMove m, V2 dir)
        {
            lanceStepDir = dir;
            lanceStepFwd = LanceMotion.Of(m).Fwd;
            lanceStepTime = LanceMotion.MoveTime(m);
            lanceStepWait = LanceMotion.MoveFrom(m);
        }

        void StartLanceStep(Player me)
        {
            lanceStepWait = -1f;
            if (me.Downed || me.StunT > 0f || DashT > 0f || me.Parrying || me.Weapon.Id != WeaponId.Lance)
                return;
            V2 to = ClampToArena(me.Pos + lanceStepDir * lanceStepFwd, me.Def.BodyR);
            DashDir = lanceStepDir;
            dashSpeed = lanceStepFwd / lanceStepTime;
            DashT = to.DistanceTo(me.Pos) / dashSpeed;
        }

        /// Your own game: a tap of the weapon-action key with the Lance. True when it did its move (and the key is used up).
        bool LocalLanceAlt(Player me, V2 aimAt, bool pressed)
        {
            if (me.Weapon.Id != WeaponId.Lance || !pressed || LanceAltCd(me) > 0f || lanceSwitchT > 0f || me.Downed || me.StunT > 0f || me.Parrying)
                return false;
            V2 to = aimAt - me.Pos;
            var m = me.LanceRush ? LanceMove.HookHaul : LanceMove.PoleVault;
            if (me.LanceRush)
                hookLocalCd = HookCooldown;
            else
                vaultLocalCd = VaultCooldown;
            lanceSwitchT = LanceMotion.Of(m).Dur * LanceMotion.Of(m).Next;
            var on = m == LanceMove.HookHaul ? HookTarget(me, aimAt) : null;
            if (on != null && HookFlies(me, on))
            {
                hookFly = on.Id;
                hookFlyT = 0f;
                aimAt = on.Pos;  // (so the host picks the same one)
            }
            else
                LanceCarries(m, to.Length > 1f ? to.Normalized() : V2.FromAngle(me.Aim));
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.Hook, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.Hook);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        int hookFly;     // who your hook is hauling you to, 0 nobody
        float hookFlyT;  // s since the press
        V2 hookSide;     // which side of them you come in on
        /// In the air behind your own hook, or just landed from it.
        public bool HookFlying => hookFly != 0 && hookFlyT >= LanceMotion.At(LanceMove.HookHaul, LanceMotion.HookHit);

        /// Every tick (LocalCling): the hook has hold of one too heavy to haul, and you're hauled to it; then you keep by it till the shield is in.
        void LocalHookFly(Player me, ref V2 move, float dt)
        {
            if (hookFly == 0)
                return;
            float from = LanceMotion.At(LanceMove.HookHaul, LanceMotion.HookHit), home = LanceMotion.At(LanceMove.HookHaul, LanceMotion.HookHome), was = hookFlyT;
            hookFlyT += dt;
            Enemy e;
            if (me.Weapon.Id != WeaponId.Lance || me.Downed || me.StunT > 0f || me.Parrying || DashT > 0f || hookFlyT > LanceMotion.At(LanceMove.HookHaul, LanceMotion.HookBash) + 0.03f
                || !Enemies.TryGetValue(hookFly, out e) || e.Hp <= 0f || OffTheFloor(e))
            {
                hookFly = 0;
                return;
            }
            move = V2.Zero;
            if (hookFlyT < from)
            {
                hookSide = AwayFrom(me.Pos, e.Pos, V2.FromAngle(me.Aim + MathX.Pi));
                return;
            }
            V2 go = HookSpot(me, e, hookSide) - me.Pos;
            if (go.Length > HookRange + 60f)
            {
                hookFly = 0;  // (it has blinked away)
                return;
            }
            float a = HookEase((was - from) / (home - from)), b = HookEase((hookFlyT - from) / (home - from));
            iceVel = V2.Zero;
            me.Pos += a >= 1f ? go : go * ((b - a) / (1f - a));
            me.Aim = hookSide.Angle + MathX.Pi;
        }

        static float HookEase(float u)
        {
            u = MathX.Clamp01(u);
            return u * (0.35f + 0.65f * u);
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): into Rush, a vault onto one just out of reach while there's health for it; back to the Shield, a hook on one at range,
        /// or whenever it's hurt or shot at.
        static bool LanceBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var e = v.ShootAt;
            bool hurt = v.Me.Hp < v.Me.MaxHp * 0.5f || v.Incoming >= 3;
            if (!v.Me.LanceRush)
                return e != null && !hurt && v.ShootD > 130f && v.ShootD < 300f && g.Tap(true, VaultCooldown + 0.2f);
            return e != null && v.ShootD < HookRange - 10f && (hurt || v.ShootD - (e.Def.IsBoss ? e.Radius : 0f) > 130f) && g.Tap(true, HookCooldown + 0.2f);
        }
    }
}
