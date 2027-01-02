using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Lightbringer (Healer Knight): Dawn, Mercy, Halo, Noon and Searing Dawn (Docs/LightbringerRework.md; the motion is
    /// LightbringerMotion.cs, the look Game/LightbringerLook.cs and LightbringerFxLook.cs).
    ///   - Chain: Dawn Cut and Mercy Cut cut in an arc, then drop a shaft of sunlight where the blade points (Dawn's to your left,
    ///     Mercy's to your right): it hurts the foes in it and heals the allies in it ShaftHeal; Mercy's also wards them (a shield
    ///     of MercyWard for MercyTime). Halo Turn: a full turn that cuts everyone round you, and a ring of light off the blade
    ///     (HaloRadius) that pops enemy shots (not red ones) and heals the allies in it HaloHeal. Noon Sunburst: the sword raised
    ///     and brought down, and a column of sun falls ahead, throwing the foes out and up, healing every ally in it ColumnHeal (and you ColumnSelfHeal, wherever you stand). The next press
    ///     counts once a step is Next of the way through; LightChainWindow after a step ends without one, the chain starts over.
    ///     The step and a count of steps share Player.Combo with the Twin Blades (StepOf), and Dawn, Mercy and Halo move you
    ///     forward a little on your own game (LocalLightStep). Raising the parry cancels the chain and any strike still to fall.
    ///   - Light gauge (Player.Light, 0 to LightMax): every enemy a cut hits adds one, every enemy the column hits two. Full, the
    ///     next Noon is Radiant: a bigger column, LightRadiant times the healing and a ward on everyone in it; it spends the gauge.
    ///   - Alt (the weapon-action key): Searing Dawn, every SearCooldown s. The sword to the sky and, SearAt s later, a sun
    ///     bursts over it: enemy shots within SearRadius are popped (not red aimed ones), foes take SearMult times the weapon's
    ///     damage and are stunned SearStun (not bosses; heavies aren't shoved) and allies are healed SearHeal (you too).
    public partial class Game
    {
        /// Its entry (KnightWeapons, Knight.cs): its numbers, its place in the lobby and its text.
        static WeaponDef LightbringerDef() => new WeaponDef
        {
            Damage = 16f, FireInterval = 0.5f, Reach = 80f,
            Id = WeaponId.Lightbringer, Kit = Kit.Knight, Role = Role.Healer, Choice = 1, Melee = true,
            Range = (g, p, w, x) => ShaftDist + ShaftRadius,
            BotAlt = LightbringerBotAlt,
            Name = "Lightbringer",
            Desc = "Primary Fire: A four-step sword combo that drops healing shafts of sunlight, spins out a healing ring and ends in a column of sun.\n\nAlternative Fire: Searing Dawn, a sunburst that burns and stuns foes, pops shots and heals allies near you.",
            ExtraDesc = "+1 shaft of sunlight on Dawn and Mercy, fanned out; Halo Turn cuts 15% harder; +30 px on its ring and the Noon column",
        };

        /// Its upgrade card (KnightCards, Knight.cs).
        static UpgradeDef LightbringerCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Lightbringer }, MaxStacks = 2, Name = "Daybreak", Desc = "The light gauge fills 30% faster and Searing Dawn heals 30% more",
            Apply = s => { s.LightGainMult += 0.3f; s.SearHealMult += 0.3f; } };

        /// Lightbringer: each enemy its swings hit fills the light gauge; full, the next Noon Sunburst is Radiant (Lightbringer.cs).
        public const int LightMax = 12;
        public const float LightRadiant = 2f;

        public const float LightChainWindow = 0.8f, LightArc = 100f, ShaftMult = 14f / 16f, ColumnMult = 45f / 16f;
        public const float ShaftAt = 0.25f, ShaftDist = 105f, ShaftSpread = 0.39f, ShaftFan = 0.55f, ShaftRadius = 40f, ShaftKnock = 8f, ShaftHeal = 8f;
        public const float ColumnDist = 105f, ColumnRadius = 84f, ColumnRadiantRadius = 130f, ColumnGrow = 30f, ColumnKnock = 34f, ColumnLaunch = 0.35f, ColumnHeal = 20f, ColumnSelfHeal = 5f;
        public const float ShaftLife = 0.55f, ColumnLife = 0.95f, StrikeTail = 1.2f;  // s after it lands: how long each light stands, and how long the cracks it leaves last (the look)
        public const float ColumnMark = 0.44f;  // s: the ring where the column will fall shows this long before it does
        public const float HaloMult = 18f / 16f, HaloRadius = 130f, HaloGrow = 30f, HaloHeal = 6f, HaloExtra = 0.15f;  // (HaloExtra: how much harder it cuts for each extra projectile)
        public const float MercyWard = 12f, MercyTime = 3f;
        public const float SearCooldown = 9f, SearAt = 0.5f, SearTail = 1.25f, SearRadius = 200f, SearMult = 24f / 16f, SearStun = 1f, SearShove = 14f, SearHeal = 15f;
        public static readonly Rgba LightGold = new Rgba(1f, 0.84f, 0.47f);

        // The chain's steps (LightStep's fifth: a Radiant Noon).
        public const int LightHalo = 3, LightNoon = 4, LightRadiantNoon = 5;

        // Swing.LightKind past the three cuts (1 to LightHalo); FxKind.LightShaft carries the same (LightRadiantFx: a Radiant column).
        public const byte LightShaftStrike = 4, LightWardStrike = 5, LightColumnStrike = 6, LightRadiantFx = 7;

        class SearRun
        {
            public int Owner;
            public float T;
        }

        readonly List<SearRun> searRuns = new List<SearRun>();
        float searLocalCd;  // your own game: until the key bursts again (the host checks its own)
        public float SearingDawnCd => searLocalCd;

        /// Host: one press of the primary with the Lightbringer (from FireKnightWeapon): the next step of the chain.
        void FireLightbringer(Player p, float aim, float dmg, int extra)
        {
            var w = p.Weapon;
            int last = TwinBladesMotion.StepOf(p.Combo);
            int step = last >= 1 && last < LightNoon && p.ComboT > 0f ? last + 1 : 1;
            int count = ((p.Combo >> 3) + 1) & 31;
            p.Combo = (count << 3) | step;
            var d = LightbringerMotion.Steps[step - 1];
            p.ComboT = d.Dur + LightChainWindow;
            p.FireCd = d.Dur * d.Next / FireRate(p);
            bool radiant = false;
            float reach = MeleeReach(p, w.Reach);
            if (step < LightHalo)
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
            else if (step == LightHalo)
            {
                reach = HaloRadius + HaloGrow * extra;
                var s = NewSwing(p, aim, w.Reach, 360f, w.Damage * dmg * HaloMult * (1f + HaloExtra * extra));
                s.Delay = d.Dur * LightbringerMotion.HaloHit;
                s.Silent = s.NoFx = true;  // the step's own effect draws and sounds it
                s.LightKind = LightHalo;
                s.LightRing = reach;
                QueueSwing(s);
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
            // The move's pose, drawn from its age: Radius carries who and which step; Pos2 is out along the aim (Halo Turn's: as far as its ring goes).
            BroadcastFx(FxKind.LightStep, p.Pos, p.Pos + V2.FromAngle(aim) * reach, LightGold, p.Id * 10 + (radiant ? LightRadiantNoon : step),
                d.Dur + LightbringerMotion.Recover, step < LightHalo ? Sfx.None : step == LightHalo ? Sfx.LightHalo : radiant ? Sfx.LightRadiant : Sfx.LightNoon);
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
                if (s.LightRing > 0f)
                {
                    if (hits > 0)
                        p.MeleeGraceT = MeleeContactGrace;  // (a silent swing leaves it out)
                    LandHalo(p, s.LightRing);
                }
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

        /// Halo Turn's ring of light runs out from you: shots in it are popped, allies healed.
        void LandHalo(Player p, float r)
        {
            PopShots(p.Pos, r);
            bool healed = false;
            foreach (var q in Players.Values)
                if (q.Id != p.Id && !q.Downed && !q.Pos.FartherThan(p.Pos, r + q.Def.BodyR) && Heal(q, HaloHeal, p) > 0f)
                {
                    LightMark(q, 1, 0f, false);
                    healed = true;
                }
            if (healed)
                BroadcastSound(Sfx.LightHeal);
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

        /// Host, every tick: wards fade, Searing Dawns burst. (The chain forgets its place in TickTwinBlades, which it shares.)
        void TickLightbringer(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.SearCd = Math.Max(0f, p.SearCd - dt);
                if (p.MercyT > 0f && ((p.MercyT -= dt) <= 0f || p.ShieldHp <= 0f || p.Downed))
                    p.MercyT = 0f;
            }
            for (int i = searRuns.Count - 1; i >= 0; i--)
            {
                var r = searRuns[i];
                r.T += dt;
                if (r.T < SearAt)
                    continue;
                searRuns.RemoveAt(i);
                Player p;
                if (Players.TryGetValue(r.Owner, out p) && !p.Downed)
                    LandSearingDawn(p);
            }
        }

        /// The sun bursts over you.
        void LandSearingDawn(Player p)
        {
            PopShots(p.Pos, SearRadius);
            float dmg = p.Weapon.Damage * p.Stats.DmgMult * SearMult;
            foreach (var e in FoesInCircle(p.Pos, SearRadius, by: p.Id))
            {
                WeaponHurt(e, dmg, p.Id);
                ModHit(e, p.Id, dmg, Defs.KnightSlash, AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim)));
                if (e.Def.IsBoss)
                    continue;
                Stun(e, SearStun);
                PushFoeFrom(e, p.Pos, SearShove, V2.FromAngle(p.Aim));
            }
            bool healed = false;
            foreach (var q in Players.Values)
                if (!q.Downed && !q.Pos.FartherThan(p.Pos, SearRadius + q.Def.BodyR) && Heal(q, SearHeal * p.Stats.SearHealMult, p) > 0f)  // (Daybreak: more)
                {
                    LightMark(q, 1, 0f, true);
                    healed = true;
                }
            if (healed)
                BroadcastSound(Sfx.LightHeal);
        }

        /// Host: the weapon-action key with the Lightbringer: Searing Dawn, if it is ready. The chain starts over (strikes
        /// already falling still fall).
        void HostSearingDawn(Player p)
        {
            if (p.Weapon.Id != WeaponId.Lightbringer || p.SearCd > 0f || p.Downed || p.StunT > 0f || p.ParryActive || State == MatchState.GameOver)
                return;
            p.SearCd = SearCooldown;
            p.Combo &= ~7;
            p.ComboT = 0f;
            p.FireCd = Math.Max(p.FireCd, SearAt);
            searRuns.Add(new SearRun { Owner = p.Id });
            // The sword to the sky and the sun over it, drawn from its age: Radius carries who.
            BroadcastFx(FxKind.SearingDawn, p.Pos, p.Pos + V2.FromAngle(p.Aim) * 100f, LightGold, p.Id, SearAt + SearTail, Sfx.SearingDawn);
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

        /// Dawn, Mercy and Halo move you forward a little as they play (the host counts the steps; a change in the count is a new one).
        void LocalLightStep(Player me, float dt)
        {
            searLocalCd = Math.Max(0f, searLocalCd - dt);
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
            if (step < 1 || step > LightNoon || me.Downed || me.StunT > 0f || DashT > 0f || me.Parrying || KatanaStriking)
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
        bool LocalSearingDawn(Player me, V2 aimAt, bool pressed)
        {
            if (me.Weapon.Id != WeaponId.Lightbringer || !pressed || searLocalCd > 0f || me.Downed || me.StunT > 0f || me.Parrying)
                return false;
            searLocalCd = SearCooldown;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.SearingDawn, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.SearingDawn);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): Searing Dawn when crowded, shot at, or someone near is badly hurt
        static bool LightbringerBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            if (g.SearingDawnCd > 0f)
                return false;
            bool hurt = me.Hp < me.MaxHp * 0.5f || v.Lowest != null && v.Lowest.Hp < v.Lowest.MaxHp * 0.5f && !v.Lowest.Pos.FartherThan(me.Pos, SearRadius);
            if (!(v.Near >= 3 || v.Incoming >= 3 || hurt && (v.Near > 0 || v.Incoming > 0)))
                return false;
            return g.Tap(true, 1f);
        }
    }
}
