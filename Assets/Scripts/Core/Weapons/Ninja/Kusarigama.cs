using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Tank Ninja's Kusarigama: a sickle and an iron weight on one chain (Docs/KusarigamaRework.md).
    ///   - Fire is a string of five, a press each (held, it runs on): Cut and Backhand (the sickle, low and back), Out (the sickle thrown through a line; it flies home by
    ///     itself), Slam (the weight, up and down where you aim, up to 150 px out:
    ///     stunned and thrown up, Launch.cs) and Chop (a leap of up to 70 px that stops short of what you aim at, the sickle overhead).
    ///   - Alt is Dragnet: both ends flung out, and everyone in the chain between them hauled to your feet. Heavies and bosses take the damage but aren't moved.
    ///   - Raising the parry takes back whatever hasn't landed yet and starts the string over, as for every melee combo (ResetAttackChains, Katana.cs).
    /// What's playing is state (`Player.KusariMove`, `KusariT`, `KusariAim`): the host lands the blows off it (KusariPieces has the times) and every screen draws it
    /// (Game/Views/Models/KusariMoves.cs; without Visual effects, Game/KusarigamaLook.cs).
    public partial class Game
    {
        /// Its entry (NinjaWeapons, Ninja.cs): its numbers, its place in the lobby and its text.
        static WeaponDef KusarigamaDef() => new WeaponDef
        {
            Damage = 26f, FireInterval = 0.55f, Reach = 200f, Grow = 20f,
            Id = WeaponId.Kusarigama, Kit = Kit.Ninja, Role = Role.Tank, Choice = 0, Melee = true,
            Range = (g, p, w, x) => KusariReachOf(p, w.Grow * x),
            BotAlt = KusarigamaBotAlt,
            Name = "Kusarigama",
            Desc = "Primary Fire: Two cuts, the sickle thrown out, the weight slammed down, then a leaping chop.\n\nAlternative Fire: Dragnet: haul everyone in front of you to your feet.",
            ExtraDesc = "+20 px reach and +20% damage",
        };

        /// Its upgrade card (NinjaCards, Ninja.cs).
        static UpgradeDef KusarigamaCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Kusarigama }, MaxStacks = 2, Name = "Heavy Weight", Desc = "The Kusarigama's Slam is 25% wider and stuns 0.4 s longer",
            Apply = s => { s.KusariSlamMult += 0.25f; s.KusariStunBonus += 0.4f; } };

        /// A piece's times, s at the weapon's own speed: until the next press counts, until its blow lands, until it's back at its stance; and the step it carries you.
        public struct KusariPiece
        {
            public float Hold, Strike, End, Step, StepAt, StepFor;
            public KusariPiece(float hold, float strike, float end, float step = 0f, float stepAt = 0f, float stepFor = 0f)
            {
                Hold = hold; Strike = strike; End = end; Step = step; StepAt = stepAt; StepFor = stepFor;
            }
        }

        public const byte KusariCut = 1, KusariBackhand = 2, KusariOut = 3, KusariSlam = 4, KusariChop = 5, KusariDragnet = 6;  // Player.KusariMove (0: none)
        public static readonly KusariPiece[] KusariPieces =
        {
            default(KusariPiece),
            new KusariPiece(0.30f, 0.12f, 0.62f, 14f, 0.06f, 0.10f),
            new KusariPiece(0.28f, 0.07f, 0.62f, 14f, 0.03f, 0.10f),
            new KusariPiece(0.35f, 0.05f, 0.70f),                      // (Strike: the sickle leaves the hand)
            new KusariPiece(0.65f, 0.36f, 1.00f),
            new KusariPiece(0.62f, 0.23f, 0.92f, 70f, 0.06f, 0.17f),
            new KusariPiece(0.95f, 0.38f, 1.43f),                      // (Strike: the net has them)
        };
        public const float KusariOutAt = 0.22f, KusariOutTurn = 0.23f, KusariOutHome = 0.35f;  // the thrown sickle: all the way out, turning back, in the hand again
        public const float KusariNetOut = 0.19f, KusariHaulAt = 0.50f, KusariHaulTo = 0.72f;   // Dragnet: both ends leave the hands, the haul begins, it's over
        public const float KusariWindow = 1f;  // how long after a piece the next press still goes on with the string

        public const float KusariCutReach = 110f, KusariCutArc = 144f, KusariCutDmg = 14f, KusariCutStun = 0.12f;
        public const float KusariOutReach = 200f, KusariOutHalf = 16f, KusariOutDmg = 16f;
        public const float KusariSlamNear = 60f, KusariSlamAhead = 150f, KusariSlamRadius = 75f, KusariSlamDmg = 45f, KusariSlamStun = 0.5f;
        public const float KusariChopAhead = 62f, KusariChopRadius = 60f, KusariChopDmg = 40f, KusariChopStun = 0.3f;
        public const float KusariNetReach = 240f, KusariNetArc = 100f, KusariNetDmg = 30f, KusariNetStun = 0.6f, KusariNetCd = 7f, KusariNetGap = 24f;  // KusariNetGap: left between you and who is hauled in
        public const float KusariExtraDmg = 0.2f;
        const float KusariBase = 26f;  // (the weapon's own damage, which the pieces' are told against)
        const int KusariOutSteps = 4;
        public static readonly Rgba KusariColor = new Rgba(0.7f, 0.64f, 1f);

        /// How far the piece after `p`'s last one reaches: the thrown sickle's line is the weapon's own reach.
        public static float KusariReachOf(Player p, float grow)
        {
            switch (KusariNext(p))
            {
                case KusariOut: return MeleeReach(p, KusariOutReach + grow);
                case KusariSlam: return KusariSlamAhead + KusariSlamR(p, grow);
                case KusariChop: return KusariPieces[KusariChop].Step + KusariChopAhead + MeleeReach(p, KusariChopRadius + grow);
                default: return MeleeReach(p, KusariCutReach + grow);
            }
        }

        // the same with the upgrades it has (for the drawing)
        float KusariGrow(Player p) => p.Weapon.Grow * ExtraShots(p);
        public float KusariCutFar(Player p) => MeleeReach(p, KusariCutReach + KusariGrow(p));
        public float KusariLine(Player p) => MeleeReach(p, KusariOutReach + KusariGrow(p));
        public float KusariCrater(Player p) => KusariSlamR(p, KusariGrow(p));
        public float KusariNetFar(Player p) => MeleeReach(p, KusariNetReach + KusariGrow(p));

        /// The Slam's crater (Heavy Weight: wider).
        public static float KusariSlamR(Player p, float grow) => MeleeReach(p, KusariSlamRadius + grow) * p.Stats.KusariSlamMult;

        static byte KusariNext(Player p) => p.KusariStep >= KusariChop ? KusariCut : (byte)(p.KusariStep + 1);

        /// A press of Fire: the string's next piece.
        void FireKusarigama(Player p, float aim, V2 aimAt, float dmg, int extra)
        {
            byte move = KusariNext(p);
            float rate = FireRate(p), grow = p.Weapon.Grow * extra;
            p.KusariStep = move;
            p.FireCd = KusariPieces[move].Hold / rate;
            p.KusariGap = -p.FireCd;
            StartKusariMove(p, move, aim, rate);
            float off = aimAt.DistanceTo(p.Pos);  // the last two land where you aim, as far as they go
            p.KusariFar = move == KusariSlam ? Math.Min(KusariSlamAhead, Math.Max(KusariSlamNear, off)) : move == KusariChop ? Math.Min(KusariPieces[KusariChop].Step, Math.Max(0f, off - KusariChopAhead)) : 0f;
            dmg *= p.Weapon.Damage / KusariBase * (1f + KusariExtraDmg * extra);
            switch (move)
            {
                case KusariCut:
                case KusariBackhand:
                {
                    var s = KusariSwing(p, NewSwing(p, aim, KusariCutReach + grow, KusariCutArc, KusariCutDmg * dmg), move, KusariCutStun);
                    s.Sound = Sfx.KusariCut;
                    QueueSwing(s);
                    break;
                }
                case KusariOut:
                {
                    int group = ++sweepCount;  // (each enemy once, as the sickle comes by)
                    for (int i = 1; i <= KusariOutSteps; i++)
                    {
                        float far = (float)i / KusariOutSteps;
                        var s = KusariSwing(p, NewSwing(p, aim, (KusariOutReach + grow) * far, 0f, KusariOutDmg * dmg), move, 0f);
                        s.HalfWidth = KusariOutHalf;
                        s.Sweep = group;
                        s.Silent = true;
                        s.Delay = (KusariPieces[KusariOut].Strike + (KusariOutAt - KusariPieces[KusariOut].Strike) * KusariFlown(far)) / rate;
                        QueueSwing(s);
                    }
                    p.MeleeGraceT = Math.Max(p.MeleeGraceT, MeleeContactGrace);
                    BroadcastSound(Sfx.KusariThrow);
                    break;
                }
                case KusariSlam:
                {
                    var s = KusariSwing(p, NewSwing(p, aim, p.KusariFar, 360f, KusariSlamDmg * dmg), move, KusariSlamStun + p.Stats.KusariStunBonus);
                    s.Circle = KusariSlamR(p, grow);
                    s.CircleAt = p.KusariFar;
                    s.Launch = LaunchAir;
                    s.Heavy = true;
                    s.Sound = Sfx.KusariSnap;
                    QueueSwing(s);
                    BroadcastSound(Sfx.KusariSlam);
                    break;
                }
                default:
                {
                    var s = KusariSwing(p, NewSwing(p, aim, KusariChopAhead, 360f, KusariChopDmg * dmg), move, KusariChopStun);
                    s.Circle = MeleeReach(p, KusariChopRadius + grow);
                    s.CircleAt = KusariChopAhead;
                    s.Heavy = true;
                    s.Sound = Sfx.KusariSnap;
                    QueueSwing(s);
                    BroadcastSound(Sfx.KusariCut);
                    break;
                }
            }
        }

        /// When in its flight out (0 to 1) the sickle has gone `far` (0 to 1): fast from the hand, slowing (KusariFar the other way round).
        static float KusariFlown(float far) => 1f - (float)Math.Pow(1f - far, 1.0 / 3.0);

        /// How far out the thrown sickle is, 0 to 1, `t` s into Out.
        public static float KusariFar(float t)
        {
            float from = KusariPieces[KusariOut].Strike, u = 1f - MathX.Clamp01((t - from) / (KusariOutAt - from)), back = MathX.Clamp01((t - KusariOutTurn) / (KusariOutHome - KusariOutTurn));
            return (1f - u * u * u) * (1f - back * back);
        }

        static Swing KusariSwing(Player p, Swing s, byte move, float stun)
        {
            s.Kusari = move;
            s.Delay = KusariPieces[move].Strike / Math.Max(0.01f, p.KusariRate);
            s.Stun = stun;
            s.StarStun = true;  // (stars, not ice)
            s.NoCut = true;     // a chain, not a blade: it doesn't cut bullets
            s.NoFx = true;      // drawn from the state
            return s;
        }

        void StartKusariMove(Player p, byte move, float aim, float rate)
        {
            p.KusariMove = move;
            p.KusariT = 0f;
            p.KusariAim = aim;
            p.KusariRate = rate;
            p.KusariNet.Clear();
        }

        /// What hasn't landed never does, and the figure goes back to its stance: a parry, a Dragnet over the string, a new weapon, a down.
        void DropKusariMove(Player p)
        {
            if (p.KusariMove == KusariDragnet && p.KusariT < KusariPieces[KusariDragnet].Strike)
                p.KusariLock = 0f;  // (a net that caught nothing yet costs no cooldown)
            p.KusariMove = 0;
            p.KusariT = 0f;
            p.KusariStep = 0;
            p.KusariNet.Clear();
            pendingSwings.RemoveAll(s => s.Owner == p.Id && s.Kusari > 0);
        }

        /// Host: the weapon-action key was pressed. Dragnet, out of the string or a stand.
        void HostDragnet(Player p, V2 target)
        {
            if (p.Weapon.Id != WeaponId.Kusarigama || State == MatchState.GameOver || p.Downed || p.StunT > 0f || p.SwallowT > 0f || p.ParryActive || p.KusariLock > 0f)
                return;
            DropKusariMove(p);
            float rate = FireRate(p);
            V2 to = target - p.Pos;
            StartKusariMove(p, KusariDragnet, to.IsZero ? p.Aim : to.Angle, rate);
            p.KusariLock = KusariNetCd;
            p.FireCd = KusariPieces[KusariDragnet].Hold / rate;
            BroadcastSound(Sfx.KusariThrow);
        }

        /// Host, every tick: the string forgets its place, the move plays out, the net hauls.
        void TickKusari(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.KusariGap = Math.Min(p.KusariGap + dt, 5f);
                p.KusariLock = Math.Max(0f, p.KusariLock - dt);
                if (p.Weapon.Id != WeaponId.Kusarigama || p.Downed)
                {
                    if (p.KusariMove != 0 || p.KusariStep != 0)
                        DropKusariMove(p);
                    continue;
                }
                if (p.KusariGap > KusariWindow)
                    p.KusariStep = 0;
                if (p.KusariMove == 0)
                    continue;
                float was = p.KusariT;
                p.KusariT += dt * p.KusariRate;
                if (p.KusariMove == KusariDragnet)
                    TickDragnet(p, was);
                if (p.KusariT >= KusariPieces[p.KusariMove].End)
                {
                    p.KusariMove = 0;
                    p.KusariT = 0f;
                }
            }
        }

        /// Who a Dragnet has, from where to how near.
        public struct KusariCaught
        {
            public int Id;
            public float From, To, Ang;
        }

        void TickDragnet(Player p, float was)
        {
            float t = p.KusariT, at = KusariPieces[KusariDragnet].Strike;
            if (was < at && t >= at)
                CastDragnet(p);
            if (was < KusariHaulTo && t >= KusariHaulTo && p.KusariNet.Count > 0)
                BroadcastSound(Sfx.KusariSnap);
            if (t < KusariHaulAt || was >= KusariHaulTo)
                return;
            float k = MathX.Clamp01((t - KusariHaulAt) / (KusariHaulTo - KusariHaulAt));
            k = k * k * (3f - 2f * k);
            foreach (var c in p.KusariNet)
            {
                if (!TryFoe(c.Id, out Enemy e) || e.Hp <= 0f)
                    continue;
                float want = c.From + (c.To - c.From) * k, now = e.Pos.DistanceTo(p.Pos);
                if (want < now)  // (only ever nearer)
                    e.Pos = ClampToArena(p.Pos + V2.FromAngle(c.Ang * (1f - 0.2f * k) + p.KusariAim) * want, e.Radius);
            }
        }

        /// The net closes: everyone in the cone is hurt and stunned, and who can be moved is in it. A shield keeps its bearer out.
        void CastDragnet(Player p)
        {
            int extra = ExtraShots(p), caught = 0;
            float reach = MeleeReach(p, KusariNetReach + p.Weapon.Grow * extra), half = KusariNetArc * MathX.Pi / 360f, haul = (KusariHaulTo - p.KusariT) / Math.Max(0.01f, p.KusariRate);
            float hurt = p.Weapon.Damage / KusariBase * KusariNetDmg * p.Stats.DmgMult * (1f + KusariExtraDmg * extra);
            string src = CreditTo("weapon");
            p.Run.ShotsFired++;
            foreach (var e in AllFoes(by: p.Id))
            {
                V2 rel = e.Pos - p.Pos;
                float d = rel.Length, off = MathX.WrapPi(rel.Angle - p.KusariAim);
                if (!Targetable(e) || d > reach + e.Radius || Math.Abs(off) > half + BodySlack(d, e.Radius))
                    continue;
                if (BlocksShot(e, p.Pos))
                {
                    WearShield(e, hurt);
                    continue;
                }
                caught++;
                float dmg = hurt * NinjaHitMult(p.Id, Defs.KnightSlash, e);
                V2 dir = d > 1f ? rel / d : V2.FromAngle(p.KusariAim);
                WeaponHurt(e, dmg, p.Id);
                Daze(e);
                ModHit(e, p.Id, dmg, Defs.KnightSlash, dir);
                BroadcastFx(FxKind.KusariHit, e.Pos, e.Pos - dir, KusariColor, 1.1f, 0.5f, Sfx.None);
                if (e.Hp <= 0f)
                    continue;
                if (!e.Def.IsBoss)
                    Stun(e, haul + KusariNetStun);
                if (!Heavy(e) && e.Def.Speed > 0f)
                    p.KusariNet.Add(new KusariCaught { Id = e.Id, From = d, To = Math.Min(d, e.Radius + p.Def.BodyR + KusariNetGap + 40f * d / reach), Ang = off });
                else
                    RockBack(e, dir * -RockHaul);
            }
            dmgSrc = src;
            if (caught == 0)
                return;
            p.Run.ShotsHit++;
            p.MeleeGraceT = Math.Max(MeleeContactGrace, haul + 0.3f);  // the bodies you haul in don't hurt
            MeleeWeightCue(p, caught, hurt);
        }

        // --- Your own game ------------------------------------------------------------------------------------------

        byte kusariMoveSeen;
        float kusariStepWait = -1f;  // s until the piece begins to carry you
        bool kusariCarried;

        /// The Cut, the Backhand and the Chop's leap carry you forward as they play; a parry stops one on the way.
        void LocalKusariStep(Player me, float dt)
        {
            if (kusariCarried && (DashT <= 0f || me.Parrying))
            {
                kusariCarried = false;
                if (me.Parrying)
                    DashT = 0f;
            }
            byte move = me.Weapon.Id == WeaponId.Kusarigama ? me.KusariMove : (byte)0;
            if (move != kusariMoveSeen)
            {
                kusariMoveSeen = move;
                kusariStepWait = KusariPieces[move].Step > 0f ? Math.Max(0f, KusariPieces[move].StepAt - me.KusariT) / Math.Max(0.01f, me.KusariRate) : -1f;
            }
            if (kusariStepWait < 0f || (kusariStepWait -= dt) >= 0f)
                return;
            kusariStepWait = -1f;
            if (me.Downed || me.StunT > 0f || DashT > 0f || me.Parrying)
                return;
            var d = KusariPieces[move];
            float far = move == KusariChop ? me.KusariFar : d.Step;
            if (far < 1f)
                return;
            V2 dir = V2.FromAngle(me.KusariAim), to = ClampToArena(me.Pos + dir * far, me.Def.BodyR);
            DashDir = dir;
            dashSpeed = far / d.StepFor * me.KusariRate;
            DashT = to.DistanceTo(me.Pos) / dashSpeed;
            kusariCarried = true;
        }

        // --- Network: the player's Kusarigama fields (SyncPlayer) ---

        void SyncKusarigama(NetSync s, Player p)
        {
            s.Byte(ref p.KusariMove);  // what's playing, how far into it, how fast, and which way
            s.Float(ref p.KusariT);
            s.Float(ref p.KusariRate);
            s.Float(ref p.KusariAim);
            s.Float(ref p.KusariFar);
            s.Byte(ref p.KusariStep);
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): Dragnet over a group in front
        static bool KusarigamaBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            return me.KusariMove != KusariDragnet && !me.Parrying && g.Tap(g.EnemiesNear(me.Pos, KusariNetReach) >= 3, KusariNetCd);
        }
    }
}
