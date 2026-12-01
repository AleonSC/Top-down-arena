using System;

namespace Arena
{
    /// The Tank Knight's Halberd (mockup Docs/Mockups/halberd-rework.html: Combo A and Alt 1).
    ///   Fire: Reaper's Wheel, four steps sharing Player.Combo (step in the low 3 bits, a count above them, as the Bulwark Barrier):
    ///     1 Sweep (an 18° blade swept across 80°, HalberdSteps steps, each enemy hit once), 2 Return Sweep (the same back, HbMult[1]),
    ///     3 Overhead Chop (a box HbChopHalfW either side of the aim out to HalberdMotion.ChopK of the reach; stuns HbChopStun),
    ///     4 Reaping Wheel (a full turn round you at HalberdMotion.WheelK of the reach, HbWheelSteps steps, shoves HbWheelKnock).
    ///     Every step cuts small shots in its arc (the usual melee cut). The next press counts once HbNext of a step has played;
    ///     HbChainWindow after a step without one, the chain starts over (TwinBlades.cs runs Combo's clock). Raising the parry
    ///     starts it over and takes back a step still winding up (ResetHalberdChain).
    ///     Each step's hits are timed from its motion (HalberdMotion.StepAt / StepCross), so the blade is where the hit says it is.
    ///   Alt (hold the weapon-action key; Msg.WeaponDash WeaponAlt.RendOn / WeaponAlt.RendOff): Ground Rend. You drag the blade
    ///     along the floor (Player.HbRend: RendSlow speed, no swings); its edge, RendK of the reach out along your aim, leaves a
    ///     crack behind it (Player.HbCrack, a point every RendSeg px, up to RendMaxLen long). Let go (or RendMaxHold runs out, or
    ///     the crack is full, or you're stunned or raise the parry) and the crack erupts RendDelay later, rippling from its start
    ///     to its end (RendRipple a segment): each segment is a box RendHalfW either side, RendMult of the weapon's damage, a
    ///     RendStun stun and a small shove; each enemy is hit once a rend. A tap with no crack yet rends a straight RendTapLen
    ///     line out along your aim. At most once every RendCd (from the eruption; faster with fire rate).
    ///   Extra projectiles: +30 px reach (the weapon's Grow) and +10% damage on every step and the rend. Long Haft (Rare card):
    ///     15% more reach on the chain and a wider sweep on steps 1 and 2.
    ///   The look (Game/HalberdLook.cs) draws each step from its FxKind.HalberdStep, the dragged blade and its crack from the
    ///   replicated HbRend (each screen traces the crack from the blade it draws), and each erupting segment from its FxKind.HalberdRend.
    public partial class Game
    {
        public const float HbChainWindow = 0.9f;
        public static readonly float[] HbNext = { 0.36f, 0.34f, 0.42f, 0.6f };      // s of each step before the next press counts (at the base fire rate)
        public static readonly float[] HbMult = { 1f, 0.8f, 44f / 30f, 28f / 30f };  // each step against the weapon's Damage (30, 24, 44, 28)
        public const float HbChopHalfW = 20f, HbChopStun = 0.6f;
        public const int HbWheelSteps = 8;
        public const float HbWheelKnock = 60f;

        public static readonly Rgba HbGlow = new Rgba(0.56f, 0.94f, 0.78f), HbSpark = new Rgba(1f, 0.67f, 0.36f);
        public const float RendSlow = 0.7f, RendK = 0.92f, RendSeg = 18f, RendMaxLen = 560f, RendMaxHold = 3.5f, RendTapLen = 140f;
        public const float RendDelay = 0.5f, RendRipple = 0.012f, RendMult = 40f / 30f, RendStun = 0.5f, RendHalfW = 22f, RendKnock = 30f, RendCd = 2.5f;
        public const float RendBurst = 0.5f, RendScar = 1.4f;  // the eruption's look after its delay, then the scar fading (HalberdLook.cs)
        const int RendDragSound = 4;  // a scrape every this many segments

        /// How far out along the aim the dragged blade's edge is for `p` (where the crack is cut).
        public static float RendTip(Player p) => MeleeReach(p, p.Weapon.Reach) * RendK;

        /// Host: one press of Fire with the Halberd: the next step of Reaper's Wheel.
        void FireHalberd(Player p, float aim, float dmg, int extra)
        {
            var w = p.Weapon;
            int last = TwinBladesMotion.StepOf(p.Combo);
            int step = last >= 1 && last < 4 && p.ComboT > 0f ? last + 1 : 1;
            int count = ((p.Combo >> 3) + 1) & 31;
            p.Combo = (count << 3) | step;
            p.ComboT = HalberdMotion.StepTotal(step) + HbChainWindow;
            p.FireCd = HbNext[step - 1] / FireRate(p);
            float reach = (w.Reach + w.Grow * extra) * p.Stats.HalberdReachMult;  // Long Haft: farther, and wider below
            float hit = w.Damage * dmg * HbMult[step - 1] * (1f + 0.1f * extra);
            int group = ++sweepCount;
            if (step <= 2)
            {
                // A long, thin cone swept across in front of you; each enemy is hit once a sweep. Each step lands when the edge reaches it.
                float sweep = HalberdSweep + p.Stats.HalberdSweepBonus;
                for (int i = 0; i < HalberdSteps; i++)
                {
                    float f = (float)i / (HalberdSteps - 1) * 2f - 1f;
                    var h = NewSwing(p, aim + (step == 1 ? f : -f) * sweep, reach, HalberdConeDeg, hit);
                    h.Sweep = group;
                    h.Delay = HalberdMotion.StepCross(step, (step == 1 ? f : -f) * HalberdMotion.Sweep);
                    h.Silent = i > 0;  // one whoosh a sweep, as the first step lands
                    h.Sound = Sfx.HalberdSweep;
                    h.NoFx = true;     // the step's effect draws it all
                    h.Halberd = (byte)step;
                    QueueSwing(h);
                }
            }
            else if (step == 3)
            {
                // The Overhead Chop: the head comes down along the aim, a long box, and stuns what it lands on.
                var h = NewSwing(p, aim, reach * HalberdMotion.ChopK, 0f, hit);
                h.HalfWidth = HbChopHalfW;
                h.Thrust = true;
                h.Heavy = true;
                h.Stun = HbChopStun;
                h.StarStun = true;
                h.Delay = HalberdMotion.ChopHit;
                h.NoFx = true;
                h.Halberd = 3;
                h.Sound = Sfx.HalberdChop;
                QueueSwing(h);
            }
            else
            {
                // The Reaping Wheel: a full turn round you, cut into HbWheelSteps arcs timed to the blade going round.
                float arc = 360f / HbWheelSteps + 8f;
                for (int i = 0; i < HbWheelSteps; i++)
                {
                    float rel = HalberdMotion.WindA + (i + 0.5f) * MathX.Tau / HbWheelSteps;
                    var h = NewSwing(p, aim + rel, reach * HalberdMotion.WheelK, arc, hit);
                    h.Sweep = group;
                    h.Delay = HalberdMotion.StepCross(4, rel);
                    h.Knock = HbWheelKnock;
                    h.Silent = i > 0;
                    h.Sound = Sfx.HalberdSweep;
                    h.NoFx = true;
                    h.Halberd = 4;
                    QueueSwing(h);
                }
            }
            // The whole step, drawn from its age: Radius carries who and which step, Pos2 the reach along the aim.
            BroadcastFx(FxKind.HalberdStep, p.Pos, p.Pos + V2.FromAngle(aim) * MeleeReach(p, reach), HbGlow, p.Id * 10 + step,
                HalberdMotion.StepTotal(step), step == 4 ? Sfx.HalberdWheel : Sfx.None);
        }

        /// Raising the parry starts the chain over at the Sweep, and a step still winding up never lands.
        void ResetHalberdChain(Player p)
        {
            p.Combo &= ~7;
            p.ComboT = 0f;
            p.FireCd = 0f;
            pendingSwings.RemoveAll(s => s.Owner == p.Id && s.Halberd > 0 && s.Delay > 0f);
        }

        /// Host: the weapon-action key went down (on) or up with the Halberd.
        void HostRend(Player p, bool on)
        {
            if (p.Weapon.Id != WeaponId.Halberd)
                return;
            p.HbHeld = on;
            if (on)
                TryStartRend(p);
            else if (p.HbRend)
                Erupt(p);
        }

        bool CanRend(Player p) => !p.Downed && p.StunT <= 0f && p.SwallowT <= 0f && !p.ParryActive && State != MatchState.GameOver;

        void TryStartRend(Player p)
        {
            if (p.HbRend || p.HbRendCd > 0f || !CanRend(p))
                return;
            p.HbRend = true;
            p.HbRendT = 0f;
            p.HbCrack.Clear();
            p.HbCrackLen = 0f;
            p.Combo &= ~7;  // the chain starts over
            p.ComboT = 0f;
            BroadcastSound(Sfx.HalberdDrag);
        }

        /// Host, every tick: the dragged blade cutting its crack, and letting go when it can't go on.
        void TickHalberd(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.HbRendCd = Math.Max(0f, p.HbRendCd - dt);
                if (p.Weapon.Id != WeaponId.Halberd || p.Downed || State == MatchState.GameOver)
                {
                    p.HbRend = p.HbHeld = false;
                    p.HbCrack.Clear();
                    continue;
                }
                if (!p.HbRend)
                    continue;
                if (!CanRend(p))
                {
                    Erupt(p);  // (stunned, swallowed or parrying: the blade comes up and what's cut erupts)
                    continue;
                }
                p.HbRendT += dt;
                V2 tip = ClampToArena(p.Pos + V2.FromAngle(p.Aim) * RendTip(p), 0f);
                int n = p.HbCrack.Count;
                if (n == 0)
                    p.HbCrack.Add(tip);
                else
                {
                    float d = tip.DistanceTo(p.HbCrack[n - 1]);
                    if (d >= RendSeg)
                    {
                        float room = RendMaxLen - p.HbCrackLen;
                        if (d > room)
                            tip = p.HbCrack[n - 1] + (tip - p.HbCrack[n - 1]) * (room / d);
                        p.HbCrack.Add(tip);
                        p.HbCrackLen += Math.Min(d, room);
                        if ((p.HbCrack.Count - 1) % RendDragSound == 0)
                            BroadcastSound(Sfx.HalberdDrag);
                    }
                }
                if (p.HbRendT >= RendMaxHold || p.HbCrackLen >= RendMaxLen - 0.5f)
                    Erupt(p);
            }
        }

        /// The blade comes up and the crack erupts: RendDelay later, segment by segment from where it started.
        void Erupt(Player p)
        {
            p.HbRend = false;
            var pts = p.HbCrack;
            if (pts.Count < 2 || p.HbCrackLen < RendSeg)  // a tap: a short straight rend out along the aim
            {
                V2 from = ClampToArena(p.Pos + V2.FromAngle(p.Aim) * (p.Def.BodyR + 8f), 0f);
                pts.Clear();
                int k = (int)Math.Ceiling(RendTapLen / RendSeg);
                for (int i = 0; i <= k; i++)
                    pts.Add(ClampToArena(from + V2.FromAngle(p.Aim) * (RendTapLen * i / k), 0f));
            }
            int extra = ExtraShots(p);
            float dmg = p.Weapon.Damage * p.Stats.DmgMult * RendMult * (1f + 0.1f * extra);
            int group = ++sweepCount;
            p.HbRendCd = RendCd / FireRate(p);
            p.HbRends++;
            p.FireCd = Math.Max(p.FireCd, 0.2f);
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                V2 a = pts[i], b = pts[i + 1];
                float len = a.DistanceTo(b), delay = RendDelay + Math.Min(i * RendRipple, 0.4f);
                if (len < 0.5f)
                    continue;
                var s = new Swing { Owner = p.Id, Aim = (b - a).Angle, Reach = len, Dmg = dmg };
                s.FromSet = true;
                s.From = a;
                s.HalfWidth = RendHalfW;
                s.Thrust = true;
                s.Heavy = true;
                s.Sweep = group;
                s.Knock = RendKnock;
                s.Stun = RendStun;
                s.StarStun = true;
                s.NoCut = true;
                s.Delay = delay;
                s.NoFx = true;
                s.Silent = true;  // (the eruption's sound rides on its first segment's effect)
                QueueSwing(s);
                // Drawn from its age (HalberdLook.cs): Radius is the owner plus the segment's delay (under a second).
                BroadcastFx(FxKind.HalberdRend, a, b, HbSpark, p.Id + delay, delay + RendBurst + RendScar, i == 0 ? Sfx.HalberdRend : Sfx.None);
            }
            pts.Clear();
            p.HbCrackLen = 0f;
        }

        // --- Your own game ------------------------------------------------------------------------------------------

        bool hbRendSeen;  // a guest: your blade was dragged last tick (LocalHalberd)

        /// Your own game, every tick: the weapon-action key's edges go to the host (the blade is dragged). True while the Halberd is out.
        bool LocalHalberd(Player me, V2 aimAt, bool pressed, bool released, float dt)
        {
            if (me.Weapon.Id != WeaponId.Halberd)
                return false;
            if (!IsHost)
            {
                // A guest's own guess at the host's RendCd (HbRendCd isn't sent): from the blade coming up, so a press
                // the host will refuse doesn't slow you and drag the blade on your screen for a round trip.
                me.HbRendCd = Math.Max(0f, me.HbRendCd - dt);
                if (hbRendSeen && !me.HbRend)
                    me.HbRendCd = RendCd / FireRate(me) - 0.1f;  // (a little slack for the host's own timer)
                hbRendSeen = me.HbRend;
            }
            if (pressed || released)
            {
                byte kind = pressed ? WeaponAlt.RendOn : WeaponAlt.RendOff;
                if (!IsHost && pressed && !me.Downed && me.StunT <= 0f && me.HbRendCd <= 0f)
                    me.HbRend = true;  // (the slow starts at once on your own screen; the host's snapshot agrees)
                else if (!IsHost && released)
                    me.HbRend = false;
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

        // --- Network: the player's Halberd fields (SyncPlayer) ---

        void SyncHalberd(NetSync s, Player p)
        {
            s.Bool(ref p.HbRend);  // the Halberd's blade dragged (Ground Rend)
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): drag a crack through a pack closing in, and let go after a second or so (held)
        static bool HalberdBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            if (g.botAltWas)
                return g.botAltHoldT < 1.2f;
            return g.Tap(v.Near >= 3 || g.EnemiesNear(v.Me.Pos, 150f) >= 2, 1.2f);
        }
    }
}
