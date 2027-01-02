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
    ///     move's time): Right Cross shoves, Uppercut and Double Rise throw it in the air (stunned; Launch.cs: every
    ///     player's hits on it there do LaunchMult), Flurry and Heart Rip bleed it, Grab & Reel pulls it in,
    ///     Heart Rip's second hit heals you BfRipHeal. Each extra projectile lands every move on one more enemy near the mark,
    ///     at BfEchoMult. Heavies and bosses take the hits but aren't moved.
    ///   - Alt (Msg.WeaponDash, WeaponAlt.Puppet), the Puppet Flail: BloodBrawlerPuppet.cs.
    public partial class Game
    {
        /// Its entry (HemomancerWeapons, Hemomancer.cs): its numbers, its place in the lobby and its text.
        static WeaponDef BloodBrawlerDef() => new WeaponDef
        {
            Damage = 15f, FireInterval = 0.22f, Reach = 320f,
            Id = WeaponId.BloodBrawler, Kit = Kit.Hemomancer, Role = Role.Dps, Choice = 2, Sound = Sfx.BrawlerJab,
            Range = (g, p, w, x) => p.Def.BodyR + w.Reach * p.Stats.ShotSpeedMult,
            BotAlt = BloodBrawlerBotAlt,
            Name = "Blood Brawler",
            Desc = "Primary Fire: A phantom boxer of blood on your strings beats an enemy at mid range with a seven-move string.\n\nAlternative Fire: Puppet Flail: grab an enemy, swing it round you into the others, then slam it down where you aim. One too heavy to lift is hammered instead.",
            ExtraDesc = "+1 echo: every move also lands on the next enemy nearest the mark (50% damage)",
        };

        /// Its upgrade card (HemomancerCards, Hemomancer.cs).
        static UpgradeDef BloodBrawlerCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.BloodBrawler }, MaxStacks = 2, Name = "Puppeteer", Desc = "The Blood Brawler's Puppet Flail swings one more round before the slam",
            Apply = s => { s.PuppetRounds += 1; } };

        public const float BfWindow = 0.9f, BfThread = 1.4f, BfGrab = 60f;
        public const float BfShove = 24f, BfPull = 80f, BfEchoMult = 0.5f;
        public const float BfUpAir = 0.6f, BfRiseAir = 0.8f, BfBleed = 0.3f, BfRipHeal = 0.02f;
        public const float BfMoveCost = 0.01f;  // a share of your max health
        public const float BfEchoNear = 180f;  // how near the mark an extra projectile's echo looks for its enemy
        public const int BfSteps = 7;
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

        // FxKind.BsBlow codes (its Radius): a move is its step (1-7, +10 an echo); the Puppet Flail's are in BloodBrawlerPuppet.cs.
        public const int BfCodeEcho = 10;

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

        /// The enemy a Fire press (or the Puppet Flail) works on: the one nearest `at` whose body is within BfGrab of it, in reach;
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

        /// Host: one press of fire with the Blood Brawler (from FireBloodWeapon): the next move.
        void FireBloodBrawler(Player p, float dmg, int extra)
        {
            var e = BfTarget(p, p.AimAt);
            if (e == null || p.PuppetT > 0f)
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
                    if (o != e && Targetable(o) && o.Pos.CloserThan(e.Pos, BfEchoNear + o.Radius))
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

        /// A Blood Brawler hit: the damage, credited to the weapon, through the usual on-hit effects.
        void BsHurt(Player p, Enemy e, float dmg, V2 dir)
        {
            string was = CreditTo("weapon");
            HurtEnemy(e, dmg, p.Id);
            ModHit(e, p.Id, dmg, Defs.BloodBrawlerShot, dir);
            dmgSrc = was;
            p.Run.ShotsFired++;
            p.Run.ShotsHit++;
        }

        /// One hit of a move landing on `e` (the marked enemy, or an echo).
        void LandBsMove(Player p, Enemy e, BsHit h)
        {
            V2 away = AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim));
            BsHurt(p, e, h.Dmg, away);
            switch (h.Step)
            {
                case 2:  // Right Cross: a shove
                    PushFoe(e, away * BfShove);
                    break;
                case 3:  // Uppercut: thrown in the air
                    Launch(e, BfUpAir, true);
                    break;
                case 4:  // Double Rise: juggled higher by each fist
                    Launch(e, h.Idx == 0 ? BfRiseAir : BfRiseAir * 0.75f, true);
                    break;
                case 5:  // Flurry: every other jab opens a cut
                    if (h.Idx % 2 == 1)
                        ApplyBleed(e, h.Dmg * BfBleed * 2f, p.Id);
                    break;
                case 6:  // Grab & Reel: dragged toward you (never into you)
                {
                    float room = e.Pos.DistanceTo(p.Pos) - e.Radius - p.Def.BodyR - 20f;
                    if (room > 0f)
                        PushFoe(e, away * -Math.Min(BfPull, room));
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

        void ClearBloodBrawler(Player p)
        {
            p.BsTarget = 0;
            p.BsT = 0f;
            EndPuppet(p);
        }

        /// Host, every tick: the string's window and the mark running out, the Puppet Flail, and the moves' hits landing.
        void TickBloodBrawler(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.PuppetCd = Math.Max(0f, p.PuppetCd - dt);
                if (p.Weapon.Id != WeaponId.BloodBrawler || p.Downed)
                {
                    if (p.BsTarget != 0 || p.PuppetT > 0f)
                        ClearBloodBrawler(p);
                    continue;
                }
                if (BsStepOf(p.Combo) != 0 && p.PuppetT <= 0f && (p.ComboT -= dt) <= 0f)
                    p.Combo &= ~7;  // back to the Left Jab (the step count stays)
                Enemy t;
                if (p.BsTarget != 0 && ((p.BsT -= dt) <= 0f || !TryFoe(p.BsTarget, out t) || t.Hp <= 0f))
                {
                    p.BsTarget = 0;  // (the step stays for the window: the string carries on to the next enemy)
                    p.BsT = 0f;
                }
                if (p.PuppetT > 0f)
                    TickPuppet(p, dt);
            }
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
            s.Int(ref p.BsTarget);  // the Blood Brawler's mark and thread
            s.Float(ref p.BsT);
            SyncPuppet(s, p);
        }
    }
}
