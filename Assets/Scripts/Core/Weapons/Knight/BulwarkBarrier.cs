using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Tank Knight's Bulwark Barrier (the lobby's 4th key; Docs/BulwarkRework.md): a kite shield.
    ///   Guard (always on): the shield covers your front half. Every enemy shot coming at it from the front stops there, red
    ///     aimed shots included (BulwarkBlocks, from the bullet loop in Combat.cs); 180° across, 150° while a chain step plays.
    ///   Fire: five steps sharing Player.Combo with the Lance (step in the low 3 bits, a count above them):
    ///     1, 2 the Stabs with the shield's point, 3 the Spike (driven into the floor: a line of force along it), 4 the Vault
    ///     (over the top of it, both boots into them), 5 the Shield Throw. The next press counts once BbNext of a step has
    ///     played; BbChainWindow after a step ends without one, the chain starts over. Each step moves you in on your own game
    ///     (LocalBulwark). The parry takes back a step that hasn't landed and a throw that hasn't left the hand.
    ///     The Shield Throw winds up (BbThrowWind), flies along your aim to the first enemy in its way (or BbThrowRange px), and
    ///     bounces on to the nearest one it hasn't hit, BbThrowTargets in all, then home. Each leg is an FxKind.BulwarkThrow, so
    ///     every screen draws the same flight (BbThrowAt). While it is away there is no guard and no Brace.
    ///   Alt (hold the weapon-action key; Msg.WeaponDash WeaponAlt.BraceOn / WeaponAlt.BraceOff): Brace. You move at BraceSlow, the guard
    ///     widens to 220° and every shot it stops hangs in its light (Player.BbStored) and fills Ram (Player.BbRam, 0-100: BbRamShot
    ///     a shot, BbRamBig a red or big one). Ram drains BbRamDrain a second once you have been out of the Brace for BbRamHold. Braced,
    ///     the shield also stops enemy melee from the front (bodies, cuts, rakes; BulwarkMelee, from ParryContact and ParryStrike):
    ///     the hit is blocked, the enemy shoved BbMeleeShove, and BbRamMelee goes into Ram (slower than a shot; a body at most every BbMeleeGap).
    ///   Letting go (or Fire while braced): Repulse, if there is any Ram. After BbBlastWind a cone of force hits, shoves and stuns
    ///     by the Ram spent, and every shot held flies back out (Defs.RepulsedShot).
    ///   Extra projectiles: +15 px chain reach, +10% chain damage and +20% Repulse damage each. Iron Boss (Rare card): Ram fills 30% faster,
    ///     Repulse and the shots it sends back hit 30% harder.
    ///   The look (Game/BulwarkBarrierLook.cs) draws all of it from the replicated aim, BbBrace, BbRam and BbStored, and from
    ///   FxKind.BulwarkStep (a chain step, or 6: Repulse's wind-up), BulwarkThrow, BulwarkRepulse and BulwarkBlock (a shot stopped, an enemy struck).
    public partial class Game
    {
        /// Its entry (KnightWeapons, Knight.cs): its numbers, its place in the lobby and its text.
        static WeaponDef BulwarkBarrierDef() => new WeaponDef
        {
            Damage = 12f, FireInterval = 0.3f, Reach = 80f, Grow = 15f,
            Id = WeaponId.BulwarkBarrier, BotAltHold = true, Kit = Kit.Knight, Role = Role.Tank, Choice = 3, Melee = true,
            BotAlt = BulwarkBarrierBotAlt,
            Name = "Bulwark Barrier",
            Desc = "Primary Fire: A shield that stops every shot at your front. Two stabs, spike it into the floor, vault over it into them, then throw it: it bounces between enemies and comes back.\n\nAlternative Fire: Hold to brace and catch shots, let go to send them all back in one blast.",
            ExtraDesc = "+15 px reach and +10% damage on the chain, and +20% Repulse damage",
        };

        /// Its upgrade card (KnightCards, Knight.cs).
        static UpgradeDef BulwarkBarrierCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.BulwarkBarrier }, MaxStacks = 2, Name = "Iron Boss", Desc = "Bulwark Barrier: Ram fills 30% faster, and Repulse and the shots it sends back hit 30% harder",
            Apply = s => { s.BbRamMult += 0.3f; s.BbBlastMult += 0.3f; } };

        public const float BbChainWindow = 0.9f;
        // The chain, a value a step: Stab, Stab, Spike, Vault, Shield Throw (s, px, degrees)
        public static readonly float[] BbDur = { 0.34f, 0.34f, 0.5f, 0.56f, 0.2f };  // each step's length (at the base fire rate; the throw's: its wind-up)
        public static readonly float[] BbNext = { 0.7f, 0.7f, 0.72f, 0.9f };        // how much of a step plays before the next press counts
        public static readonly float[] BbHitAt = { 0.15f, 0.15f, 0.25f, 0.2f };     // s into the step its hit lands
        public static readonly float[] BbMult = { 14f / 12f, 14f / 12f, 20f / 12f, 26f / 12f, 20f / 12f };  // against the weapon's Damage (12)
        public static readonly float[] BbExtraReach = { 0f, 6f, 70f, 0f };          // past the weapon's Reach
        public static readonly float[] BbHalfWidth = { 20f, 20f, 28f, 0f };         // the lane it hits, either side of the aim (0: an arc, BbKickArc across)
        public static readonly float[] BbKnock = { 16f, 22f, 12f, 160f };           // px shoved
        public static readonly float[] BbStun = { 0f, 0f, 0.35f, 0.6f };
        public static readonly float[] BbStepIn = { 12f, 12f, 8f, 68f, 8f };        // px you move in (your own game)
        public static readonly float[] BbStepAt = { 0.07f, 0.08f, 0.08f, 0f, 0.13f }, BbStepTime = { 0.09f, 0.08f, 0.16f, 0.22f, 0.07f };  // from when, and for how long
        public const float BbKickArc = 130f, BbKickAir = 0.35f, BbStepShy = 8f;  // (BbStepShy: how short of an enemy a step stops)

        // The Shield Throw (step 5): wind-up, then from one enemy to the next, and home.
        public const float BbThrowWind = 0.2f, BbThrowSpeed = 900f, BbThrowRange = 230f, BbThrowHitR = 24f, BbThrowBounce = 170f, BbThrowKnock = 24f, BbThrowStun = 0.35f;
        public const float BbLegMin = 0.08f, BbHomeMin = 0.16f, BbHomeMax = 0.4f, BbThrowCatchFx = 0.3f;
        public const int BbThrowTargets = 4;

        // Melee stopped on the braced plate.
        public const float BbRamMelee = 4f, BbMeleeGap = 0.3f, BbMeleeShove = 70f, BbMeleeReach = 8f;

        public const float BbGuardGap = 12f;                                   // the plate's distance outside your body
        public const float BbGuardHalf = MathX.Pi / 2f, BbSwingHalf = 75f * MathX.Pi / 180f, BbBraceHalf = 110f * MathX.Pi / 180f;
        public const float BraceSlow = 0.38f, BbBlockSoundGap = 0.08f;

        public const float BbRamMax = 100f, BbRamShot = 7f, BbRamBig = 14f, BbRamHold = 4f, BbRamDrain = 12f;
        public const int BbStoredMax = 16;

        // Repulse: the cone, and the shots sent back.
        public const float BbBlastWind = 0.18f, BbBlastReach = 200f, BbBlastArc = 100f, BbBlastRest = 0.3f, BbBlastFx = 1.2f;
        public const float BbBlastDmg = 10f, BbBlastDmgPer = 0.7f, BbBlastKnock = 50f, BbBlastKnockPer = 1f, BbBlastStun = 0.3f, BbBlastStunPer = 0.007f, BbBlastAir = 0.35f;
        public const float BbBackDmg = 10f, BbBackSpeed = 640f, BbBackLife = 0.6f;
        public const byte BbBlastStep = 6;  // FxKind.BulwarkStep's code for its wind-up

        public static readonly Rgba BbGlow = new Rgba(0.56f, 0.82f, 1f), BbGold = new Rgba(1f, 0.82f, 0.48f), BbSpark = new Rgba(1f, 0.85f, 0.55f);

        /// How far from your centre the shield stands (where shots stop).
        public static float BulwarkRadius(Player p) => p.Def.BodyR + BbGuardGap;

        /// Half the guard's width for `p` now: wider braced, narrower while a chain step plays.
        public static float BulwarkHalf(Player p) => p.BbBrace ? BbBraceHalf : p.BbSwingT < p.BbSwingDur ? BbSwingHalf : BbGuardHalf;

        /// How long a leg of the thrown shield's flight takes.
        public static float BbLegTime(V2 from, V2 to, bool home) =>
            home ? Math.Min(BbHomeMax, Math.Max(BbHomeMin, from.DistanceTo(to) / BbThrowSpeed)) : Math.Max(BbLegMin, from.DistanceTo(to) / BbThrowSpeed);

        /// Where a thrown shield is `t` s into a leg that takes `time`.
        public static V2 BbThrowAt(V2 from, V2 to, float t, float time) => from + (to - from) * Math.Min(1f, t / time);

        /// Where the `k`th shot held hangs, off the aim (radians): spread over the shield's light, the middle first.
        public static float BbSlot(int k) => (k % 2 == 0 ? 1f : -1f) * ((k * 11 % 16) + 0.5f) / 16f * 0.9f;

        class ShieldThrow
        {
            public int Owner, Target = -1, Left = BbThrowTargets;
            public float Wait, Range, Dmg, T, Time;
            public V2 From, To;
            public bool Flying, Home;
            public readonly HashSet<int> Hit = new HashSet<int>();
        }

        readonly List<ShieldThrow> shieldThrows = new List<ShieldThrow>();

        /// Host: `p`'s shield is out of their hand (thrown, or winding up to be).
        public bool BulwarkAway(Player p)
        {
            foreach (var th in shieldThrows)
                if (th.Owner == p.Id)
                    return true;
            return false;
        }

        /// Host: one press of the primary with the Bulwark Barrier (from FireKnightWeapon): the next chain step, or Repulse
        /// while braced with something to let go (with nothing, the step comes out of the Brace).
        void FireBulwark(Player p, float aim, float dmg, int extra)
        {
            if (p.BbBrace && p.BbRam > 0f)
            {
                StartRepulse(p);
                return;
            }
            if (BulwarkAway(p) || p.BbBlastT > 0f)
                return;  // (nothing to swing until it comes back)
            var w = p.Weapon;
            int last = TwinBladesMotion.StepOf(p.Combo);
            int step = last >= 1 && last < 5 && p.ComboT > 0f ? last + 1 : 1;
            int count = ((p.Combo >> 3) + 1) & 31;
            p.Combo = (count << 3) | step;
            float dur = BbDur[step - 1];
            p.BbBrace = false;
            p.BbLock = Math.Max(p.BbLock, dur);
            p.BbSwingT = 0f;
            p.BbSwingDur = dur;
            if (step == 5)
            {
                p.ComboT = BbThrowWind + 0.05f;  // (the chain starts over after it)
                p.FireCd = BbThrowWind + BbHomeMin;
                float range = BbThrowRange + w.Grow * extra;
                shieldThrows.Add(new ShieldThrow { Owner = p.Id, Wait = BbThrowWind, Range = range, Dmg = w.Damage * dmg * BbMult[4] * (1f + 0.1f * extra) });
                BroadcastFx(FxKind.BulwarkStep, p.Pos, p.Pos + V2.FromAngle(aim) * range, BbGlow, p.Id * 10 + 5, 2.5f, Sfx.BulwarkBrace);
                return;
            }
            p.ComboT = dur + BbChainWindow;
            p.FireCd = dur * BbNext[step - 1] / FireRate(p);
            float reach = w.Reach + BbExtraReach[step - 1] + w.Grow * extra;
            var s = NewSwing(p, aim, reach, BbKickArc, w.Damage * dmg * BbMult[step - 1] * (1f + 0.1f * extra));
            s.Delay = BbHitAt[step - 1];
            s.HalfWidth = BbHalfWidth[step - 1];
            s.Knock = BbKnock[step - 1];
            s.Stun = BbStun[step - 1];
            s.StarStun = true;
            s.Heavy = step >= 3;
            s.Launch = step == 4 ? BbKickAir : 0f;
            s.Thrust = step < 4;
            s.NoFx = true;  // the step's own effect draws it
            s.Bulwark = (byte)step;
            s.Sound = step >= 3 ? Sfx.BulwarkSlam : Sfx.BulwarkSwing;
            QueueSwing(s);
            // The whole step, drawn from its age: Radius carries who and which step.
            BroadcastFx(FxKind.BulwarkStep, p.Pos, p.Pos + V2.FromAngle(aim) * MeleeReach(p, reach), BbGlow, p.Id * 10 + step, dur + 1f, Sfx.None);
        }

        /// Host, every tick: wind-ups let go, thrown shields fly from enemy to enemy, and come back to hand.
        void TickShieldThrows(float dt)
        {
            for (int i = shieldThrows.Count - 1; i >= 0; i--)
            {
                var th = shieldThrows[i];
                Player p;
                if (!Players.TryGetValue(th.Owner, out p) || p.Downed || p.Weapon.Id != WeaponId.BulwarkBarrier || State == MatchState.GameOver)
                {
                    shieldThrows.RemoveAt(i);  // (back in hand at once)
                    continue;
                }
                p.FireCd = Math.Max(p.FireCd, 0.1f);
                if (!th.Flying)
                {
                    if ((th.Wait -= dt) > 0f)
                        continue;
                    if (p.StunT > 0f || p.SwallowT > 0f)
                    {
                        shieldThrows.RemoveAt(i);
                        continue;
                    }
                    th.Flying = true;  // thrown along the aim as it leaves the hand
                    V2 dir = V2.FromAngle(p.Aim), from = p.Pos + dir * BulwarkRadius(p);
                    var first = FirstInThrow(p, from, dir, th.Range);
                    ThrowLeg(p, th, from, first != null ? first.Pos : ClampToArena(from + dir * th.Range, 16f), first, false);
                }
                th.T += dt;
                V2 to = th.Home ? p.Pos : th.To, at = BbThrowAt(th.From, to, th.T, th.Time);
                CutShotsNear(at, BbThrowHitR);
                if (th.T < th.Time && !(th.Home && at.CloserThan(p.Pos, p.Def.BodyR + 8f)))
                    continue;
                if (th.Home)
                {
                    shieldThrows.RemoveAt(i);
                    p.FireCd = Math.Min(p.FireCd, 0.12f);
                    p.Combo &= ~7;  // caught: the chain starts over
                    p.ComboT = 0f;
                    BroadcastSound(Sfx.BulwarkSoak);
                    continue;
                }
                Enemy e;
                if (Enemies.TryGetValue(th.Target, out e) && e.Hp > 0f && e.Pos.CloserThan(at, BbThrowHitR * 2f + e.Radius))
                {
                    V2 way = (th.To - th.From).Normalized();
                    float dmg = th.Dmg;
                    BroadcastFx(FxKind.BulwarkBlock, e.Pos - way * (e.Radius * 0.5f), new V2(p.Id, 3), BbSpark, way.Angle, 0.5f, Sfx.Hit);
                    WeaponHurt(e, dmg, p.Id);
                    ModHit(e, p.Id, dmg, Defs.KnightSlash, way);
                    PushFoe(e, way * BbThrowKnock);
                    if (!Heavy(e))
                        Stun(e, BbThrowStun);
                    th.Left--;
                }
                Enemy next = null;
                if (th.Left > 0 && th.Hit.Count > 0)
                    foreach (var o in FoesInCircle(at, BbThrowBounce, by: p.Id))
                        if (!th.Hit.Contains(o.Id) && (next == null || o.Pos.DistanceTo(at) < next.Pos.DistanceTo(at)))
                            next = o;
                ThrowLeg(p, th, at, next != null ? next.Pos : p.Pos, next, next == null);
            }
        }

        /// The first enemy the shield meets, thrown from `from` along `dir`.
        Enemy FirstInThrow(Player p, V2 from, V2 dir, float range)
        {
            Enemy first = null;
            float best = 0f;
            foreach (var e in FoesInBox(from, from + dir * range, BbThrowHitR, by: p.Id))
            {
                float along = e.Pos.DistanceTo(p.Pos);
                if (first == null || along < best)
                {
                    first = e;
                    best = along;
                }
            }
            return first;
        }

        /// The thrown shield sets off for `target` (null: nobody there), or home.
        void ThrowLeg(Player p, ShieldThrow th, V2 from, V2 to, Enemy target, bool home)
        {
            th.From = from; th.To = to; th.T = 0f; th.Home = home;
            th.Time = BbLegTime(from, to, home);
            th.Target = target == null ? -1 : target.Id;
            if (target != null)
                th.Hit.Add(target.Id);
            // A leg, drawn from its age: Radius carries who, and 1 for the way home (it ends at the thrower, wherever they are by then).
            BroadcastFx(FxKind.BulwarkThrow, from, to, BbGlow, p.Id * 10 + (home ? 1 : 0), th.Time + BbThrowCatchFx, th.Hit.Count <= 1 && !home ? Sfx.BulwarkThrow : Sfx.None);
        }

        bool CanRepulse(Player p) => !p.Downed && p.StunT <= 0f && p.SwallowT <= 0f && !p.ParryActive && State != MatchState.GameOver;

        /// Host: `p` lets the Brace go with Ram in it: the wind-up of Repulse.
        void StartRepulse(Player p)
        {
            p.BbBrace = false;
            if (p.BbBlastT > 0f || !CanRepulse(p))
                return;
            p.BbBlastT = BbBlastWind;
            p.BbLock = BbBlastWind + BbBlastRest;
            p.FireCd = Math.Max(p.FireCd, BbBlastWind + BbBlastRest);
            p.Combo = ((((p.Combo >> 3) + 1) & 31) << 3) | BbBlastStep;  // (your own game steps into it; the chain starts over after)
            p.ComboT = BbBlastWind + BbBlastRest;
            BroadcastFx(FxKind.BulwarkStep, p.Pos, p.Pos + V2.FromAngle(p.Aim) * BbBlastReach, BbGold, p.Id * 10 + BbBlastStep, 1f, Sfx.BulwarkBrace);
        }

        /// Host: Repulse lands: the cone, and every shot held back out the way it hung.
        void HostRepulse(Player p)
        {
            float ram = Math.Max(0f, Math.Min(BbRamMax, p.BbRam)), aim = p.Aim;
            var w = p.Weapon;
            int extra = ExtraShots(p);
            float mult = w.Damage / 12f * (1f + 0.2f * extra) * p.Stats.BbBlastMult * p.Stats.DmgMult;
            var s = NewSwing(p, aim, 0f, BbBlastArc, mult * (BbBlastDmg + BbBlastDmgPer * ram));
            s.Reach = BbBlastReach;
            s.Knock = BbBlastKnock + BbBlastKnockPer * ram;
            s.Stun = BbBlastStun + BbBlastStunPer * ram;
            s.Launch = ram >= 40f ? BbBlastAir : 0f;
            s.StarStun = s.Heavy = s.NoFx = true;
            s.Bulwark = BbBlastStep;
            s.Sound = Sfx.BulwarkRepulse;
            QueueSwing(s);
            for (int k = 0; k < p.BbStored; k++)
            {
                V2 d = V2.FromAngle(aim + BbSlot(k));
                SpawnBullet(Defs.RepulsedShot, p.Pos + d * (BulwarkRadius(p) + 8f), d * BbBackSpeed, 0f, BbBackLife, BbBackDmg * mult, p.Id).Pierce = 0;
            }
            // The blast, drawn from its age: Radius carries who and the Ram spent.
            BroadcastFx(FxKind.BulwarkRepulse, p.Pos, p.Pos + V2.FromAngle(aim) * BbBlastReach, BbGold, p.Id * 1000 + (int)Math.Round(ram), BbBlastFx, Sfx.None);
            p.BbRam = 0f;
            p.BbStored = 0;
        }

        /// Host: the weapon-action key went down (on) or up with the Bulwark Barrier.
        void HostBrace(Player p, bool on)
        {
            if (p.Weapon.Id != WeaponId.BulwarkBarrier)
                return;
            p.BbHeld = on;
            if (!on)
            {
                if (p.BbBrace && p.BbRam > 0f)
                    StartRepulse(p);
                p.BbBrace = false;
                return;
            }
            TryRaiseBrace(p);
        }

        bool CanBrace(Player p) => !BulwarkAway(p) && !p.Downed && p.StunT <= 0f && p.SwallowT <= 0f && !p.ParryActive && p.BbLock <= 0f && p.BbBlastT <= 0f && State != MatchState.GameOver;

        void TryRaiseBrace(Player p)
        {
            if (p.BbBrace || !CanBrace(p))
                return;
            p.BbBrace = true;
            p.BbIdle = 0f;
            BroadcastSound(Sfx.BulwarkBrace);
        }

        /// Host, every tick: the Brace held or dropped, Repulse's wind-up, Ram draining, thrown shields.
        void TickBulwark(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.BbLock = Math.Max(0f, p.BbLock - dt);
                p.BbSwingT = Math.Min(p.BbSwingT + dt, 5f);
                p.BbBlockT = Math.Max(0f, p.BbBlockT - dt);
                p.BbMeleeT = Math.Max(0f, p.BbMeleeT - dt);
                if (p.Weapon.Id != WeaponId.BulwarkBarrier || p.Downed)
                {
                    if (p.BbBrace || p.BbRam > 0f || p.BbStored > 0 || p.BbHeld)
                        ClearBulwark(p);
                    continue;
                }
                if (p.BbBlastT > 0f)
                {
                    if (!CanRepulse(p))
                        p.BbBlastT = 0f;  // (broken off: the Ram stays)
                    else if ((p.BbBlastT -= dt) <= 0f)
                        HostRepulse(p);
                }
                if (p.BbBrace && !CanBrace(p) && p.BbLock <= 0f)
                    p.BbBrace = false;  // (stunned, swallowed or parrying: the Brace drops; the key still held raises it again)
                if (!p.BbBrace && p.BbHeld)
                    TryRaiseBrace(p);
                if (p.BbBrace)
                    p.BbIdle = 0f;
                else if ((p.BbIdle += dt) > BbRamHold && p.BbRam > 0f)
                {
                    p.BbRam = Math.Max(0f, p.BbRam - BbRamDrain * dt);
                    p.BbStored = (byte)Math.Min(p.BbStored, (int)Math.Ceiling(p.BbRam / BbRamShot));  // (the shots it holds fade with it)
                    if (p.BbRam <= 0f)
                        p.BbStored = 0;
                }
            }
            TickShieldThrows(dt);
        }

        /// Everything the shield holds goes (put away, or its owner down).
        void ClearBulwark(Player p)
        {
            p.BbBrace = p.BbHeld = false;
            p.BbRam = p.BbBlastT = 0f;
            p.BbStored = 0;
        }

        /// Host, from the bullet loop: an enemy shot at `p`'s shield from the front stops there (red aimed shots too). True when
        /// it stopped (BulwarkHit then soaks or blocks it).
        bool BulwarkBlocks(Player p, Bullet b)
        {
            if (p.Weapon.Id != WeaponId.BulwarkBarrier || p.Downed || p.SwallowT > 0f || BulwarkAway(p))
                return false;
            float r = BulwarkRadius(p) + b.Radius;
            V2 rel = b.Pos - p.Pos;
            if (rel.LengthSq >= r * r || b.Vel.X * rel.X + b.Vel.Y * rel.Y >= 0f)
                return false;  // (not at the shield yet, or already going away)
            return AngleTo(p.Pos, b.Pos, p.Aim) < BulwarkHalf(p);
        }

        /// A shot stopped on the shield: braced, it is soaked into Ram; otherwise it just stops.
        void BulwarkHit(Player p, Bullet b)
        {
            V2 rel = b.Pos - p.Pos;
            V2 at = p.Pos + (rel.IsZero ? V2.FromAngle(p.Aim) : rel.Normalized()) * BulwarkRadius(p);
            bool sound = p.BbBlockT <= 0f;
            if (sound)
                p.BbBlockT = BbBlockSoundGap;
            if (p.BbBrace)
            {
                bool wasFull = p.BbRam >= BbRamMax - 0.01f;
                bool big = b.Kind == Defs.PierceShot || b.Kind == Defs.BigShot;
                p.BbRam = Math.Min(BbRamMax, p.BbRam + (big ? BbRamBig : BbRamShot) * p.Stats.BbRamMult);
                p.BbStored = (byte)Math.Min(BbStoredMax, p.BbStored + 1);
                bool nowFull = !wasFull && p.BbRam >= BbRamMax - 0.01f;
                BroadcastFx(FxKind.BulwarkBlock, at, new V2(p.Id, 1), BbGlow, b.Radius, 0.3f, nowFull ? Sfx.BulwarkFull : sound ? Sfx.BulwarkSoak : Sfx.None);
            }
            else
                BroadcastFx(FxKind.BulwarkBlock, at, new V2(p.Id, 0), BbSpark, b.Radius, 0.25f, sound ? Sfx.Clang : Sfx.None);
        }

        /// Host, from ParryContact and ParryStrike: an enemy's melee (`strike`: a cut or rake, which reaches past the plate's
        /// edge, so only the side counts) meeting the braced plate from the front. Blocked: the enemy is shoved back and the
        /// blow goes into Ram, slower than a shot. True when it stopped there.
        bool BulwarkMelee(Player p, Enemy e, float dmg, bool strike)
        {
            if (!p.BbBrace || p.Weapon.Id != WeaponId.BulwarkBarrier || p.Downed || p.SwallowT > 0f)
                return false;
            V2 rel = e.Pos - p.Pos;
            float reach = BulwarkRadius(p) + e.Radius + BbMeleeReach;
            if (!strike && rel.LengthSq > reach * reach || AngleTo(p.Pos, e.Pos, p.Aim) >= BulwarkHalf(p))
                return false;
            if (!strike && p.BbMeleeT > 0f)
                return true;  // (a body leaning on the plate counts once every BbMeleeGap)
            p.BbMeleeT = BbMeleeGap;
            V2 dir = rel.IsZero ? V2.FromAngle(p.Aim) : rel.Normalized();
            bool wasFull = p.BbRam >= BbRamMax - 0.01f;
            p.BbRam = Math.Min(BbRamMax, p.BbRam + BbRamMelee * p.Stats.BbRamMult);
            bool nowFull = !wasFull && p.BbRam >= BbRamMax - 0.01f;
            PushFoe(e, dir * BbMeleeShove);
            p.BbIdle = 0f;
            BroadcastFx(FxKind.BulwarkBlock, p.Pos + dir * BulwarkRadius(p), new V2(p.Id, 2), BbGlow, e.Radius, 0.4f, nowFull ? Sfx.BulwarkFull : Sfx.Clang);
            return true;
        }

        /// Raising the parry cancels the chain: back to the first Stab, a step still winding up never lands, a throw still
        /// winding up stays in hand, and a Repulse still winding up keeps its Ram.
        void ResetBulwarkChain(Player p)
        {
            p.Combo &= ~7;
            p.ComboT = 0f;
            p.FireCd = 0f;
            p.BbBlastT = 0f;
            p.BbSwingT = 5f;
            pendingSwings.RemoveAll(s => s.Owner == p.Id && s.Bulwark >= 1 && s.Bulwark < BbBlastStep && s.Delay > 0f);
            shieldThrows.RemoveAll(th => th.Owner == p.Id && !th.Flying);
        }

        // --- Your own game ------------------------------------------------------------------------------------------

        int bulwarkCountSeen = -1;
        float bulwarkStepWait = -1f, bulwarkStepFwd, bulwarkStepTime;
        V2 bulwarkStepDir;

        /// Your own game, every tick: each chain step (and Repulse) moves you in, and the weapon-action key's edges go
        /// to the host (the Brace is held). True while the Bulwark Barrier is out.
        bool LocalBulwark(Player me, V2 aimAt, bool pressed, bool released, float dt)
        {
            bool mine = me.Weapon.Id == WeaponId.BulwarkBarrier;
            if (bulwarkStepWait >= 0f && (bulwarkStepWait -= dt) < 0f)
                StartBulwarkStep(me);
            int count = me.Combo >> 3;
            if (bulwarkCountSeen < 0 || !mine)
            {
                bulwarkCountSeen = count;
                bulwarkStepWait = -1f;
            }
            else if (count != bulwarkCountSeen)
            {
                bulwarkCountSeen = count;
                int step = TwinBladesMotion.StepOf(me.Combo);
                if (step >= 1 && step <= BbBlastStep && !me.Downed && me.StunT <= 0f && !me.Parrying)
                {
                    bool blast = step == BbBlastStep;
                    bulwarkStepDir = V2.FromAngle(me.Aim);
                    bulwarkStepFwd = blast ? 12f : BbStepIn[step - 1];
                    bulwarkStepTime = blast ? 0.1f : BbStepTime[step - 1];
                    bulwarkStepWait = blast ? BbBlastWind - 0.05f : BbStepAt[step - 1];
                }
            }
            if (me.Parrying)
                bulwarkStepWait = -1f;  // (the parry takes back a step's move-in too)
            if (!mine)
                return false;
            if (pressed || released)
            {
                byte kind = pressed ? WeaponAlt.BraceOn : WeaponAlt.BraceOff;
                if (!IsHost && pressed && !me.Downed && me.StunT <= 0f)
                    me.BbBrace = true;  // (the slow starts at once on your own screen; the host's snapshot agrees)
                else if (!IsHost && released)
                    me.BbBrace = false;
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
            return true;
        }

        void StartBulwarkStep(Player me)
        {
            bulwarkStepWait = -1f;
            if (me.Downed || me.StunT > 0f || DashT > 0f || me.Parrying || me.Weapon.Id != WeaponId.BulwarkBarrier)
                return;
            float fwd = bulwarkStepFwd, body = me.Def.BodyR;
            foreach (var e in Enemies.Values)  // (up to the first of them, not through it)
            {
                V2 d = e.Pos - me.Pos;
                float along = d.X * bulwarkStepDir.X + d.Y * bulwarkStepDir.Y, off = Math.Abs(d.X * bulwarkStepDir.Y - d.Y * bulwarkStepDir.X);
                if (e.Hp > 0f && along > 0f && off < e.Radius + body)
                    fwd = Math.Min(fwd, along - e.Radius - body - BbStepShy);
            }
            if (fwd < 2f)
                return;
            V2 to = ClampToArena(me.Pos + bulwarkStepDir * fwd, body);
            DashDir = bulwarkStepDir;
            dashSpeed = bulwarkStepFwd / bulwarkStepTime;
            DashT = to.DistanceTo(me.Pos) / dashSpeed;
        }

        // --- Network: the player's Bulwark Barrier fields (SyncPlayer) ---

        void SyncBulwark(NetSync s, Player p)
        {
            s.Bool(ref p.BbBrace);  // the Bulwark Barrier
            s.Float(ref p.BbRam);
            s.Byte(ref p.BbStored);
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): Brace into a barrage; let it go (Repulse) once Ram has built and someone is in the cone (held)
        static bool BulwarkBarrierBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            if (g.botAltWas)
            {
                firing = false;
                if (me.BbRam >= 60f && v.ShootAt != null && v.ShootD < BbBlastReach)
                    return false;  // Repulse
                return g.botAltHoldT < 4f && (v.Incoming >= 1 || g.BotDanger > 0.8f);
            }
            return g.Tap(v.Incoming >= 3 || g.EnemiesAhead(me, 70f, 1.2f) >= 2 || v.Near >= 3, 0.8f);  // (or a crowd close round it)
        }

        /// Host: a chain step or Repulse struck: a mark on the nearest few (heavier for the Vault's kick).
        void BulwarkLands(Player p, Swing s, List<Enemy> hits)
        {
            int n = 0;
            foreach (var e in hits)
            {
                if (++n > 5)
                    break;
                V2 way = AwayFrom(e.Pos, p.Pos, V2.FromAngle(s.Aim));
                BroadcastFx(FxKind.BulwarkBlock, e.Pos - way * (e.Radius * 0.6f), new V2(p.Id, s.Bulwark == 4 ? 4 : 3), BbSpark, way.Angle, 0.5f, Sfx.None);
            }
        }

        /// Host, a shot sent back striking an enemy (KnightKit.OnShotHit): sparks where it struck.
        void RepulsedShotHit(Bullet b, Enemy e)
        {
            if (b.Kind == Defs.RepulsedShot)
                BroadcastFx(FxKind.BulwarkBlock, b.Pos, new V2(b.Owner, 3), BbGold, b.Vel.Angle, 0.5f, Sfx.None);
        }
    }
}
