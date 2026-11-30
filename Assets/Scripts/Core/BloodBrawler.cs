using System;
using System.Collections.Generic;

namespace Arena
{
    /// The DPS Hemomancer's Blood Brawler, the Puppet Fists (Docs/BloodBrawler.md; mockup Docs/Mockups/puppet-fists.html):
    /// two phantom blood fists on strings from your hand fight an enemy at mid range.
    ///   - Fire lands the next move of a seven-move string on the enemy nearest your cursor (within BfGrab of it, in the
    ///     weapon's Reach: BfTarget, which ImplodeReady checks): Left Jab, Right Cross, Uppercut, Double Rise, Flurry, Grab &
    ///     Reel, Heart Rip (BfMoves). The enemy is marked (`Player.BsTarget`, replicated, with the thread's time left `BsT`)
    ///     and the string sticks to it while it's in reach, wherever the cursor drifts, unless the cursor lands on another
    ///     enemy (that starts over). A press within BfWindow of a move ending lands the next; if the mark dies the string
    ///     carries on to the next enemy you press on. The step shares Player.Combo with the Twin Blades and the Blood Lash
    ///     (low 3 bits: the step, 1-7; a count of steps above).
    ///   - Each move costs BfMoveCost of your max health and lands its hits after its wind-up (`bsHits`, at BfMove.HitAt of the
    ///     move's time): Right Cross shoves, Uppercut and Double Rise throw it in the air (stunned, `Enemy.BsLiftT`; every
    ///     Blood Brawler hit on an airborne enemy deals BfAirMult), Flurry and Heart Rip bleed it, Grab & Reel pulls it in,
    ///     Heart Rip's second hit heals you BfRipHeal. Each extra projectile lands every move on one more enemy near the mark,
    ///     at BfEchoMult. Heavies and bosses take the hits but aren't moved.
    ///   - Alt (Msg.WeaponDash, WeaponAlt.Grip), Grip & Pound: the fists grab the enemy nearest the cursor (in reach) and up
    ///     to GripMax more within GripNear of it, yank them GripHold px in front of you and stun them GripStun s
    ///     (`Player.GripT`, `GripSrc`, `GripBound`, `GripN`, replicated). Meanwhile each Fire press punches instead, left and
    ///     right in turn (GripPunchCd between presses, GripHeldCd if you hold Fire): GripPunchMult to the held enemy and to
    ///     the gripped ones on that side, a bleed stack every GripBleedEvery. When the stun runs out the fists shove them
    ///     all GripShove px away for GripPushBase + GripPushPer a punch. GripCost of your max health, GripCooldown s.
    public partial class Game
    {
        public const float BfWindow = 0.9f, BfThread = 1.4f, BfGrab = 60f;
        public const float BfShove = 24f, BfPull = 80f, BfAirMult = 1.25f, BfEchoMult = 0.5f;
        public const float BfUpAir = 0.6f, BfRiseAir = 0.8f, BfBleed = 0.3f, BfRipHeal = 0.02f;
        public const float BfMoveCost = 0.01f;  // a share of your max health
        public const float GripNear = 90f, GripHold = 70f, GripStun = 2.5f, GripCost = 0.04f, GripCooldown = 10f;
        public const float GripPunchCd = 0.08f, GripHeldCd = 0.25f, GripPunchMult = 0.55f, GripPushBase = 4f / 3f, GripPushPer = 0.2f, GripShove = 220f;
        public const int GripMax = 2, GripBleedEvery = 4, BfSteps = 7;
        public const float BfPunchHit = 0.045f;
        static readonly Rgba BsRed = new Rgba(0.9f, 0.16f, 0.24f);

        /// A move of the string: its time (s, before Fire Rate), its hits (when, as a share of its time) and their damage (× the weapon's Damage).
        public sealed class BfMove
        {
            public string Name;
            public float Dur;
            public float[] HitAt, Mult;
        }

        /// The string, step 1-7 (index 0 unused).
        public static readonly BfMove[] BfMoves =
        {
            null,
            new BfMove { Name = "Left Jab", Dur = 0.22f, HitAt = new[] { 0.35f }, Mult = new[] { 1f } },
            new BfMove { Name = "Right Cross", Dur = 0.28f, HitAt = new[] { 0.45f }, Mult = new[] { 4f / 3f } },
            new BfMove { Name = "Uppercut", Dur = 0.36f, HitAt = new[] { 0.45f }, Mult = new[] { 5f / 3f } },
            new BfMove { Name = "Double Rise", Dur = 0.42f, HitAt = new[] { 0.35f, 0.6f }, Mult = new[] { 1f, 1f } },
            new BfMove { Name = "Flurry", Dur = 0.5f, HitAt = new[] { 0.075f, 0.242f, 0.408f, 0.575f, 0.742f, 0.908f }, Mult = new[] { 0.4f, 0.4f, 0.4f, 0.4f, 0.4f, 0.4f } },
            new BfMove { Name = "Grab & Reel", Dur = 0.44f, HitAt = new[] { 0.3f }, Mult = new[] { 1.2f } },
            new BfMove { Name = "Heart Rip", Dur = 0.6f, HitAt = new[] { 0.35f, 0.7f }, Mult = new[] { 5f / 3f, 5f / 3f } },
        };

        // FxKind.BsBlow codes (its Radius): a move is its step (1-7, +10 an echo); a punch 21 (left) or 22 (right); the grab 30; the shove 31.
        public const int BfCodeEcho = 10, BfCodePunchL = 21, BfCodePunchR = 22, BfCodeGrab = 30, BfCodePush = 31;
        public const float BfGrabFx = 0.5f, BfPushFx = 0.55f;

        class BsHit
        {
            public int Owner, Target, Step, Idx;
            public float T, Dmg;
            public bool Echo;
        }

        readonly List<BsHit> bsHits = new List<BsHit>();

        /// The Blood Brawler step in `combo` (1 Left Jab ... 7 Heart Rip; 0 none yet).
        public static int BsStepOf(int combo) => combo & 7;

        /// How long the move at `step` takes, before Fire Rate.
        public static float BsStepTime(int step) => BfMoves[Math.Max(1, Math.Min(BfSteps, step))].Dur;

        /// When the move's hit `i` lands, s after the press (before Fire Rate).
        public static float BsHitDelay(int step, int i = 0) { var m = BfMoves[Math.Max(1, Math.Min(BfSteps, step))]; return m.HitAt[Math.Min(i, m.HitAt.Length - 1)] * m.Dur; }

        /// How long a move's FxKind.BsBlow plays (before Fire Rate): the move, its last impact, and a lift's time in the air.
        public static float BsFxDur(int step)
        {
            var m = BfMoves[Math.Max(1, Math.Min(BfSteps, step))];
            float d = Math.Max(m.Dur, m.HitAt[m.HitAt.Length - 1] * m.Dur + 0.3f);
            if (step == 3)
                d = Math.Max(d, BsHitDelay(3) + BfUpAir);
            if (step == 4)
                d = Math.Max(d, BsHitDelay(4) + BfRiseAir);
            return d;
        }

        /// The enemy a Fire press (or the Grip) works on: the one nearest `at` whose body is within BfGrab of it, in reach;
        /// while the string is going, the marked enemy wherever the cursor is, unless the cursor is on another one.
        /// Screens pass `drawn` to use where enemies are drawn (the cursor's marker).
        public Enemy BfTarget(Player p, V2 at, bool drawn = false, bool sticky = true)
        {
            float reach = WeaponRange(p);
            Enemy best = null;
            float bestGap = BfGrab;
            foreach (var e in AllFoes(by: p.Id))
            {
                if (IsSpawning(e) || e.Hp <= 0f)
                    continue;
                V2 pos = drawn ? e.Disp : e.Pos;
                float gap = pos.DistanceTo(at) - e.Radius;
                if (gap <= bestGap && pos.DistanceTo(p.Pos) - e.Radius <= reach)
                {
                    best = e;
                    bestGap = gap;
                }
            }
            Enemy mark;
            if (sticky && (best == null || best.Id == p.BsTarget) && p.BsTarget != 0 && p.BsT > 0f && TryFoe(p.BsTarget, out mark) && mark.Hp > 0f
                && !IsSpawning(mark) && (drawn ? mark.Disp : mark.Pos).DistanceTo(p.Pos) - mark.Radius <= reach)
                return mark;
            return best;
        }

        /// Host: one press of fire with the Blood Brawler (from FireBloodWeapon): a punch while gripping, else the next move.
        void FireBloodBrawler(Player p, float dmg, int extra)
        {
            if (p.GripT > 0f)
            {
                GripPunch(p, dmg);
                return;
            }
            var e = BfTarget(p, p.AimAt);
            if (e == null)
                return;
            int last = BsStepOf(p.Combo);
            bool going = last >= 1 && last < BfSteps && p.ComboT > 0f;
            bool same = e.Id == p.BsTarget || p.BsTarget == 0;  // (the mark died: the string carries on to the next enemy)
            int step = going && same ? last + 1 : 1;
            int count = ((p.Combo >> 3) + 1) & 31;
            p.Combo = (count << 3) | step;
            float rate = Math.Max(0.1f, FireRate(p)), dur = BsStepTime(step) / rate;
            p.ComboT = dur + BfWindow;
            p.FireCd = dur;
            p.BsTarget = e.Id;
            p.BsT = BfThread;
            if (!casting)
                PayHealth(p, p.MaxHp * BfMoveCost, p.Weapon.Name);
            float d = p.Weapon.Damage * dmg;
            QueueBsMove(p, e, step, d, rate, false);
            BroadcastFx(FxKind.BsBlow, e.Pos, new V2(e.Id, p.Id), BsRed, step, BsFxDur(step) / rate, step == BfSteps ? Sfx.BrawlerFinisher : Sfx.BrawlerJab);
            if (extra > 0)  // each extra projectile: the move lands on one more enemy near the mark too, at BfEchoMult (the nearest first)
            {
                var near = new List<Enemy>();
                foreach (var o in AllFoes(by: p.Id))
                    if (o != e && Targetable(o) && o.Pos.CloserThan(e.Pos, GripNear * 2f + o.Radius))
                        near.Add(o);
                near.Sort((a, b) => a.Pos.DistanceSq(e.Pos).CompareTo(b.Pos.DistanceSq(e.Pos)));
                for (int i = 0; i < near.Count && i < extra; i++)
                {
                    QueueBsMove(p, near[i], step, d * BfEchoMult, rate, true);
                    BroadcastFx(FxKind.BsBlow, near[i].Pos, new V2(near[i].Id, p.Id), BsRed, step + BfCodeEcho, BsFxDur(step) / rate, Sfx.None);
                }
            }
        }

        void QueueBsMove(Player p, Enemy e, int step, float dmg, float rate, bool echo)
        {
            var m = BfMoves[step];
            for (int i = 0; i < m.HitAt.Length; i++)
                bsHits.Add(new BsHit { Owner = p.Id, Target = e.Id, Step = step, Idx = i, T = -m.HitAt[i] * m.Dur / rate, Dmg = dmg * m.Mult[i], Echo = echo });
        }

        /// A Blood Brawler hit: the damage (more on an airborne enemy), credited to the weapon, through the usual on-hit effects.
        void BsHurt(Player p, Enemy e, float dmg, V2 dir)
        {
            if (e.BsLiftT > 0f)
                dmg *= BfAirMult;
            string was = CreditTo("weapon");
            HurtEnemy(e, dmg, p.Id);
            ModHit(e, p.Id, dmg, Defs.BloodBrawlerShot, dir);
            dmgSrc = was;
            p.Run.ShotsFired++;
            p.Run.ShotsHit++;
        }

        /// Throw `e` in the air for `t` s, stunned (a Heavy or a boss only takes the hit).
        void BfLift(Enemy e, float t)
        {
            if (Heavy(e))
                return;
            e.BsLiftT = Math.Max(e.BsLiftT, t);
            Stun(e, t);
        }

        /// One hit of a move landing on `e` (the marked enemy, or an echo).
        void LandBsMove(Player p, Enemy e, BsHit h)
        {
            V2 away = AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim));
            bool moves = !Heavy(e);
            if (h.Step == BfCodePunchL || h.Step == BfCodePunchR)
            {
                BsHurt(p, e, h.Dmg, (away + away.Orthogonal() * (h.Step == BfCodePunchL ? 1f : -1f)).Normalized());
                if (h.Idx > 0)
                    ApplyBleed(e, h.Dmg * BfBleed * 2f, p.Id);  // (every GripBleedEvery punches)
                return;
            }
            BsHurt(p, e, h.Dmg, away);
            switch (h.Step)
            {
                case 2:  // Right Cross: a shove
                    if (moves)
                        KnockEnemy(e, away * BfShove);
                    break;
                case 3:  // Uppercut: thrown in the air
                    BfLift(e, BfUpAir);
                    break;
                case 4:  // Double Rise: juggled higher by each fist
                    BfLift(e, h.Idx == 0 ? BfRiseAir : BfRiseAir * 0.75f);
                    break;
                case 5:  // Flurry: every other jab opens a cut
                    if (h.Idx % 2 == 1)
                        ApplyBleed(e, h.Dmg * BfBleed * 2f, p.Id);
                    break;
                case 6:  // Grab & Reel: dragged toward you (never into you)
                {
                    float room = e.Pos.DistanceTo(p.Pos) - e.Radius - p.Def.BodyR - 20f;
                    if (moves && room > 0f)
                        KnockEnemy(e, away * -Math.Min(BfPull, room));
                    break;
                }
                case 7:  // Heart Rip: the fists plunge in, then rip its blood out to you
                    ApplyBleed(e, h.Dmg * BfBleed, p.Id);
                    if (h.Idx == 1 && !h.Echo)
                    {
                        Heal(p, p.MaxHp * BfRipHeal, p, p.Weapon.Name);
                        BroadcastFx(FxKind.Drain, e.Pos, p.Pos, BsRed, 3f, 0.35f, Sfx.None);
                    }
                    break;
            }
        }

        // --- Alt: Grip & Pound ---------------------------------------------------------------

        /// Host: Alt with the Blood Brawler (`at`: the cursor): the fists grab the enemy at the cursor and the ones near it, yank them in and stun them.
        void HostGrip(Player p, V2 at)
        {
            if (p.Weapon.Id != WeaponId.BloodBrawler || p.Downed || p.GripCd > 0f || p.GripT > 0f || State == MatchState.GameOver)
                return;
            var t = BfTarget(p, at, false, false) ?? BfTarget(p, at);  // (the cursor when Alt was pressed)
            if (t == null || !Targetable(t))
                return;
            int max = GripMax + p.Stats.GripBonus;  // (Puppeteer: one more)
            var near = new List<Enemy>();
            foreach (var o in AllFoes(by: p.Id))
                if (o != t && Targetable(o) && o.Pos.CloserThan(t.Pos, GripNear + o.Radius))
                    near.Add(o);
            near.Sort((a, b) => a.Pos.DistanceSq(t.Pos).CompareTo(b.Pos.DistanceSq(t.Pos)));
            if (near.Count > max)
                near.RemoveRange(max, near.Count - max);
            if (!casting)
                PayHealth(p, p.MaxHp * GripCost, p.Weapon.Name);
            float stun = GripStun + p.Stats.GripStunBonus;  // (Puppeteer: longer)
            V2 fwd = AwayFrom(t.Pos, p.Pos, V2.FromAngle(p.Aim)), side = fwd.Orthogonal();
            V2 hold = p.Pos + fwd * (p.Def.BodyR + GripHold + t.Radius);
            BfYank(t, hold);
            Stun(t, stun);
            BroadcastFx(FxKind.BsBlow, t.Pos, new V2(t.Id, p.Id), BsRed, BfCodeGrab, BfGrabFx, Sfx.BrawlerGrip);
            p.GripBound.Clear();
            float first = 0f;
            for (int i = 0; i < near.Count; i++)
            {
                var o = near[i];
                float sgn = (o.Pos - t.Pos).Dot(side) < 0f ? -1f : 1f;  // each keeps its own side of the held one (left: -side)...
                if (i == 0)
                    first = sgn;
                else if (i == 1)
                    sgn = -first;  // ...but two of them go one each side
                BfYank(o, hold + side * (sgn * (t.Radius + o.Radius + 18f)) + fwd * 26f);
                Stun(o, stun);
                p.GripBound.Add(o.Id);
                BroadcastFx(FxKind.BsBlow, o.Pos, new V2(o.Id, p.Id), BsRed, BfCodeGrab, BfGrabFx, Sfx.None);
            }
            p.GripSrc = t.Id;
            p.GripT = stun;
            p.GripN = 0;
            p.GripSide = 0;
            p.GripCd = GripCooldown;
            p.FireCd = Math.Min(p.FireCd, 0.15f);
            p.BsTarget = t.Id;
            p.BsT = Math.Max(p.BsT, stun + 0.5f);
        }

        /// Pull `e` (not a Heavy or a boss) to `to`, sliding there.
        void BfYank(Enemy e, V2 to)
        {
            if (Heavy(e))
                return;
            KnockEnemy(e, to - e.Pos - e.KnockLeft);
        }

        /// A punch while gripping: left, then right; it hits the held enemy and the gripped ones on that side.
        void GripPunch(Player p, float dmg)
        {
            Enemy t;
            if (!TryFoe(p.GripSrc, out t) || !Targetable(t))
                return;
            bool fresh = !p.BfFireWas;
            p.FireCd = (fresh ? GripPunchCd : GripHeldCd) / Math.Max(0.1f, FireRate(p));
            bool left = p.GripSide == 0;
            p.GripSide ^= 1;
            p.GripN = Math.Min(255, p.GripN + 1);
            int code = left ? BfCodePunchL : BfCodePunchR;
            float d = p.Weapon.Damage * dmg * GripPunchMult;
            bool bleed = p.GripN % GripBleedEvery == 0;
            bsHits.Add(new BsHit { Owner = p.Id, Target = t.Id, Step = code, Idx = bleed ? 1 : 0, T = -BfPunchHit, Dmg = d });
            V2 fwd = AwayFrom(t.Pos, p.Pos, V2.FromAngle(p.Aim));
            foreach (int id in p.GripBound)
            {
                Enemy o;
                if (TryFoe(id, out o) && Targetable(o) && ((o.Pos - t.Pos).Dot(fwd.Orthogonal()) < 0f) == left)  // (left: the -Orthogonal side)
                    bsHits.Add(new BsHit { Owner = p.Id, Target = o.Id, Step = code, T = -BfPunchHit, Dmg = d });
            }
            BroadcastFx(FxKind.BsBlow, t.Pos, new V2(t.Id, p.Id), BsRed, code, 0.3f, Sfx.BrawlerJab);
        }

        /// The stun ran out: the fists shove everything gripped away, harder for every punch.
        void GripPush(Player p)
        {
            float d = p.Weapon.Damage * (GripPushBase + GripPushPer * p.GripN);
            var all = new List<int>(p.GripBound);
            all.Insert(0, p.GripSrc);
            bool any = false;
            foreach (int id in all)
            {
                Enemy e;
                if (!TryFoe(id, out e) || !Targetable(e))
                    continue;
                V2 away = AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim));
                BsHurt(p, e, d, away);
                if (!Heavy(e))
                    KnockEnemy(e, away * GripShove);
                BroadcastFx(FxKind.BsBlow, e.Pos, new V2(e.Id, p.Id), BsRed, BfCodePush, BfPushFx, any ? Sfx.None : Sfx.Explode);
                any = true;
            }
            EndGrip(p);
        }

        void EndGrip(Player p)
        {
            p.GripT = 0f;
            p.GripSrc = 0;
            p.GripN = 0;
            p.GripBound.Clear();
        }

        void ClearBloodBrawler(Player p)
        {
            p.BsTarget = 0;
            p.BsT = 0f;
            EndGrip(p);
        }

        /// Your own game: Alt was pressed with the Blood Brawler (the host checks the rest).
        bool LocalGrip(Player me, bool pressed, V2 aimAt)
        {
            if (me.Weapon.Id != WeaponId.BloodBrawler)
                return false;
            if (!pressed)
                return true;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.Grip, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.Grip);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// Host, every tick: the string's window and the mark running out, the grip holding and ending in its shove,
        /// airborne enemies coming down, and the moves' hits landing.
        void TickBloodBrawler(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.GripCd = Math.Max(0f, p.GripCd - dt);
                if (p.Weapon.Id != WeaponId.BloodBrawler || p.Downed)
                {
                    if (p.BsTarget != 0 || p.GripT > 0f)
                        ClearBloodBrawler(p);
                    p.BfFireWas = false;
                    continue;
                }
                p.BfFireWas = p.Firing;  // (FireBloodBrawler runs before this: next tick's press is fresh if this one wasn't held)
                if (BsStepOf(p.Combo) != 0 && p.GripT <= 0f && (p.ComboT -= dt) <= 0f)
                    p.Combo &= ~7;  // back to the Left Jab (the step count stays)
                Enemy t;
                if (p.BsTarget != 0 && ((p.BsT -= dt) <= 0f || !TryFoe(p.BsTarget, out t) || t.Hp <= 0f))
                {
                    p.BsTarget = 0;  // (the step stays for the window: the string carries on to the next enemy)
                    p.BsT = 0f;
                }
                if (p.GripT > 0f)
                {
                    p.GripBound.RemoveAll(id => { Enemy o; return !TryFoe(id, out o) || o.Hp <= 0f; });
                    if (!TryFoe(p.GripSrc, out t) || t.Hp <= 0f)
                    {
                        if (p.GripBound.Count == 0)
                        {
                            EndGrip(p);
                            continue;
                        }
                        p.GripSrc = p.GripBound[0];  // the held one died: hold the next
                        p.GripBound.RemoveAt(0);
                    }
                    if ((p.GripT -= dt) <= 0f)
                        GripPush(p);
                }
            }
            foreach (var e in Enemies.Values)
                if (e.BsLiftT > 0f)
                    e.BsLiftT -= dt;
            for (int i = bsHits.Count - 1; i >= 0; i--)
            {
                var h = bsHits[i];
                if ((h.T += dt) < 0f)
                    continue;
                bsHits.RemoveAt(i);
                Player p;
                Enemy e;
                if (Players.TryGetValue(h.Owner, out p) && !p.Downed && TryFoe(h.Target, out e) && Targetable(e))
                    LandBsMove(p, e, h);
            }
        }

        // --- Network: the player's Blood Brawler fields (SyncPlayer) ---

        void SyncBloodBrawler(NetSync s, Player p)
        {
            s.Int(ref p.BsTarget);  // the Blood Brawler's mark, thread and Grip
            s.Float(ref p.BsT);
            s.Float(ref p.GripT);
            s.Int(ref p.GripSrc);
            s.Byte(ref p.GripN);
            int bound = Math.Min(255, p.GripBound.Count);
            s.Byte(ref bound);
            if (s.Reading)
                p.GripBound.Clear();
            for (int k = 0; k < bound; k++)
            {
                int boundId = s.Reading ? 0 : p.GripBound[k];
                s.Int(ref boundId);
                if (s.Reading)
                    p.GripBound.Add(boundId);
            }
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): Grip & Pound on a crowd, or on an enemy that got close
        static bool BloodBrawlerBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            if (late || me.GripT > 0f || me.GripCd > 0f)
                return false;
            var t = g.BfTarget(me, aimAt, false, false);
            if (t == null)
                return false;
            return g.Tap(g.EnemiesNear(t.Pos, GripNear) >= 2 || t.Pos.DistanceTo(me.Pos) < 160f, 10.5f);
        }
    }
}
