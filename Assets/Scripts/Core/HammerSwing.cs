using System;

namespace Arena
{
    /// The Warhammer's Swing stance (the Tank Knight; the mockup "Warhammer Swing Stance"). Player.HamStance 0 is the Slam stance
    /// (hold to charge, let go to slam: Knight.cs) and 1 the Swing stance:
    ///   - Alt (the weapon-action key, Msg.WeaponDash WeaponAlt.HamStance) flips the hammer to the other stance (HamSwitchCd
    ///     between flips). A charge or a step still winding up is dropped, and the chain starts over.
    ///   - Fire in the Swing stance is a three-step chain in Player.Combo (the step in the low 3 bits, a count above them, as the
    ///     Halberd): 1 Hook and 2 Backhand sweep HammerSwingMotion's 183-degree arc round your front one way and back (HamSweepMult
    ///     of the weapon's damage, batting what they hit HamSweepKnock px along the swing); 3 Millstone is a full turn round you
    ///     at HammerSwingMotion.MillK of the reach (HamMillMult, shoving HamMillKnock px straight out). Each enemy is hit once a
    ///     step; every slice cuts small shots in its arc (the usual melee cut). No stun: the Slam stance keeps that.
    ///   - A click during a step is kept for the next (TickKatanaFire); held Fire chains on. HamNext of a step must play before the
    ///     next starts, HamChainWindow after a step without one the chain starts over. Raising the parry starts it over and takes
    ///     back a slice still winding up (ResetHammerChain).
    ///   - Extra projectiles: +HamExtraReach reach and +10% damage a stack on every step (the Slam stance's are aftershocks).
    ///   - Each step is one effect (FxKind.HammerSwing), each flip FxKind.HammerStance and each landed slice FxKind.HammerSwingHit
    ///     (its sound, sparks, and your own hit-pause): Game/HammerSwingLook.cs draws them.
    public partial class Game
    {
        public const float HamSwitchTime = 0.3f, HamChainWindow = 1.2f, HamReachK = 0.96f, HamExtraReach = 20f;
        public const float HamSweepMult = 0.3f, HamMillMult = 0.5f, HamSweepKnock = 40f, HamMillKnock = 70f;
        public static readonly float[] HamNext = { 0.42f, 0.42f, 0.62f };  // s of each step before the next press counts (at the base fire rate)
        const int HamSweepSlices = 8, HamMillSlices = 12;
        public static readonly Rgba HamBrass = new Rgba(0.85f, 0.7f, 0.35f), HamSpark = new Rgba(1f, 0.86f, 0.55f);

        float hamSwitchLocalCd;  // your own game: until the key flips again (the host checks its own)

        /// True with the Warhammer out in the Swing stance.
        public static bool HamSwinging(Player p) => p.Weapon != null && p.Weapon.Id == WeaponId.Warhammer && p.HamStance == 1;

        /// The reach of a Swing stance sweep for `p` (Reach upgrades and extra projectiles lengthen it).
        public static float HamReach(Player p, int extra) => MeleeReach(p, p.Weapon.Reach * HamReachK + HamExtraReach * extra);

        /// The Swing stance step the next press plays (1-3).
        public static int HamNextStep(Player p)
        {
            int last = TwinBladesMotion.StepOf(p.Combo);
            return last >= 1 && last < HammerSwingMotion.Steps && p.ComboT > 0f ? last + 1 : 1;
        }

        /// The step the next press plays as the screens see it (Combo is replicated, its clock isn't): the look's reach hint.
        public static int HamNextStepShown(Player p)
        {
            int last = TwinBladesMotion.StepOf(p.Combo);
            return last >= 1 && last < HammerSwingMotion.Steps ? last + 1 : 1;
        }

        /// Host: one press of Fire with the Warhammer in the Swing stance (from FireKnightWeapon): the chain's next step.
        void FireHammerSwing(Player p, float aim, float dmg, int extra)
        {
            int step = HamNextStep(p);
            int count = ((p.Combo >> 3) + 1) & 31;
            p.Combo = (count << 3) | step;
            p.ComboT = HammerSwingMotion.StepTotal(step) + HamChainWindow;
            p.FireCd = HamNext[step - 1] / FireRate(p);
            float reach = HamReach(p, extra), hit = p.Weapon.Damage * dmg * (step == 3 ? HamMillMult : HamSweepMult) * (1f + 0.1f * extra);
            int group = ++sweepCount;
            bool mill = step == 3;
            int n = mill ? HamMillSlices : HamSweepSlices;
            float span = mill ? MathX.Tau : 2f * HammerSwingMotion.StrikeTo, arc = span / n * (180f / MathX.Pi) + (mill ? 8f : 6f);
            float dir = step == 2 ? -1f : 1f, a0 = mill ? -HammerSwingMotion.StrikeFrom - 0.1f : -dir * HammerSwingMotion.StrikeTo;
            for (int i = 0; i < n; i++)
            {
                // Each slice lands when the head's path reaches its bearing; each enemy is hit once a step.
                float rel = a0 + dir * span * (i + 0.5f) / n;
                var s = NewSwing(p, aim + rel, mill ? reach * HammerSwingMotion.MillK : reach, arc, hit);
                s.Sweep = group;
                s.Delay = HammerSwingMotion.CrossTime(step, rel);
                s.Knock = mill ? HamMillKnock : HamSweepKnock;
                s.HamAcross = aim + rel + dir * MathX.Pi / 2f;  // a sweep bats what it hits along its swing
                s.Heavy = true;
                s.Silent = i > 0;
                s.NoFx = true;  // the step's own effect draws it all
                s.Ham = (byte)step;
                QueueSwing(s);
            }
            // The whole step, drawn from its age: Radius carries who and which step, Pos2 the reach along the aim.
            BroadcastFx(FxKind.HammerSwing, p.Pos, p.Pos + V2.FromAngle(aim) * reach, HamBrass, p.Id * 10 + step,
                HammerSwingMotion.StepTotal(step), mill ? Sfx.HammerMill : Sfx.HammerSwing);
        }

        /// Host, from LandSwing: which way a Swing stance hit pushes what it hit. The sweeps bat it along the swing (a little
        /// outward); the Millstone shoves it straight out.
        static V2 HamKnockDir(Swing s, V2 away, V2 dir)
        {
            if (s.Ham == 3)
                return away.IsZero ? dir : away;
            return (V2.FromAngle(s.HamAcross) * 0.8f + (away.IsZero ? dir : away) * 0.35f).Normalized();
        }

        /// Host: a Swing stance slice hit `hits` enemies, the first at `at`: its sound, the sparks, and your own hit-pause and shake.
        void HamHitCue(Player p, int step, int hits, V2 at)
        {
            BroadcastFx(FxKind.HammerSwingHit, at, new V2(p.Id, step), HamSpark, hits, 0.3f, step == 3 ? Sfx.KnuckleImpactHeavy : Sfx.KnuckleImpact);
        }

        /// Raising the parry starts the chain over at the Hook, and a slice still winding up never lands.
        void ResetHammerChain(Player p)
        {
            p.Combo &= ~7;
            p.ComboT = 0f;
            p.FireCd = 0f;
            p.TapQueued = false;
            pendingSwings.RemoveAll(s => s.Owner == p.Id && s.Ham > 0 && s.Delay > 0f);
        }

        /// Host, every tick for every player: the flip's cooldown, and the stance put back when the Warhammer is put away.
        void TickHammerStance(Player p, float dt)
        {
            p.HamSwitchCd = Math.Max(0f, p.HamSwitchCd - dt);
            if (p.HamStance != 0 && (p.Weapon == null || p.Weapon.Id != WeaponId.Warhammer))
                p.HamStance = 0;
        }

        /// Host: the weapon-action key with the Warhammer: flip to the other stance.
        void HostHammerStance(Player p)
        {
            if (p.Weapon.Id != WeaponId.Warhammer || p.Downed || p.StunT > 0f || p.HamSwitchCd > 0f)
                return;
            p.HamStance = (byte)(p.HamStance ^ 1);
            p.HamSwitchCd = HamSwitchTime - 0.05f;  // (a little slack for the trip from a guest's game, which keeps the real cooldown)
            p.BowRelease = 0f;  // a charge being let go as you flip is dropped
            ResetHammerChain(p);
            p.FireCd = HamSwitchTime;  // the flip takes its moment before the first swing or charge
            BroadcastFx(FxKind.HammerStance, p.Pos, new V2(p.Id, p.HamStance), HamBrass, 40f, HamSwitchTime + 0.15f, Sfx.Clang);
        }

        /// Your own game, every tick: the stance flip on the weapon-action key. Returns true while the Warhammer is out
        /// (nothing else uses the key then).
        bool LocalHammerStance(Player me, V2 aimAt, bool pressed, float dt)
        {
            hamSwitchLocalCd = Math.Max(0f, hamSwitchLocalCd - dt);
            if (me.Weapon.Id != WeaponId.Warhammer)
                return false;
            if (!pressed || hamSwitchLocalCd > 0f || me.Downed || me.StunT > 0f)
                return true;
            hamSwitchLocalCd = HamSwitchTime;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.HamStance, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.HamStance);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): the Swing stance when a crowd is on the bot, the Slam stance when it thins out.
        static bool WarhammerBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            bool swing = v.Me.HamStance == 1;
            bool want = swing ? v.Near <= 1 : v.Near >= 3;
            return g.Tap(want && !late, 1.5f);
        }

        /// The reach the bots and tests use for the Warhammer: the slam's centre, or the sweep's reach in the Swing stance.
        static float WarhammerRange(Game g, Player p, WeaponDef w, int extra) =>
            p.HamStance == 1 ? HamReach(p, extra) : HammerCentre(MeleeReach(p, w.Reach + w.Grow * extra));

        // --- Network: the player's Warhammer stance (SyncPlayer) ---

        void SyncHammerSwing(NetSync s, Player p)
        {
            s.Byte(ref p.HamStance);
        }
    }
}
