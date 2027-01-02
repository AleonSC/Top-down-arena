using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Katana (Docs/KatanaCombo.md). Fire is one combo of seven steps: five quick slashes, Engetsu (a step into a full-moon
    /// spin), then the Momentum Burst: the blade stabbed into the ground, a shockwave that shoves and stuns what's round you, cuts
    /// small bullets and scatters caltrops that lie there hurting and slowing what steps on them. Raising the parry starts the
    /// combo over with no wait, so the choice is: cancel after the slashes and keep cutting one thing fast, or play it out for the
    /// crowd. Left alone for KatanaIdleReset it starts over too.
    ///
    /// The weapon-action key is the Hayate dash: a dash-cut along your aim, ready again almost at once (KatanaDashCd). It keeps your
    /// place in the combo and protects you from nothing.
    ///
    /// Your own game moves you (the dash as you press it; Engetsu's step and the Burst's plant when KatanaCount changes:
    /// LocalKatana); the host lands the cuts on time (pendingSwings and TickKatanaLater) and sends the look (FxKind.KatanaDash,
    /// KatanaSweep, KatanaBurst, KatanaCut; Game/KatanaLook.cs). Caltrops are bullets (Defs.Caltrop).
    public partial class Game
    {
        /// Its entry (NinjaWeapons, Ninja.cs): its numbers, its place in the lobby and its text.
        static WeaponDef KatanaDef() => new WeaponDef
        {
            Damage = 20f, FireInterval = 0.22f, Reach = 100f,
            Id = WeaponId.Katana, Kit = Kit.Ninja, Role = Role.Dps, Choice = 1, Melee = true,
            BotAlt = KatanaBotAlt,
            Name = "Katana",
            Desc = "Primary Fire: Five quick slashes, a full-moon spin, then a ground slam that stuns and scatters caltrops. Parry to start the quick slashes again.\n\nAlternative Fire: A cutting dash, ready again almost at once.",
            ExtraDesc = "+1: the full-moon spin and the dash strike once more (60%), two more caltrops and a wider Momentum Burst",
        };

        /// Its upgrade card (NinjaCards, Ninja.cs).
        static UpgradeDef KatanaCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Katana }, MaxStacks = 2, Name = "Honed Edge", Desc = "The Momentum Burst shoves 30% farther, and caltrops last 2 s longer",
            Apply = s => { s.BurstPushMult += 0.3f; s.CaltropBonusTime += 2f; } };

        // The Katana (Katana.cs; Docs/KatanaCombo.md): five quick slashes, Engetsu, the Momentum Burst; the Hayate dash on the weapon-action key.
        // Damage is x the weapon's.
        public static readonly float[] KatanaWaits = { 0.11f, 0.11f, 0.11f, 0.11f, 0.17f, 0.4f, 0.5f };  // each step holds the next one off this long
        public const float KatanaSlashArc = 90f, KatanaSlashMult = 0.5f, KatanaSlashTime = 0.08f, KatanaSlashAt = 0.035f, KatanaSlashShove = 3f;  // a quick slash: how long it takes, when it lands (its shove small, or nine a second would push them out of reach)
        public const float KatanaMoonStep = 30f, KatanaMoonStepTime = 0.12f, KatanaMoonReach = 130f, KatanaMoonMult = 1.4f, KatanaMoonTime = 0.2f, KatanaMoonAt = 0.16f, KatanaMoonShove = 40f;  // Engetsu: a step into a full-moon spin
        public const float KatanaBurstRadius = 150f, KatanaBurstPush = 120f, KatanaBurstMult = 1.2f, KatanaBurstStun = 0.6f, KatanaBurstAt = 0.18f, KatanaPlant = 0.3f;  // the Momentum Burst: when the blade goes in, how long you're planted
        public const int KatanaCaltropCount = 10, KatanaCaltropMax = 40;  // a Burst's (+2 a extra projectile), and the most you can have lying
        public const float KatanaToss = 0.25f, KatanaCaltropLife = 8f, KatanaCaltropMult = 0.2f, KatanaCaltropSlow = 0.5f;  // thrown 60-150 px out
        public const float KatanaDashLen = 120f, KatanaDashTime = 0.09f, KatanaDashWidth = 16f, KatanaDashMult = 0.5f, KatanaDashCd = 0.25f, KatanaDashKeep = 0.15f;  // the Hayate dash: its line's half width; a press this early is kept
        public const float KatanaIdleReset = 1f;    // the combo starts over after this long without a move
        public const float KatanaExtraMult = 0.6f;  // +1: Engetsu and the dash strike once more at this; also +2 caltrops and a 25% wider Burst
        public const float KatanaSlashHold = 0.012f, KatanaDashHold = 0.02f, KatanaMoonHold = 0.045f, KatanaHoldPer = 0.005f;  // your own hits' hit-pause: the picture holds this long; Engetsu's and the dash's this much more per extra enemy (up to 3 more)

        public static readonly Rgba KatanaRose = new Rgba(1f, 0.56f, 0.66f);   // the big moves: Engetsu, the Burst
        public static readonly Rgba KatanaSteel = new Rgba(0.745f, 0.87f, 1f);  // the quick slashes, the dash
        public const int KatanaSlashes = 5, KatanaMoon = 5, KatanaBurstStep = 6, KatanaSteps = 7, KatanaDashStep = 7;  // Player.KatanaStep: 0-4 a quick slash, 5 Engetsu, 6 the Burst, 7 the dash

        public static Rgba KatanaStepCol(int step) => step == KatanaMoon || step == KatanaBurstStep ? KatanaRose : KatanaSteel;

        class KatanaLater
        {
            public int Owner;
            public float T;
            public Action Run;
        }

        class Caltrop
        {
            public Bullet B;
            public int Owner;
            public bool Lying;
            public float T;
        }

        readonly List<KatanaLater> katanaLater = new List<KatanaLater>();
        readonly List<Caltrop> caltrops = new List<Caltrop>();  // (oldest first)

        // Local (your own screen): the moves you've followed, the dash's cooldown and a press kept for it, the Burst's plant.
        byte katanaSeen;
        float katanaDashLocalCd, katanaDashWant, katanaPlantT;
        public bool KatanaStriking => katanaPlantT > 0f;  // planted for the Momentum Burst: you can't move or swing

        void Later(Player p, float t, Action run) => katanaLater.Add(new KatanaLater { Owner = p.Id, T = t, Run = run });

        // --- The combo (host) -------------------------------------------------------------------------------------------

        /// The next step of the combo.
        void FireKatana(Player p, float aim, float dmg, int extra)
        {
            int step = p.KatanaNext % KatanaSteps;
            p.KatanaNext = (byte)((step + 1) % KatanaSteps);
            KatanaMoved(p, step);
            p.FireCd = KatanaWaits[step] / FireRate(p);
            float w = p.Weapon.Damage * dmg;
            var col = KatanaStepCol(step);
            if (step < KatanaSlashes)  // a quick slash, each back the other way
            {
                float reach = MeleeReach(p, p.Weapon.Reach), arc = KatanaSlashArc * MathX.Pi / 180f;
                KatanaSweepFx(p, p.Pos, aim, (step & 1) == 0 ? arc : -arc, reach, KatanaSlashTime, col);
                KatanaArc(p, null, aim, KatanaSlashArc, reach, w * KatanaSlashMult, KatanaSlashAt, step, KatanaSlashShove, (step & 1) == 0 ? Sfx.KatanaSwipe1 : Sfx.KatanaSwipe2);
            }
            else if (step == KatanaMoon)  // Engetsu: a step into a full-moon spin
            {
                float reach = MeleeReach(p, KatanaMoonReach);
                V2 to = ClampToArena(p.Pos + V2.FromAngle(aim) * MeleeReach(p, KatanaMoonStep), p.Def.BodyR);
                Later(p, 0.04f, () => KatanaSweepFx(p, to, aim, MathX.Tau, reach, KatanaMoonTime, col));
                for (int k = 0; k <= extra; k++)
                    KatanaArc(p, to, aim, 360f, reach, w * KatanaMoonMult * (k == 0 ? 1f : KatanaExtraMult), KatanaMoonAt + 0.05f * k, step, KatanaMoonShove, k == 0 ? Sfx.KatanaStrikeCut : Sfx.None);
            }
            else  // the Momentum Burst: the blade goes over your head and into the ground
            {
                BroadcastSound(Sfx.KatanaWindup);
                Later(p, KatanaBurstAt, () => MomentumBurst(p, w, extra));
            }
        }

        /// A move begins: every screen sees which (its pose) and your own game follows it.
        static void KatanaMoved(Player p, int step)
        {
            p.KatanaStep = (byte)step;
            p.KatanaCount++;
            p.KatanaIdle = 0f;
        }

        /// A slash or spin (`at` null: round where you stand when it lands).
        void KatanaArc(Player p, V2? at, float aim, float arcDeg, float reach, float dmg, float delay, int step, float shove, Sfx sound)
        {
            var s = NewSwing(p, aim, reach, arcDeg, dmg);
            s.Reach = reach;
            if (at.HasValue)
            {
                s.FromSet = true;
                s.From = at.Value;
            }
            s.NoFx = true;  // (the look is the step's own effect: KatanaLook.cs)
            s.KatanaMove = (byte)(2 + step);
            s.Knock = shove;
            s.Delay = delay;
            s.Sound = sound;
            s.Silent = sound == Sfx.None;
            QueueSwing(s);
        }

        /// A sweep's crescent: Pos where it's centred, Pos2 its start angle and signed arc, Radius the owner * 1000 + its reach.
        void KatanaSweepFx(Player p, V2 at, float aim, float arc, float reach, float time, Rgba col)
        {
            float a0 = arc >= MathX.Tau - 0.01f ? aim : aim - arc / 2f;
            BroadcastFx(FxKind.KatanaSweep, at, new V2(a0, arc), col, p.Id * 1000 + reach, time, Sfx.None);
        }

        /// A cut landed (LandSwing): every enemy hit gets its cut drawn (and splits if it died), and the hit cue holds your picture a moment.
        void KatanaLanded(Player p, Swing s, List<Enemy> hits)
        {
            if (hits.Count == 0)
                return;
            int step = s.KatanaMove == 1 ? KatanaDashStep : s.KatanaMove - 2;
            V2 o = s.FromSet ? s.From : p.Pos;
            foreach (var e in hits)
            {
                bool dead = e.Hp <= 0f;
                V2 dir = s.HalfWidth > 0f ? V2.FromAngle(s.Aim) : (e.Pos - o).Normalized().Orthogonal();
                if (dir.IsZero)
                    dir = V2.FromAngle(s.Aim);
                KatanaCutFx(e, dir, dead, step < KatanaSlashes ? 0.7f : 1f);
            }
            if (!s.Silent)
                KatanaHitCue(p, step, hits.Count);
        }

        /// The look of one enemy cut: a line across it and, if it died, its two halves sliding apart in its own colour and shape.
        /// Pos2 is the cut's direction times the enemy's number of sides.
        void KatanaCutFx(Enemy e, V2 dir, bool dead, float size)
        {
            BroadcastFx(FxKind.KatanaCut, e.Pos, dir * Math.Max(1, e.Def.Sides), e.Def.Color.WithAlpha(dead ? 1f : 0.5f), e.Radius * (dead ? 1f : size), dead ? 0.9f : 0.3f, Sfx.None);
        }

        /// Host: a cut landed. Sent as an effect that draws nothing: it carries the cut's sound, and the striker's own game holds
        /// the picture a moment (Game/Juice.cs; Pos2.Y the step, Radius how many it hit). A chime after it rings the step's place in
        /// the combo, up a pentatonic line (KatanaChain1-5): the top note is the last quick slash, the moment to parry.
        void KatanaHitCue(Player p, int step, int hits)
        {
            BroadcastFx(FxKind.KatanaHitCue, p.Pos, new V2(p.Id, step), KatanaRose, hits, 0.2f, Sfx.KatanaHit);
            if (step != KatanaDashStep)
                BroadcastSound(KatanaChainSfx[Math.Min(step, KatanaChainSfx.Length - 1)]);
        }

        static readonly Sfx[] KatanaChainSfx = { Sfx.KatanaChain1, Sfx.KatanaChain2, Sfx.KatanaChain3, Sfx.KatanaChain4, Sfx.KatanaChain5 };

        // --- The Momentum Burst and its caltrops ----------------------------------------------------------------------------

        /// The Momentum Burst: shoves everything round you away and stuns it, cuts the small bullets in the ring and scatters caltrops.
        void MomentumBurst(Player p, float w, int extra)
        {
            if (p.Downed)
                return;
            float r = MeleeReach(p, KatanaBurstRadius) * (1f + 0.25f * extra);
            int hit = 0;
            var snap3 = SnapFoes(p.Id);
            foreach (var e in snap3)
            {
                if (IsSpawning(e) || e.Hp <= 0f)
                    continue;
                V2 d = e.Pos - p.Pos;
                float dist = d.Length;
                if (dist > r + e.Radius)
                    continue;
                V2 away = dist > 1f ? d / dist : V2.FromAngle(p.Aim);
                PushFoe(e, away * KatanaBurstPush * p.Stats.BurstPushMult);  // (Honed Edge: farther)
                float dmg = w * KatanaBurstMult * NinjaHitMult(p.Id, Defs.KnightSlash, e);
                HurtEnemy(e, dmg, p.Id);
                Daze(e);  // Daze.cs
                StunFor(e, KatanaBurstStun);  // (a boss: about a third as long)
                ModHit(e, p.Id, dmg, Defs.KnightSlash, away);
                KatanaCutFx(e, away.Orthogonal(), e.Hp <= 0f, 1f);
                hit++;
            }
            Free(snap3);
            CutBulletsInCircle(p.Pos, r);  // the small bullets in the ring
            BroadcastFx(FxKind.KatanaBurst, p.Pos, new V2(p.Id, p.Aim), KatanaRose, r, 0.9f, Sfx.KatanaBurstSfx);
            if (hit > 0)
                KatanaHitCue(p, KatanaBurstStep, hit);
            ThrowCaltrops(p, w, extra);
        }

        /// Caltrops thrown out round you to lie on the ground; past KatanaCaltropMax the oldest break.
        void ThrowCaltrops(Player p, float w, int extra)
        {
            int n = KatanaCaltropCount + 2 * extra;
            for (int i = 0; i < n; i++)
            {
                float a = MathX.Tau * i / n + Rand(-0.15f, 0.15f), r = Rand(60f, 150f);
                V2 land = ClampToArena(p.Pos + V2.FromAngle(a) * r, 6f);
                var b = SpawnBullet(Defs.Caltrop, p.Pos, (land - p.Pos) / KatanaToss, 0f, KatanaToss + KatanaCaltropLife + p.Stats.CaltropBonusTime, w * KatanaCaltropMult, p.Id);  // (Honed Edge: longer)
                b.Tossed = true;
                b.SlowAmt = KatanaCaltropSlow;
                b.Pulled = true;  // (it stops where it lands: its course is sent to every game)
                caltrops.Add(new Caltrop { Owner = p.Id, B = b });
            }
            BroadcastSound(Sfx.KatanaCaltrops);
            int over = -KatanaCaltropMax;
            foreach (var c in caltrops)
                if (c.Owner == p.Id && c.B.Life > 0f)
                    over++;
            foreach (var c in caltrops)
                if (over > 0 && c.Owner == p.Id && c.B.Life > 0f)
                {
                    c.B.Life = 0f;
                    over--;
                }
        }

        /// Host, every tick: the steps' timed effects and the Burst, and the caltrops landing.
        void TickKatanaLater(float dt)
        {
            for (int i = 0; i < katanaLater.Count; i++)
            {
                var l = katanaLater[i];
                if ((l.T -= dt) > 0f)
                    continue;
                katanaLater.RemoveAt(i--);
                Player p;
                if (Players.TryGetValue(l.Owner, out p) && !p.Downed)
                    l.Run();
            }
            for (int i = caltrops.Count - 1; i >= 0; i--)
            {
                var c = caltrops[i];
                if (!Bullets.ContainsKey(c.B.Id))
                {
                    caltrops.RemoveAt(i);
                    continue;
                }
                if (!c.Lying && (c.T += dt) >= KatanaToss)
                {
                    c.Lying = true;  // it lies still and hurts what steps on it
                    c.B.Vel = V2.Zero;
                    c.B.Tossed = false;
                }
            }
        }

        // --- The dash (host) ------------------------------------------------------------------------------------------------

        /// The Hayate dash: a cut along the line you dash.
        void HostKatanaDash(Player p, V2 target)
        {
            if (p.Weapon.Id != WeaponId.Katana || p.Downed || p.StunT > 0f || p.KatanaDashCd > 0f || State == MatchState.GameOver)
                return;
            p.KatanaDashCd = KatanaDashCd - 0.05f;  // (a little slack for the trip from a guest's game, which keeps the real cooldown)
            KatanaMoved(p, KatanaDashStep);
            p.FireCd = Math.Max(p.FireCd, KatanaDashTime + 0.02f);  // (no slash while it carries you; the combo keeps its place)
            float ang = (target - p.Pos).IsZero ? p.Aim : (target - p.Pos).Angle, dmg = p.Weapon.Damage * p.Stats.DmgMult * KatanaDashMult;
            V2 from = p.Pos, to = ClampToArena(from + V2.FromAngle(ang) * MeleeReach(p, KatanaDashLen), p.Def.BodyR);
            BroadcastFx(FxKind.KatanaDash, from, to, KatanaSteel, p.Id, 0.42f, Sfx.None);
            string was = CreditTo("weapon");
            for (int k = 0, extra = ExtraShots(p); k <= extra; k++)
                KatanaLine(p, from, to, dmg * (k == 0 ? 1f : KatanaExtraMult), KatanaDashTime * 0.5f + 0.05f * k, k > 0);
            dmgSrc = was;
        }

        /// The dash's cut: a box from where it began, landing `delay` from now.
        void KatanaLine(Player p, V2 from, V2 to, float dmg, float delay, bool silent)
        {
            V2 d = to - from;
            var s = NewSwing(p, d.IsZero ? p.Aim : d.Angle, 0f, 20f, dmg);
            s.Reach = Math.Max(20f, d.Length);
            s.HalfWidth = KatanaDashWidth;
            s.FromSet = true;
            s.From = from;
            s.Heavy = true;
            s.NoFx = true;
            s.KatanaMove = 1;
            s.Knock = KatanaSlashShove;
            s.Delay = delay;
            s.Silent = silent;
            s.Sound = silent ? Sfx.None : Sfx.KatanaLunge;
            QueueSwing(s);
        }

        /// Every tick, for every player: the dash's cooldown, and the combo starting over after a while.
        void TickKatana(Player p, float dt)
        {
            p.KatanaDashCd = Math.Max(0f, p.KatanaDashCd - dt);
            p.KatanaIdle = Math.Min(p.KatanaIdle + dt, 10f);
            if (p.KatanaIdle > KatanaIdleReset)
                p.KatanaNext = 0;
        }

        /// The Katana and Bo Staff fire on their own timing: a press during a step is remembered and starts the next step the
        /// moment this one allows it.
        void TickKatanaFire(Player p)
        {
            bool pressed = p.Firing && !p.WasFiring;
            p.WasFiring = p.Firing;
            if (pressed)
                p.TapQueued = true;
            if (p.ParryActive || State == MatchState.GameOver)
            {
                p.TapQueued = false;
                return;
            }
            if ((p.Firing || p.TapQueued) && p.FireCd <= 0f)
            {
                p.TapQueued = false;
                p.FireCd = p.Weapon.FireInterval / FireRate(p);  // (the step sets its own, in FireNinjaWeapon)
                FirePlayer(p);
            }
        }

        /// Raising the parry is an animation cancel for weapons that attack in a fixed order: the wait for the next step is
        /// cleared and an attack that hasn't landed yet never does. Builds you have earned (the Rapier's Tempo) are left alone.
        /// The Katana's quick slashes start again (the way to keep cutting fast). Called on the host.
        void ResetAttackChains(Player p)
        {
            if (p.Weapon.Id == WeaponId.BoStaff)
            {
                ResetBoChain(p);  // both stances back to their first step (BoStaff.cs)
                return;
            }
            if (p.Weapon.Id == WeaponId.FumaShuriken)
            {
                FumaParry(p);  // a star in flight caught into orbit, or Reversal (FumaShuriken.cs)
                return;
            }
            if (p.Weapon.Id == WeaponId.Kusarigama)
            {
                DropKusariMove(p);  // back to the Cut (Kusarigama.cs)
                p.FireCd = 0f;
                return;
            }
            if (p.Weapon.Id == WeaponId.Greatsword)
            {
                ResetGreatChain(p);  // Greatsword.cs
                return;
            }
            if (p.Weapon.Id == WeaponId.TwinBlades)
            {
                ResetTwinChain(p);  // TwinBlades.cs
                return;
            }
            if (p.Weapon.Id == WeaponId.Lightbringer)
            {
                ResetLightChain(p);  // Lightbringer.cs
                return;
            }
            if (p.Weapon.Id == WeaponId.Censer)
            {
                ResetCenserChain(p);  // Censer.cs
                return;
            }
            if (p.Weapon.Id == WeaponId.Quarterstaff)
            {
                ResetStaffChain(p);  // Quarterstaff.cs
                return;
            }
            if (p.Weapon.Id == WeaponId.BoneGuard)
            {
                ResetBoneCombo(p);  // BoneGuard.cs
                return;
            }
            if (p.Weapon.Id == WeaponId.Lance)
            {
                ResetLanceChain(p);  // Lance.cs
                return;
            }
            if (p.Weapon.Id == WeaponId.Warhammer)
            {
                ResetHammerChain(p);  // Warhammer.cs
                return;
            }
            if (p.Weapon.Id == WeaponId.Halberd)
            {
                ResetHalberdChain(p);  // Halberd.cs
                return;
            }
            if (p.Weapon.Id == WeaponId.WindClash)
            {
                ResetWindChain(p);  // WindClash.cs
                return;
            }
            if (p.Weapon.Id == WeaponId.Rapier)
            {
                ResetRapierChain(p);  // Rapier.cs
                return;
            }
            if (p.Weapon.Id == WeaponId.BulwarkBarrier)
            {
                ResetBulwarkChain(p);  // BulwarkBarrier.cs
                return;
            }
            if (p.Weapon.Id == WeaponId.BloodBlast)
            {
                StopBlastStep(p);  // a step that hasn't landed is taken back (BloodBlast.cs)
                return;
            }
            if (p.Weapon.Id == WeaponId.BloodLash)
            {
                ResetLashChain(p);  // BloodLash.cs
                return;
            }
            if (p.Weapon.Id == WeaponId.ArcKnuckles)
            {
                ResetKnuckleChain(p);  // ArcKnuckles.cs
                return;
            }
            if (p.Weapon.Id == WeaponId.Nunchaku)
            {
                ResetNunChain(p);  // Nunchaku.cs
                return;
            }
            if (p.Weapon.Id == WeaponId.TwinTessen)
            {
                ResetTessenChain(p);  // TwinTessen.cs
                return;
            }
            if (p.Weapon.Id == WeaponId.Vowguard)
            {
                ResetVgChain(p);  // both chains back to their first step (Vowguard.cs)
                return;
            }
            if (p.Weapon.Id == WeaponId.Nodachi)
            {
                ResetNodChain(p);  // both stances back to their first step (Nodachi.cs)
                return;
            }
            if (p.Weapon.Id == WeaponId.RadiantOrb)
            {
                ResetOrbSwing(p);  // RadiantOrb.cs: a swing not landed yet is dropped, the ball flies on
                return;
            }
            if (p.Weapon.Id == WeaponId.SanguineOrb)
            {
                ResetVolleySwing(p);  // SanguineOrb.cs: a swing not landed yet is dropped, the ball flies on
                return;
            }
            if (p.Weapon.Id == WeaponId.LeechTendrils)
            {
                DropThresh(p);  // LeechTendrils.cs: whoever it's swinging falls
                return;
            }
            if (p.Weapon.Id == WeaponId.GoreMortar)
            {
                ResetGoreMortar(p);  // GoreMortar.cs: the shell he's loading is dropped, the chain keeps its place
                return;
            }
            if (p.Weapon.Id == WeaponId.SpiritFan)
            {
                ResetFanSwing(p);  // SpiritFan.cs: a swing not landed yet is dropped, the chain keeps its place
                return;
            }
            if (p.Weapon.Id == WeaponId.AcupunctureNeedles)
            {
                ResetPincushion(p);  // AcupunctureNeedles.cs: a move not landed yet is dropped, the chain keeps its place
                return;
            }
            if (p.Weapon.Id == WeaponId.TransfusionDarts)
            {
                ResetThirstyDarts(p);  // TransfusionDarts.cs: the same, and the darts stay in
                return;
            }
            if (p.Weapon.Id == WeaponId.WispLantern)
            {
                ResetWispStep(p);  // WispLantern.cs: a step whose wisps haven't gone is dropped
                return;
            }
            if (p.Weapon.Id == WeaponId.StormHammer)
            {
                ResetHammerThrows(p);  // StormHammer.cs
                return;
            }
            if (p.Weapon.Id == WeaponId.EmbolusSpears)
            {
                ResetEmbolus(p);  // EmbolusSpears.cs: what hasn't left the hands, and the wheel
                return;
            }
            if (p.Weapon.Id == WeaponId.FrostLance)
            {
                ResetFrostChain(p);  // FrostLance.cs: the step breaks, the chain keeps its place
                return;
            }
            if (p.Weapon.Id != WeaponId.Katana)
                return;
            p.FireCd = 0f;
            p.TapQueued = false;
            p.KatanaNext = 0;  // the quick slashes again
            katanaLater.RemoveAll(l => l.Owner == p.Id);  // a Burst or an Engetsu still winding up never lands
            pendingSwings.RemoveAll(s => s.Owner == p.Id && s.KatanaMove == 2 + KatanaMoon);
        }

        // --- Your own screen ---------------------------------------------------------------------------------------------

        /// Your own game, every tick: the dash on the weapon-action key (a press a moment early is kept), Engetsu's step and the
        /// Burst's plant. Returns true while the Katana is out (nothing else uses the key then).
        bool LocalKatana(Player me, V2 aimAt, bool pressed, float dt)
        {
            katanaDashLocalCd = Math.Max(0f, katanaDashLocalCd - dt);
            katanaDashWant = pressed ? KatanaDashKeep : Math.Max(0f, katanaDashWant - dt);
            katanaPlantT = Math.Max(0f, katanaPlantT - dt);
            bool katana = me.Weapon.Id == WeaponId.Katana, able = katana && !me.Downed && me.StunT <= 0f;
            if (me.KatanaCount != katanaSeen)
            {
                katanaSeen = me.KatanaCount;  // (picking the Katana up never replays an old count)
                if (able && me.KatanaStep == KatanaBurstStep)
                {
                    katanaPlantT = KatanaPlant;  // the Burst: planted a moment
                    DashT = 0f;
                }
                else if (able && me.KatanaStep == KatanaMoon && DashT <= 0f)
                    KatanaCarry(me, V2.FromAngle(me.Aim), KatanaMoonStep, KatanaMoonStepTime);
            }
            if (!able)
            {
                katanaPlantT = katanaDashWant = 0f;
                return katana;
            }
            if (katanaDashWant > 0f && katanaDashLocalCd <= 0f && DashT <= 0f && katanaPlantT <= 0f && !me.Parrying)
            {
                katanaDashWant = 0f;
                katanaDashLocalCd = KatanaDashCd;
                V2 dir = V2.FromAngle(me.Aim), far = me.Pos + dir * 1000f;  // (far off, so a guest's lag barely turns it)
                KatanaCarry(me, dir, KatanaDashLen, KatanaDashTime);
                if (IsHost)
                    HostWeaponDash(MyId, WeaponAlt.KatanaDash, far);
                else
                {
                    var w = Proto.Begin(Msg.WeaponDash);
                    w.Write(WeaponAlt.KatanaDash);
                    w.Write(far);
                    session.SendToHost(Proto.End(w));
                }
            }
            return true;
        }

        void KatanaCarry(Player me, V2 dir, float len, float time)
        {
            len = MeleeReach(me, len);
            DashDir = dir;
            dashSpeed = len / time;
            DashT = ClampToArena(me.Pos + dir * len, me.Def.BodyR).DistanceTo(me.Pos) / dashSpeed;
        }

        // --- Network: the player's Katana fields (SyncPlayer) ---

        void SyncKatana(NetSync s, Player p)
        {
            s.Byte(ref p.KatanaNext);   // where the combo is
            s.Byte(ref p.KatanaStep);   // the last move, and a count of them
            s.Byte(ref p.KatanaCount);
        }
    }
}
