using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Healer Hemomancer's fourth weapon (the lobby's 4th key), the Heart Flail: a living heart on a chain of veins, swung as a real
    /// flail (Docs/HeartFlail.md). HeartFlailRig.cs is its physics: a heavy heart on a chain, pulled by your hand. The host's rig decides
    /// every hit; here is what each does. The heart beats at Player.HfBpm (HfBpmMin-HfBpmMax); every enemy hit quickens it (HfBpmHit,
    /// HfBpmSpinHit while spinning) and it slows by HfBpmDecay a second.
    ///   Fire, clicked: a Swing. It winds up as you press, then the heart comes round for the weapon's damage to each enemy it strikes,
    ///     HfBleed a second of bleed and a HfKnock shove. Each body slows it; a shield throws it back and ends the swing. Swings
    ///     alternate sides. Each hit squeezes out HfDrops blood drops (+1 an extra projectile) that fly to the most hurt player near the
    ///     heart (you too) and heal HfDropHeal each (FxKind.HeartDrops; host: heartDrops).
    ///   The third click in a row: a Smash, overhead, over shields: the weapon's damage within HfSmashR of where it lands, HfSmashStun of stun.
    ///   Fire, held: the Spin. It takes HfFeel.SpinUp to reach full speed; it hits for HfSpinMult x damage, at most once in 0.4 s
    ///     each, with a HfSpinShove shove, and every heartbeat heals the allies within HfPulseR of you HfPulseHeal (FxKind.HeartPulse).
    ///   Caught: the chain wraps a regular enemy too close for the heart (HfCatchMult x damage) and holds it up to CaughtTime. A click, or
    ///     holding Fire, yanks it to your feet for the weapon's damage and HfYankStun of stun. Never a boss or a Heavy.
    ///   Alt (Msg.WeaponDash WeaponAlt.HeartThrow): Open Heart. The heart comes round and flies to your cursor (up to HfThrowRange), faster
    ///     and harder out of a spin (HfLandMult-HfLandFast x damage within HfLandR), stops at walls, then roots there for HfRootTime: a vein
    ///     runs from it to every ally within HfVeinR, healing HfVeinHps each. Then it reels back. HfThrowCd cooldown from the throw
    ///     (Player.HfCd). No Fire while the heart is out.
    ///   Alt again once it has landed: Rupture. The heart bursts: the weapon's damage and HfRuptureBleeds bleeds within HfRuptureR, and it
    ///     reels home at once, the healing left given up.
    ///   Cardiac Burst: once the beat reaches HfBpmMax it holds there and the next beat heals everyone within HfBurstR of you HfBurstHeal
    ///     (you too), shoves regular enemies HfBurstKnock and sets the heart back to HfBpmMin (FxKind.HeartBurst).
    ///   At or under HfLowHp of your health every heal of the flail is HfLowMult stronger (the Hemomancer gives its blood away).
    ///   Pacemaker (Rare card): the heart quickens 50% faster per hit and its pulses and bursts heal 50% more.
    /// Replicated (Player.HfMode, HfPhase, HfT, HfSide, HfPos, HfZ, HfVel, HfHeld, HfBpm, HfBeats, HfCd): every other screen runs its own rig
    /// for the look, led by those (TickHeartFlailLook); Game/HeartFlailLook.cs draws the heart and chain from the rig.
    public partial class Game
    {
        /// Its entry (HemomancerWeapons, Hemomancer.cs): its numbers, its place in the lobby and its text.
        static WeaponDef HeartFlailDef() => new WeaponDef
        {
            Damage = 26f, FireInterval = 0.45f, Reach = 105f, BotRange = 100f,
            Id = WeaponId.HeartFlail, Kit = Kit.Hemomancer, Role = Role.Healer, Choice = 3, Melee = true, Sound = Sfx.SwingHeavy,
            Mods = WeaponMods.As(ModId.Homing, WeaponKind.Area),
            Range = (g, p, w, x) => g.HfSpinROf(p) + HfHeartR,
            BotAlt = HeartFlailBotAlt,
            Name = "Heart Flail",
            Desc = "Primary Fire: Click to swing a living heart that makes enemies bleed and sprays healing blood; every third click smashes down over shields. Its chain catches enemies too close for the heart: click to yank them in. Hold to spin it, healing allies near you with every heartbeat. Hits quicken the beat: at 180 the next beat is a Cardiac Burst.\n\nAlternative Fire: Open Heart: throw the heart to your cursor, harder out of a spin; it roots and heals every ally near it through its veins. Press again to Rupture it: it bursts, bleeding enemies round it, and comes home.",
            ExtraDesc = "+1 blood drop a hit and 10% more reach",
            AreaDesc = "the heartbeat pulses, the Cardiac Burst, Rupture and Open Heart's veins reach 25% farther",
        };

        /// Its upgrade card (HemomancerCards, Hemomancer.cs).
        static UpgradeDef HeartFlailCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.HeartFlail }, MaxStacks = 2, Name = "Pacemaker", Desc = "The Heart Flail's beat quickens 50% faster with each hit, and its pulses and Cardiac Burst heal 50% more",
            Apply = s => { s.HfBpmMult += 0.5f; s.HfPulseMult += 0.5f; } };

        public const byte HfRest = 0, HfSwing = 1, HfSpin = 2, HfFly = 3, HfRoot = 4, HfReel = 5, HfSmash = 6, HfCaught = 7;
        public const float HfHeartR = 20f, HfSpinR = 115f, HfSpinMult = 0.5f, HfSpinShove = 30f;
        public const float HfSmashR = 58f, HfSmashStun = 0.9f, HfSmashShove = 40f, HfCatchMult = 0.5f, HfYankStun = 1.1f, HfYankTo = 42f;
        public const float HfBpmMin = 60f, HfBpmMax = 180f, HfBpmHit = 15f, HfBpmSpinHit = 7f, HfBpmDecay = 15f, HfBpmSpinDecay = 6f;
        public const float HfBleed = 4f, HfKnock = 80f;
        public const int HfDrops = 3;
        public const float HfDropHeal = 6f, HfDropRange = 320f, HfDropFlight = 0.45f;
        public const float HfPulseHeal = 5f, HfPulseR = 150f, HfBurstHeal = 30f, HfBurstR = 220f, HfBurstKnock = 90f;
        public const float HfThrowRange = 360f, HfPassMult = 0.5f, HfLandMult = 1f, HfLandFast = 1.6f, HfLandR = 70f, HfRootTime = 3f, HfVeinR = 200f, HfVeinHps = 8f;
        public const float HfRuptureR = 120f, HfRuptureKnock = 60f, HfRuptureWait = 0.15f;
        public const int HfRuptureBleeds = 3;
        public const float HfThrowCd = 12f, HfLowHp = 0.3f, HfLowMult = 1.5f, HfExtraReach = 0.1f;
        public static readonly Rgba HfBlood = new Rgba(0.88f, 0.2f, 0.29f), HfDeep = new Rgba(0.48f, 0.05f, 0.12f),
            HfPink = new Rgba(1f, 0.54f, 0.59f), HfGreen = new Rgba(0.35f, 0.94f, 0.5f), HfGold = Rgba.Gold;

        public static float HfEase(float x) { x = Math.Max(0f, Math.Min(1f, x)); return 1f - (1f - x) * (1f - x) * (1f - x); }

        /// How much longer the chain is (extra projectiles: 10% each), and how far the heart reaches spinning.
        float HfLong(Player p) => 1f + HfExtraReach * ExtraShots(p);
        public float HfSpinROf(Player p) => HfSpinR * HfLong(p);

        /// How strongly this player's flail heals now: Pacemaker isn't here (pulses only), the low-health bonus is.
        static float HfHealMult(Player p) => p.MaxHp > 0f && p.Hp <= p.MaxHp * HfLowHp ? HfLowMult : 1f;

        class HfHost
        {
            public HeartFlailRig Rig;
            public float BpmF = HfBpmMin, Beat;
            public bool FireNow, Primed;  // Primed: the beat reached HfBpmMax, the next one bursts
            public readonly List<Enemy> Near = new List<Enemy>();  // who the rig can touch this tick
            // another screen's: the host's last word on it, how old that is, how long this screen has disagreed
            public float SeenT = -1f, Age, Apart;
            public byte SeenMode = 255;
        }
        readonly Dictionary<int, HfHost> hfHost = new Dictionary<int, HfHost>();

        HfHost HfOf(Player p)
        {
            HfHost h;
            if (!hfHost.TryGetValue(p.Id, out h))
            {
                hfHost[p.Id] = h = new HfHost { Rig = new HeartFlailRig() };
                h.Rig.LandAt = HfLandAt;
                h.Rig.Reset(p.Pos, p.Aim);
            }
            return h;
        }

        /// Player p's flail as this game has it: the look draws it.
        internal HeartFlailRig HfRigOf(Player p) => HfOf(p).Rig;

        /// Host, from the trigger chain (Game.cs) while the Heart Flail is out and you can attack: Fire this tick.
        void HfTrigger(Player p, float dt)
        {
            var h = HfOf(p);
            h.FireNow = p.Firing && !p.ParryActive && State != MatchState.GameOver;
        }

        /// Host, every tick for every player: the trigger, the rig's motion and what it hit, the beat.
        void TickHeartFlail(Player p, float dt)
        {
            p.HfCd = Math.Max(0f, p.HfCd - dt);
            if (p.Weapon.Id != WeaponId.HeartFlail || p.Downed)
            {
                if (p.HfMode != HfRest || p.HfBpm != (byte)HfBpmMin || hfHost.ContainsKey(p.Id))
                    ClearHeartFlail(p);
                return;
            }
            var h = HfOf(p);
            var rig = h.Rig;
            rig.Trigger(dt, h.FireNow);
            h.FireNow = false;
            HfStepRig(p, h, dt, p.Pos);
            HfEvents(p, h, p.Weapon.Damage * p.Stats.DmgMult);
            Enemy held = rig.HeldId != 0 ? HfFoe(h, rig.HeldId) : null;
            if (held != null)
                Stun(held, 0.15f);
            if (rig.Mode == HfRoot)
            {
                float vr = HfVeinR * AreaMult(p), heal = HfVeinHps * dt * HfHealMult(p);
                foreach (var q in Players.Values)
                    if (q.Id != p.Id && !q.Downed && !q.Pos.FartherThan(rig.Heart, vr))
                        Heal(q, heal, p);
                if (rig.T >= HfRootTime || p.Pos.FartherThan(rig.Heart, HfThrowRange * 1.6f))
                {
                    rig.ReelIn();
                    HfEvents(p, h, 0f);
                }
            }
            HfShow(p, rig);
            // the beat
            if (h.BpmF >= HfBpmMax - 0.01f)
                h.Primed = true;  // (held at full until the burst)
            if (!h.Primed)
                h.BpmF = Math.Max(HfBpmMin, h.BpmF - (p.HfMode == HfSpin ? HfBpmSpinDecay : HfBpmDecay) * dt);
            h.Beat += dt * h.BpmF / 60f;
            if (h.Beat >= 1f)
            {
                h.Beat -= 1f;
                HfBeat(p, h);
            }
            p.HfBpm = (byte)Math.Round(h.BpmF);
        }

        /// The rig's state in the player's replicated fields.
        static void HfShow(Player p, HeartFlailRig rig)
        {
            p.HfMode = rig.Mode; p.HfPhase = rig.Phase; p.HfT = rig.T;
            p.HfSide = rig.Mode == HfSpin || rig.Mode == HfFly ? rig.SpinDir : rig.Side;
            p.HfPos = rig.Heart; p.HfZ = rig.HeartZ; p.HfVel = rig.Vel; p.HfHeld = rig.HeldId;
        }

        /// One tick of the rig, `at` where its player is: who and what is in reach of the chain, then the motion.
        void HfStepRig(Player p, HfHost h, float dt, V2 at)
        {
            var rig = h.Rig;
            rig.Long = HfLong(p);
            rig.BeginFoes();
            h.Near.Clear();
            if (!rig.Asleep || rig.Mode != HfRest || !at.CloserThan(rig.At, 0.05f))
            {
                bool gone = HeartFlailRig.Out(rig.Mode) && rig.Phase != HeartFlailRig.Wind;
                V2 mid = gone ? rig.Heart : at;
                float reach = gone ? 70f : HfSpinROf(p) + 45f;
                if (IsHost)
                    foreach (var e in FoesInCircle(mid, reach, by: p.Id))
                        HfAddFoe(h, e, mid, dt);
                else
                    foreach (var e in Enemies.Values)
                        if (e.Hp > 0f && e.SpawnT <= 0f && !e.Pos.FartherThan(mid, reach + e.Radius))
                            HfAddFoe(h, e, mid, dt);
                HfAddWalls(rig, mid, reach);
            }
            rig.Step(dt, at, p.Aim, Math.Max(0.5f, Math.Min(2.5f, FireRate(p))));
            V2 heart = rig.Heart, inside = ClampToArena(heart, 12.5f);
            if (!inside.CloserThan(heart, 0.01f))
                rig.KeepAt(inside);
        }

        /// `from`: where a hit comes from, for a shield (you, or the thrown heart).
        void HfAddFoe(HfHost h, Enemy e, V2 from, float dt)
        {
            bool heavy = Heavy(e) || e.Stand != null;
            var brain = BrainOf(e.Type);
            bool guarded = e.Stand == null && brain != null && brain.Guard != null && brain.Guard.Blocks(this, e, from);
            float r = heavy ? e.Radius : e.Radius * 0.75f, size = e.Radius / 14f;
            V2 at = IsHost ? e.Pos : e.Disp;
            h.Rig.AddFoe(e.Id, at, r, 20f + e.Radius, heavy ? 40f : Math.Max(0.5f, Math.Min(4f, size * size * (IsWallKin(e.Type) ? 2f : 1f))), heavy, guarded, dt);
            h.Near.Add(e);
        }

        static Enemy HfFoe(HfHost h, int id)
        {
            foreach (var e in h.Near)
                if (e.Id == id)
                    return e;
            return null;
        }

        /// The walls, pillars, shifting walls, crates and barrels the chain can meet round `at`. It passes over low walls.
        void HfAddWalls(HeartFlailRig rig, V2 at, float reach)
        {
            var d = ActiveLayout;
            if (d != null)
                foreach (var s in d.Solids)
                {
                    if (!Counts(s) || Math.Abs(s.Pos.X - at.X) > reach + (s.Round ? s.R : s.HW) || Math.Abs(s.Pos.Y - at.Y) > reach + (s.Round ? s.R : s.HH))
                        continue;
                    rig.AddWall(new HeartFlailRig.Wall { X = s.Pos.X, Y = s.Pos.Y, Round = s.Round, HW = s.Round ? s.R : s.HW, HH = s.HH, C = 1, S = 0, H = 1000 });
                }
            var shifts = ShiftWallsNow;
            for (int i = 0; i < shifts.Length; i++)
            {
                if (!shifts[i].Near(at, reach))
                    continue;
                var pose = shifts[i].PoseAt(TrapClock);
                rig.AddWall(new HeartFlailRig.Wall { X = pose.Mid.X, Y = pose.Mid.Y, HW = pose.Form.HW, HH = pose.Form.HH, C = Math.Cos(pose.Rot), S = Math.Sin(pose.Rot), H = 1000 });
            }
            foreach (var o in PropsNear(at, reach, hfProps))
                if (Solid(o) && o.Hp > 0f)
                    rig.AddWall(new HeartFlailRig.Wall { X = o.Pos.X, Y = o.Pos.Y, Round = Round(o), HW = Round(o) ? PropRadius(o) : HalfW(o), HH = HalfH(o), C = 1, S = 0, H = 30 });
        }
        readonly List<Prop> hfProps = new List<Prop>();

        /// Where a throw from `from` to `to` comes down: short of the first wall in its way, off the crates.
        V2 HfLandAt(V2 from, V2 to)
        {
            const float r = 12.5f, step = 8f;
            V2 way = to - from;
            float d = way.Length;
            if (d > 1f)
            {
                V2 dir = way * (1f / d), at = from;
                bool clear = false;
                for (float k = 0f; k <= d; k += step)
                {
                    V2 next = from + dir * k;
                    if (NearSolid(next, r) || InShiftWall(next, r))
                    {
                        if (clear)
                        {
                            to = at;
                            break;
                        }
                    }
                    else
                    {
                        clear = true;
                        at = next;
                    }
                }
            }
            return ClampToArena(PushOutOfShiftWalls(PushOutOfProps(to, r), r), r);
        }

        /// Host: what the rig did this tick, as damage, shoves, stuns, sounds and effects.
        void HfEvents(Player p, HfHost h, float dmg)
        {
            var rig = h.Rig;
            int cut = 0;
            float cutDmg = 0f;
            for (int i = 0; i < rig.Events.Count; i++)
            {
                var ev = rig.Events[i];
                var e = ev.Id != 0 ? HfFoe(h, ev.Id) : null;
                switch (ev.Kind)
                {
                    case HeartFlailRig.What.Whoosh:
                        p.Run.ShotsFired++;
                        BroadcastSound(Sfx.FlailSwing);
                        break;
                    case HeartFlailRig.What.Spun:
                        BroadcastSound(Sfx.FlailSpin);
                        break;
                    case HeartFlailRig.What.Hit:
                    {
                        if (e == null)
                            break;
                        bool spin = ev.Mode == HfSpin || ev.Mode == HfFly;
                        V2 dir = (ev.Dir + AwayFrom(e.Pos, p.Pos, ev.Dir)).Normalized();
                        if (spin)
                        {
                            HfHitEnemy(p, h, e, dmg * (ev.Mode == HfFly ? HfPassMult : HfSpinMult), HfBpmSpinHit, false, dir * HfSpinShove);
                            MeleeWeightCue(p, 1, 0f, spin: true);
                            break;
                        }
                        HfHitEnemy(p, h, e, dmg, HfBpmHit, true, dir * HfKnock);
                        cut++; cutDmg = dmg;
                        break;
                    }
                    case HeartFlailRig.What.Clang:
                        if (e != null)
                            WearShield(e, dmg * (ev.Mode == HfSpin ? HfSpinMult : 1f));
                        BroadcastFx(FxKind.HeartPulse, ev.At, new V2(p.Id, HfFxClang), new Rgba(1f, 0.85f, 0.55f), 22f, 0.25f, Sfx.Clang);
                        break;
                    case HeartFlailRig.What.Wall:
                        BroadcastFx(FxKind.HeartPulse, ev.At, new V2(p.Id, HfFxClang), new Rgba(1f, 0.85f, 0.55f), 14f, 0.2f, Sfx.StepThump);
                        break;
                    case HeartFlailRig.What.Slam:
                    {
                        int n = 0;
                        foreach (var o in FoesInCircle(ev.At, HfSmashR, by: p.Id))
                        {
                            HfHitEnemy(p, h, o, dmg, HfBpmHit, true, AwayFrom(o.Pos, ev.At, V2.FromAngle(p.Aim)) * HfSmashShove);
                            HfStun(o, HfSmashStun);
                            n++;
                        }
                        MeleeWeightCue(p, n, dmg * 1.4f);
                        BroadcastFx(FxKind.HeartPulse, ev.At, new V2(p.Id, HfFxSlam), HfBlood, HfSmashR, 0.7f, Sfx.FlailSmash);
                        break;
                    }
                    case HeartFlailRig.What.Caught:
                        if (e != null)
                            HfHitEnemy(p, h, e, dmg * HfCatchMult, HfBpmSpinHit, false, V2.Zero);
                        BroadcastFx(FxKind.HeartPulse, ev.At, new V2(p.Id, HfFxCatch), HfPink, 26f, 0.3f, Sfx.FlailCatch);
                        break;
                    case HeartFlailRig.What.Yank:
                        if (e != null)
                        {
                            V2 to = p.Pos - e.Pos;
                            float d = to.Length;
                            if (d > HfYankTo)
                                KnockEnemy(e, to * ((d - HfYankTo) / d));
                        }
                        BroadcastSound(Sfx.FlailReel);
                        break;
                    case HeartFlailRig.What.Arrived:
                        if (e != null)
                        {
                            HfHitEnemy(p, h, e, dmg, HfBpmHit, true, V2.Zero);
                            HfStun(e, HfYankStun);
                            cut++; cutDmg = dmg;
                        }
                        break;
                    case HeartFlailRig.What.Loose:
                        BroadcastSound(Sfx.FlailThrow);
                        break;
                    case HeartFlailRig.What.Landed:
                        HfLand(p, h, ev.At, dmg);
                        break;
                    case HeartFlailRig.What.Reel:
                        BroadcastSound(Sfx.FlailReel);
                        break;
                }
            }
            rig.Events.Clear();
            if (cut > 0)
                MeleeWeightCue(p, cut, cutDmg);  // MeleeHit.cs
        }

        public const float HfFxSplat = 1f, HfFxSlam = 2f, HfFxRupture = 3f, HfFxClang = 4f, HfFxCatch = 5f;  // FxKind.HeartPulse's Pos2.Y

        /// Regular enemies are stunned; a boss or a Heavy is only dazed.
        void HfStun(Enemy e, float t)
        {
            if (e.Hp <= 0f || e.Stand != null)
                return;
            if (Heavy(e))
                Daze(e);
            else
                Stun(e, t);
        }

        /// One enemy struck by the heart: damage and a shove; bleed and blood drops with a full hit; the beat quickens.
        void HfHitEnemy(Player p, HfHost h, Enemy e, float dmg, float bpm, bool full, V2 shove)
        {
            WeaponHurt(e, dmg, p.Id);
            if (full)
                ApplyBleed(e, HfBleed, p.Id);
            if (!shove.IsZero && e.Hp > 0f)
                PushFoe(e, shove);
            if (p.Run.ShotsHit < p.Run.ShotsFired)
                p.Run.ShotsHit++;
            h.BpmF = Math.Min(HfBpmMax, h.BpmF + bpm * p.Stats.HfBpmMult);
            p.HfBpm = (byte)Math.Round(h.BpmF);
            if (full)
                HfSqueeze(p, h.Rig.Heart, HfDrops + ExtraShots(p));  // (the spin's glancing hits squeeze none: its beats heal instead)
            Sounds.Add(Sfx.Hit);
        }

        /// How hard a throw lands: x1 let go standing, up to HfLandFast out of a full spin.
        internal static float HfLandMultOf(float speed) => HfLandMult + (HfLandFast - HfLandMult) * MathX.Clamp01((speed - 820f) / 480f);

        /// The heart lands where it was thrown: it hits round it, then roots.
        void HfLand(Player p, HfHost h, V2 at, float dmg)
        {
            dmg *= HfLandMultOf(h.Rig.ThrowSpeed);
            int n = 0;
            foreach (var e in FoesInCircle(at, HfLandR, by: p.Id))
            {
                HfHitEnemy(p, h, e, dmg, HfBpmHit, true, AwayFrom(e.Pos, at, V2.FromAngle(p.Aim)) * 40f);
                n++;
            }
            MeleeWeightCue(p, n, dmg);
            BroadcastFx(FxKind.HeartPulse, at, new V2(p.Id, HfFxSplat), HfBlood, HfLandR, 0.45f, Sfx.BossSplat);
        }

        /// Alt again on a rooted heart: it bursts, bleeding everyone round it, and comes home.
        void HfRupture(Player p, HfHost h)
        {
            V2 at = h.Rig.Heart;
            float r = HfRuptureR * AreaMult(p), dmg = p.Weapon.Damage * p.Stats.DmgMult;
            string src = CreditTo("weapon");
            int n = 0;
            foreach (var e in FoesInCircle(at, r, by: p.Id))
            {
                HfHitEnemy(p, h, e, dmg, HfBpmHit, true, AwayFrom(e.Pos, at, V2.FromAngle(p.Aim)) * HfRuptureKnock);
                for (int i = 1; i < HfRuptureBleeds; i++)
                    ApplyBleed(e, HfBleed, p.Id);
                n++;
            }
            dmgSrc = src;
            MeleeWeightCue(p, n, dmg * 1.4f);
            BroadcastFx(FxKind.HeartPulse, at, new V2(p.Id, HfFxRupture), HfBlood, r, 0.8f, Sfx.FlailRupture);
            h.Rig.ReelIn();
            HfShow(p, h.Rig);
        }

        /// A heartbeat: a Cardiac Burst at full speed, a healing pulse while spinning, else just the beat (the look counts HfBeats).
        void HfBeat(Player p, HfHost h)
        {
            p.HfBeats = (byte)(p.HfBeats + 1);
            if (State != MatchState.Fighting && State != MatchState.Intermission)
                return;
            if (h.Primed)
            {
                h.Primed = false;
                float r = HfBurstR * AreaMult(p), heal = HfBurstHeal * HfHealMult(p) * p.Stats.HfPulseMult;
                foreach (var q in Players.Values)
                    if (!q.Downed && !q.Pos.FartherThan(p.Pos, r))
                        Heal(q, heal, p);
                foreach (var e in FoesInCircle(p.Pos, r, by: p.Id))
                {
                    if (e.Hp <= 0f)
                        continue;
                    V2 d = e.Pos - p.Pos;
                    PushFoe(e, (d.IsZero ? V2.FromAngle(p.Aim) : d.Normalized()) * HfBurstKnock);
                }
                h.BpmF = HfBpmMin;
                p.HfBpm = (byte)HfBpmMin;
                BroadcastFx(FxKind.HeartBurst, p.Pos, new V2(p.Id, 0f), HfGold, r, 0.7f, Sfx.Shockwave);
                return;
            }
            if (p.HfMode == HfSpin)
            {
                float r = HfPulseR * AreaMult(p), heal = HfPulseHeal * HfHealMult(p) * p.Stats.HfPulseMult;
                foreach (var q in Players.Values)
                    if (q.Id != p.Id && !q.Downed && !q.Pos.FartherThan(p.Pos, r))
                        Heal(q, heal, p);
                BroadcastFx(FxKind.HeartPulse, p.Pos, new V2(p.Id, 0f), HfGreen, r, 0.5f, Sfx.StepThump);
            }
        }

        class HfDropRun { public int Owner, Target, Count; public float T; }
        readonly List<HfDropRun> heartDrops = new List<HfDropRun>();

        /// Blood squeezed out of the heart: `n` drops fly to the most hurt player near it (you too) and heal as they land;
        /// with nobody hurt they spatter and fade.
        void HfSqueeze(Player p, V2 at, int n)
        {
            Player best = null;
            float worst = 0.999f;
            foreach (var q in Players.Values)
            {
                if (q.Downed || q.MaxHp <= 0f || q.Pos.FartherThan(at, HfDropRange))
                    continue;
                float f = q.Hp / q.MaxHp;
                if (f < worst - 0.001f || f < worst + 0.001f && best != null && best.Id == p.Id && q.Id != p.Id)
                {
                    worst = f;
                    best = q;
                }
            }
            int target = best != null ? best.Id : -1;
            if (best != null)
                heartDrops.Add(new HfDropRun { Owner = p.Id, Target = target, Count = n, T = HfDropFlight });
            BroadcastFx(FxKind.HeartDrops, at, new V2(target, n), HfPink, p.Id, HfDropFlight + 0.15f, Sfx.None);
        }

        /// Host, every tick: drops in flight land on whoever they were flying to.
        void TickHeartDrops(float dt)
        {
            for (int i = heartDrops.Count - 1; i >= 0; i--)
            {
                var d = heartDrops[i];
                d.T -= dt;
                if (d.T > 0f)
                    continue;
                heartDrops.RemoveAt(i);
                Player from, to;
                if (!Players.TryGetValue(d.Owner, out from) || !Players.TryGetValue(d.Target, out to) || to.Downed)
                    continue;
                Heal(to, HfDropHeal * d.Count * HfHealMult(from), from);
            }
        }

        /// Put away or down: the heart hangs back at your side and stops racing.
        void ClearHeartFlail(Player p)
        {
            p.HfMode = HfRest;
            p.HfPhase = 0;
            p.HfT = 0f;
            p.HfHeld = 0;
            p.HfBpm = (byte)HfBpmMin;
            hfHost.Remove(p.Id);
        }

        // ---- Every other screen's

        /// Every tick on a client: each Heart Flail's rig, for the look. A teammate's is led by the host's heart. Your own runs on your own
        /// trigger, so it winds up the moment you press, and takes the host's word on who it caught, where a throw landed, and
        /// whatever they have disagreed on for a while.
        void TickHeartFlailLook(float dt)
        {
            foreach (var p in Players.Values)
            {
                if (p.Weapon.Id != WeaponId.HeartFlail || p.Downed)
                {
                    if (hfHost.Count > 0)
                        hfHost.Remove(p.Id);
                    continue;
                }
                var h = HfOf(p);
                var rig = h.Rig;
                bool mine = p.Id == MyId, fresh = p.HfT != h.SeenT || p.HfMode != h.SeenMode, turned = p.HfMode != h.SeenMode;
                h.Age = fresh ? 0f : h.Age + dt;
                h.SeenT = p.HfT;
                h.SeenMode = p.HfMode;
                if (mine)
                {
                    rig.Trigger(dt, p.FiringSeen && !p.ParryActive && !HfPutAway(p) && State != MatchState.GameOver);
                    bool same = rig.Mode == p.HfMode;
                    h.Apart = same ? 0f : h.Apart + dt;
                    if (!same && (turned && (p.HfMode == HfCaught || p.HfMode == HfRoot || p.HfMode == HfReel) || h.Apart > HfApartMost))
                    {
                        HfAdopt(p, rig);
                        h.Apart = 0f;
                    }
                }
                else if (fresh && (rig.Mode != p.HfMode || rig.Phase != p.HfPhase))
                    HfAdopt(p, rig);
                HfStepRig(p, h, dt, mine ? p.Pos : p.Disp);
                V2 to = p.HfPos + p.HfVel * Math.Min(h.Age, 0.1f);
                if (p.HfMode == HfRoot && rig.Mode == HfRoot)
                    rig.Lead(p.HfPos, p.HfZ, V2.Zero, 0.4f, 1f);
                else if (!mine && p.HfMode != HfRest)
                    rig.Lead(to, p.HfZ, p.HfVel, 0.25f, 0.2f);
                rig.Events.Clear();
            }
        }
        const float HfApartMost = 0.45f;

        static void HfAdopt(Player p, HeartFlailRig rig) => rig.Adopt(p.HfMode, p.HfPhase, p.HfT, p.HfSide, p.HfHeld);

        /// An ability has the weapon put away (the host's trigger chain in Game.cs never reaches HfTrigger then).
        internal bool HfPutAway(Player p) => p.SwallowT > 0f || p.WarpT > 0f || p.StunShots > 0 || Seated(p) || Riding(p) || TankOn(p) || RocketOn(p) || FoamOn(p) || ArmOn(p) || BoltOn(p)
            || RavagerOn(p) || CatOn(p) || PsOn(p) || ApOn(p) || FpOn(p) || RodentOn(p) || ColOn(p) || GlvOn(p) || ExcOn(p) || SacOn(p) || GolOn(p) || SpOn(p);

        // ---- Open Heart and Rupture (Alt, a tap)

        static bool HfOut(Player p) => HeartFlailRig.Out(p.HfMode);
        static bool HfCanRupture(Player p) => p.HfMode == HfRoot && p.HfT >= HfRuptureWait;
        bool HfCanThrow(Player p) => p.HfCd <= 0f && !HfOut(p);

        /// Your own game: Alt with the Heart Flail throws it, or bursts it where it lies (the host checks the rest). True when the key is theirs.
        bool LocalHeartThrow(Player me, bool pressed, V2 aimAt)
        {
            if (me.Weapon.Id != WeaponId.HeartFlail)
                return false;
            if (!pressed || me.Downed || me.StunT > 0f || !(HfCanThrow(me) || HfCanRupture(me)))
                return true;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.HeartThrow, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.HeartThrow);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
                if (HfCanThrow(me))
                    HfRigOf(me).Throw(HfThrowSpot(me, aimAt));
            }
            return true;
        }

        /// The spot a throw at `target` is for, within its range of the player.
        V2 HfThrowSpot(Player p, V2 target) => ClampToArena(p.Pos + (target - p.Pos).LimitLength(HfThrowRange), HfHeartR);

        /// From HostWeaponDash: Open Heart thrown at `target`, or the rooted heart burst.
        bool HostHeartDash(Player p, int kind, V2 target)
        {
            if (kind != WeaponAlt.HeartThrow)
                return false;
            if (p.Weapon.Id != WeaponId.HeartFlail || p.Downed || p.StunT > 0f || State == MatchState.GameOver)
                return true;
            var h = HfOf(p);
            if (HfCanRupture(p))
                HfRupture(p, h);
            else if (HfCanThrow(p) && h.Rig.Throw(HfThrowSpot(p, target)))
            {
                p.HfCd = HfThrowCd;
                p.Run.ShotsFired++;
                HfShow(p, h.Rig);
            }
            return true;
        }

        // --- Network: the player's Heart Flail fields (SyncPlayer) ---

        void SyncHeartFlail(NetSync s, Player p)
        {
            s.Byte(ref p.HfMode);
            s.Byte(ref p.HfPhase);
            s.Byte(ref p.HfBpm);
            s.Byte(ref p.HfBeats);
            s.Float(ref p.HfT);
            s.Float(ref p.HfCd);
            s.SByte(ref p.HfSide);
            s.Vec(ref p.HfPos);
            s.Float(ref p.HfZ);
            s.Vec(ref p.HfVel);
            s.Int(ref p.HfHeld);
        }

        float hfBotT;  // this bot's place in its clicks

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): how it swings (clicks for one or two, so the third is a Smash and a caught one is yanked in; held to
        /// spin in a crowd), and Open Heart beside a hurt teammate, else into a pack; then the Rupture once enemies crowd it and nobody needs its veins.
        static bool HeartFlailBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            var e = v.ShootAt;
            g.hfBotT += dt;
            if (e != null && !e.Def.IsBoss && me.HfMode != HfCaught && g.EnemiesNear(me.Pos, HfSpinR) >= (me.HfMode == HfSpin ? HfBotCrowd - 1 : HfBotCrowd))
                firing = true;  // (a spin needs no aim: held even while it turns)
            else if (!firing)
                g.hfBotT = HfBotClick;  // (its next click comes at once)
            else
            {
                if (g.hfBotT >= HfBotClick)
                    g.hfBotT = 0f;
                firing = g.hfBotT < 0.08f;
            }
            if (me.HfMode == HfRoot)
            {
                foreach (var q in g.Players.Values)
                    if (!q.Downed && q.Hp < q.MaxHp * 0.75f && !q.Pos.FartherThan(me.HfPos, HfVeinR))
                        return false;
                return g.Tap(g.EnemiesNear(me.HfPos, HfRuptureR) >= 2, 0.5f);
            }
            if (late || me.HfCd > 0f || HfOut(me))
                return false;
            Player hurt = null;
            foreach (var q in g.Players.Values)
                if (q.Id != me.Id && !q.Downed && q.Hp < q.MaxHp * 0.6f && !q.Pos.FartherThan(me.Pos, HfThrowRange) && (hurt == null || q.Hp / q.MaxHp < hurt.Hp / hurt.MaxHp))
                    hurt = q;
            if (hurt != null)
            {
                if (!g.Tap(true, 1f))
                    return false;
                aimAt = hurt.Pos;
                return true;
            }
            if (e == null || v.ShootD > HfThrowRange || !g.Tap(g.EnemiesNear(e.Pos, 100f) >= 3, 1f))
                return false;
            aimAt = e.Pos;
            return true;
        }
        const float HfBotClick = 0.45f;
        const int HfBotCrowd = 3;
    }
}
