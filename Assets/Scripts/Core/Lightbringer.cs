using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Lightbringer (Healer Knight): Dawn, Mercy, Noon and Blinding Dawn (Docs/LightbringerRework.md; the motion is
    /// LightbringerMotion.cs, the look Game/LightbringerLook.cs and LightbringerFxLook.cs).
    ///   - Chain: Dawn Cut and Mercy Cut cut in an arc, then drop a shaft of sunlight where the blade points (Dawn's to your left,
    ///     Mercy's to your right): it hurts the foes in it and heals the allies in it ShaftHeal; Mercy's also wards them (a shield
    ///     of MercyWard for MercyTime). Noon Sunburst: the sword raised and brought down, and a column of sun falls ahead, throwing
    ///     the foes out and up, healing every ally in it ColumnHeal (and you ColumnSelfHeal, wherever you stand). The next press
    ///     counts once a step is Next of the way through; LightChainWindow after a step ends without one, the chain starts over.
    ///     The step and a count of steps share Player.Combo with the Twin Blades (StepOf), and Dawn and Mercy move you forward a
    ///     little on your own game (LocalLightStep). Raising the parry cancels the chain and any strike still to fall.
    ///   - Light gauge (Player.Light, 0 to LightMax): every enemy a cut hits adds one, every enemy the column hits two. Full, the
    ///     next Noon is Radiant: a bigger column, LightRadiant times the healing and a ward on everyone in it; it spends the gauge.
    ///   - Alt (the weapon-action key): Blinding Dawn, every BlindCooldown s. The sword to the sky and, BlindAt s later, a sun
    ///     bursts over it: enemy shots within BlindRadius are popped (not red aimed ones), foes are stunned BlindStun (bosses are
    ///     untouched, heavies aren't shoved) and allies healed BlindHeal (you too).
    public partial class Game
    {
        public const float LightChainWindow = 0.8f, LightArc = 100f, ShaftMult = 14f / 16f, ColumnMult = 45f / 16f;
        public const float ShaftAt = 0.25f, ShaftDist = 105f, ShaftSpread = 0.39f, ShaftFan = 0.55f, ShaftRadius = 40f, ShaftKnock = 8f, ShaftHeal = 8f;
        public const float ColumnDist = 105f, ColumnRadius = 84f, ColumnRadiantRadius = 130f, ColumnGrow = 30f, ColumnKnock = 34f, ColumnLaunch = 0.35f, ColumnHeal = 20f, ColumnSelfHeal = 5f;
        public const float ShaftLife = 0.55f, ColumnLife = 0.95f, StrikeTail = 1.2f;  // s after it lands: how long each light stands, and how long the cracks it leaves last (the look)
        public const float ColumnMark = 0.44f;  // s: the ring where the column will fall shows this long before it does
        public const float MercyWard = 12f, MercyTime = 3f;
        public const float BlindCooldown = 9f, BlindAt = 0.62f, BlindTail = 1.25f, BlindRadius = 200f, BlindStun = 1.2f, BlindShove = 14f, BlindHeal = 15f;
        public static readonly Rgba LightGold = new Rgba(1f, 0.84f, 0.47f);

        // Swing.LightKind past the two cuts (1, 2); FxKind.LightShaft carries the same (6: a Radiant column).
        public const byte LightShaftStrike = 3, LightWardStrike = 4, LightColumnStrike = 5, LightRadiantFx = 6;

        class BlindRun
        {
            public int Owner;
            public float T;
        }

        readonly List<BlindRun> blindRuns = new List<BlindRun>();
        float blindLocalCd;  // your own game: until the key bursts again (the host checks its own)
        public float BlindingDawnCd => blindLocalCd;

        /// Host: one press of the primary with the Lightbringer (from FireKnightWeapon): the next step of the chain.
        void FireLightbringer(Player p, float aim, float dmg, int extra)
        {
            var w = p.Weapon;
            int last = TwinBladesMotion.StepOf(p.Combo);
            int step = last >= 1 && last < 3 && p.ComboT > 0f ? last + 1 : 1;
            int count = ((p.Combo >> 3) + 1) & 31;
            p.Combo = (count << 3) | step;
            var d = LightbringerMotion.Steps[step - 1];
            p.ComboT = d.Dur + LightChainWindow;
            p.FireCd = d.Dur * d.Next / FireRate(p);
            bool radiant = false;
            float reach = MeleeReach(p, w.Reach);
            if (step < 3)
            {
                var s = NewSwing(p, aim, w.Reach, LightArc, w.Damage * dmg);
                s.Delay = d.Dur * LightbringerMotion.CutHit;
                s.Sound = step == 1 ? Sfx.LightCut1 : Sfx.LightCut2;  // (LightSoundBank.cs)
                s.NoFx = true;  // the step's own effect draws it
                s.LightKind = (byte)step;
                QueueSwing(s);
                float side = step == 1 ? -1f : 1f;
                for (int i = 0; i <= extra; i++)  // (the +1 upgrade: more shafts, fanned outward)
                    LightStrike(p, aim + side * (ShaftSpread + i * ShaftFan), ShaftDist, ShaftRadius, w.Damage * dmg * ShaftMult, ShaftAt,
                        step == 2 ? LightWardStrike : LightShaftStrike, false);
            }
            else
            {
                radiant = p.Light >= LightMax;
                if (radiant)
                    p.Light = 0;  // spent as it is raised: the gauge starts filling again from the next cuts
                reach = ColumnDist;
                LightStrike(p, aim, ColumnDist, (radiant ? ColumnRadiantRadius : ColumnRadius) + ColumnGrow * extra, w.Damage * dmg * ColumnMult,
                    d.Dur * LightbringerMotion.NoonHit, LightColumnStrike, radiant);
            }
            // The move's pose, drawn from its age: Radius carries who and which step (4: a Radiant Noon); Pos2 is out along the aim.
            BroadcastFx(FxKind.LightStep, p.Pos, p.Pos + V2.FromAngle(aim) * reach, LightGold, p.Id * 10 + (radiant ? 4 : step),
                d.Dur + LightbringerMotion.Recover, step < 3 ? Sfx.None : radiant ? Sfx.LightRadiant : Sfx.LightNoon);
        }

        /// Host: a shaft or the column of sun, falling `delay` s from now on a spot `dist` px from you along `way`.
        void LightStrike(Player p, float way, float dist, float radius, float dmg, float delay, byte kind, bool radiant)
        {
            bool column = kind == LightColumnStrike;
            V2 at = p.Pos + V2.FromAngle(way) * dist;
            var s = NewSwing(p, way, 0f, 360f, dmg);
            s.FromSet = true; s.From = at; s.Circle = radius;  // it lands there, wherever you are by then, and throws foes out from its middle
            s.Delay = delay;
            s.NoFx = true; s.Silent = true;
            s.LightKind = kind; s.LightRadiant = radiant;
            s.Knock = column ? ColumnKnock : ShaftKnock;
            if (column) { s.Heavy = true; s.Launch = ColumnLaunch; }
            else s.NoCut = true;  // a shaft doesn't clear shots, the column does
            QueueSwing(s);
            // Drawn from its age: Pos2 = (when it lands, the knight's id * 10 + the strike), Radius its size.
            BroadcastFx(FxKind.LightShaft, at, new V2(delay, p.Id * 10 + (radiant ? LightRadiantFx : kind)), LightGold, radius,
                delay + StrikeTail, Sfx.None);
        }

        /// Host, from LandSwing: a Lightbringer cut or strike landed and hit `hits` enemies. The cuts and the column fill the gauge;
        /// a shaft or the column heals (and Mercy's and a Radiant one ward) the allies in it.
        void LightLanded(Player p, Swing s, V2 circleAt, int hits)
        {
            bool cut = s.LightKind < LightShaftStrike, column = s.LightKind == LightColumnStrike;
            if ((cut || column) && !s.LightRadiant)
            {
                p.LightCarry += hits * (column ? 2 : 1) * p.Stats.LightGainMult;  // Daybreak: fills faster (the fraction carries over)
                int whole = (int)p.LightCarry;
                p.LightCarry -= whole;
                p.Light = Math.Min(LightMax, p.Light + whole);
            }
            if (cut)
            {
                if (hits > 0)
                    BroadcastSound(Sfx.LightHit);
                return;
            }
            if (!column)
                BroadcastSound(Sfx.LightShaft);  // (the column's is in Noon's own sound, from the press)
            float mult = s.LightRadiant ? LightRadiant : 1f;
            bool ward = s.LightKind == LightWardStrike || s.LightRadiant, healed = false, warded = false;
            foreach (var q in Players.Values)
            {
                bool self = q.Id == p.Id;  // the column mends you wherever you stand; a shaft is for the others
                if (q.Downed || self && !column || !self && q.Pos.FartherThan(circleAt, s.Circle + q.Def.BodyR))
                    continue;
                bool mended = Heal(q, (!column ? ShaftHeal : self ? ColumnSelfHeal : ColumnHeal) * mult, p) > 0f;
                if (ward)
                    Ward(q, MercyWard);
                if (self)
                    continue;
                if (mended)
                    LightMark(q, 1, 0f, s.LightRadiant);
                if (ward)
                    LightMark(q, 2, 0f, s.LightRadiant);
                healed |= mended;
                warded |= ward;
            }
            if (healed)
                BroadcastSound(Sfx.LightHeal);
            if (warded)
                BroadcastSound(Sfx.LightWard);
        }

        /// A Lightbringer's mark on a player, drawn on every screen (FxKind.LightMark): kind 1 a heal burst, 2 a ward snapping
        /// shut, both `y` seconds from now; 3 a shot striking the ward from angle `y`.
        void LightMark(Player q, int kind, float y, bool big)
        {
            BroadcastFx(FxKind.LightMark, q.Pos, new V2(kind, y), LightGold.WithAlpha(big ? 1f : 0.5f), q.Id, kind == 3 ? 0.4f : y + 0.85f, Sfx.None);
        }

        /// Mercy's ward on a player: a shield that soaks the next MercyWard damage, for MercyTime (the larger of it and any
        /// shield already up; they don't stack). Drawn while Player.MercyT runs (Game/LightbringerLook.cs).
        void Ward(Player q, float amount)
        {
            q.ShieldHp = Math.Max(q.ShieldHp, amount);
            q.ShieldT = Math.Max(q.ShieldT, MercyTime);
            q.MercyT = MercyTime;
        }

        /// Host, every tick: wards fade, Blinding Dawns burst. (The chain forgets its place in TickTwinBlades, which it shares.)
        void TickLightbringer(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.BlindCd = Math.Max(0f, p.BlindCd - dt);
                if (p.MercyT > 0f && ((p.MercyT -= dt) <= 0f || p.ShieldHp <= 0f || p.Downed))
                    p.MercyT = 0f;
            }
            for (int i = blindRuns.Count - 1; i >= 0; i--)
            {
                var r = blindRuns[i];
                r.T += dt;
                if (r.T < BlindAt)
                    continue;
                blindRuns.RemoveAt(i);
                Player p;
                if (Players.TryGetValue(r.Owner, out p) && !p.Downed)
                    LandBlindingDawn(p);
            }
        }

        /// The sun bursts over you.
        void LandBlindingDawn(Player p)
        {
            PopShots(p.Pos, BlindRadius);
            foreach (var e in FoesInCircle(p.Pos, BlindRadius, by: p.Id))
            {
                if (e.Def.IsBoss)
                    continue;
                Stun(e, BlindStun);
                if (!Heavy(e))
                    ShoveFrom(e, p.Pos, BlindShove, V2.FromAngle(p.Aim));
            }
            bool healed = false;
            foreach (var q in Players.Values)
                if (!q.Downed && !q.Pos.FartherThan(p.Pos, BlindRadius + q.Def.BodyR) && Heal(q, BlindHeal * p.Stats.BlindHealMult, p) > 0f)  // (Daybreak: more)
                {
                    LightMark(q, 1, 0f, true);
                    healed = true;
                }
            if (healed)
                BroadcastSound(Sfx.LightHeal);
        }

        /// Host: the weapon-action key with the Lightbringer: Blinding Dawn, if it is ready. The chain starts over (strikes
        /// already falling still fall).
        void HostBlindingDawn(Player p)
        {
            if (p.Weapon.Id != WeaponId.Lightbringer || p.BlindCd > 0f || p.Downed || p.StunT > 0f || p.ParryActive || State == MatchState.GameOver)
                return;
            p.BlindCd = BlindCooldown;
            p.Combo &= ~7;
            p.ComboT = 0f;
            p.FireCd = Math.Max(p.FireCd, BlindAt);
            blindRuns.Add(new BlindRun { Owner = p.Id });
            // The sword to the sky and the sun over it, drawn from its age: Radius carries who.
            BroadcastFx(FxKind.BlindingDawn, p.Pos, p.Pos + V2.FromAngle(p.Aim) * 100f, LightGold, p.Id, BlindAt + BlindTail, Sfx.BlindingDawn);
        }

        /// Raising the parry cancels the chain: back to Dawn, a cut or a strike still to come never lands.
        void ResetLightChain(Player p)
        {
            p.Combo &= ~7;
            p.ComboT = 0f;
            p.FireCd = 0f;
            pendingSwings.RemoveAll(s => s.Owner == p.Id && s.LightKind > 0 && s.Delay > 0f);
        }

        // --- Your own game ------------------------------------------------------------------------------------------

        int lightCountSeen = -1;

        /// Dawn and Mercy move you forward a little as they play (the host counts the steps; a change in the count is a new one).
        void LocalLightStep(Player me, float dt)
        {
            blindLocalCd = Math.Max(0f, blindLocalCd - dt);
            int count = me.Combo >> 3;
            if (lightCountSeen < 0 || me.Weapon.Id != WeaponId.Lightbringer)
            {
                lightCountSeen = count;
                return;
            }
            if (count == lightCountSeen)
                return;
            lightCountSeen = count;
            int step = TwinBladesMotion.StepOf(me.Combo);
            if (step < 1 || step > 3 || me.Downed || me.StunT > 0f || DashT > 0f || me.Parrying || KatanaStriking)
                return;
            var d = LightbringerMotion.Steps[step - 1];
            if (d.Fwd <= 0f)
                return;
            V2 dir = V2.FromAngle(me.Aim);
            V2 to = ClampToArena(me.Pos + dir * d.Fwd, me.Def.BodyR);
            float time = d.Dur * 0.55f;
            DashDir = dir;
            dashSpeed = d.Fwd / time;
            DashT = to.DistanceTo(me.Pos) / dashSpeed;
        }

        /// Your own game: the weapon-action key with the Lightbringer. True when it burst and the key is used up.
        bool LocalBlindingDawn(Player me, V2 aimAt, bool pressed)
        {
            if (me.Weapon.Id != WeaponId.Lightbringer || !pressed || blindLocalCd > 0f || me.Downed || me.StunT > 0f || me.Parrying)
                return false;
            blindLocalCd = BlindCooldown;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.BlindingDawn, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.BlindingDawn);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): Blinding Dawn when crowded, shot at, or someone near is badly hurt
        static bool LightbringerBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            if (g.BlindingDawnCd > 0f)
                return false;
            bool hurt = me.Hp < me.MaxHp * 0.5f || v.Lowest != null && v.Lowest.Hp < v.Lowest.MaxHp * 0.5f && !v.Lowest.Pos.FartherThan(me.Pos, BlindRadius);
            if (!(v.Near >= 3 || v.Incoming >= 3 || hurt && (v.Near > 0 || v.Incoming > 0)))
                return false;
            return g.Tap(true, 1f);
        }
    }
}
