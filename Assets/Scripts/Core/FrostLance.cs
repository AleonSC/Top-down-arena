using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Tank Elementalist's Frost Lance (Docs/FrostLanceRework.md; the owner's picks: Ice Garden, Alt Winterfall).
    ///   Fire: four steps, each a host-side FrostStrike whose hits land at fixed moments of its life (FlHitAt), so the look
    ///   (Game/FrostLanceLook.cs, drawn from FxKind.FrostStep's age) and the hits agree:
    ///     0 Shiver Crescent: a 158° sweep in front (FlArcR); it plants 3 crystals.
    ///     1 Backhand Rime: the sweep back, a little wider; it plants 2.
    ///     2 Crystal Row: you stab the floor, a line ahead (FlRowX1); it plants 4 down it.
    ///     3 Shatterquake: the lance's butt stamped down. A ring runs out at FlQuakeSpeed and every crystal of yours bursts as it
    ///       passes (FlBurstR, FlMult[3] each, at most FlBurstMost on one enemy, FlBurstMostBig on a heavy one or a boss), shattering what's frozen.
    ///   Crystals (ZoneKind.FrostCrystal, FlPlants) stand FlCrystalTime s and only burst with the quake; FlCrystalMost a player.
    ///   Each step's end pose is the next one's start (the look blends what's left), so held Fire flows round the chain.
    ///   FlGap[step] (x the fire interval / FlBaseInterval, / the fire rate) until the next step; stop for FlComboReset and it
    ///   starts over.
    ///   Chill: every strike that lands adds chill to the enemy (Enemy.FrostChill, replicated for the pips; FlChillHold s, then it
    ///   wears off) and slows it FlChillSlow. At FlFreezeAt it freezes (Enemy.FrozenT: FlFreezeTime, heavies FlHeavyFreeze,
    ///   Glacier longer; bosses never freeze, they only slow). A shattering hit (a crystal's burst, Winterfall's recall) on a
    ///   frozen enemy breaks the ice for FlShatterMult x the damage (FxKind.FrostBurst Radius 1).
    ///   Parry: raising the shield cancels the step in your hands (its hits still to come never land; FxKind.FrostBreak shows
    ///   the lance bursting) but keeps your place in the chain, and the crystals. A perfect parry with the Rime Counter card primes
    ///   it (Player.FlRime, replicated): the next step skips its wind-up (FlWind) and adds one more chill.
    ///   Alt: Winterfall (Winterfall.cs).
    ///   Extra projectiles: +20% damage and 10% more size each. Homing Rounds make it all bigger (AreaDesc). Glacier: 20% more
    ///   reach, freezes last 0.6 s longer.
    public partial class Game
    {
        /// Its entry (ElementalistWeapons, Elementalist.cs): its numbers, its place in the lobby and its text.
        static WeaponDef FrostLanceDef() => new WeaponDef
        {
            Damage = 18f, FireInterval = 0.4f, Reach = 178f, BotRange = 160f,
            Id = WeaponId.FrostLance, Kit = Kit.Elementalist, Role = Role.Tank, Choice = 1, Sound = Sfx.SpellFrost,
            Range = (g, p, w, x) => p.Def.BodyR + FlArcR * AreaMult(p) * (1f + 0.1f * x) * p.Stats.IceReachMult,
            BotAlt = FrostLanceBotAlt,
            Name = "Frost Lance",
            Desc = "Primary Fire: A four-step lance combo that chills and freezes enemies and plants ice crystals; the last step bursts every crystal, shattering what's frozen.\n\nAlternative Fire: Winterfall: hurl the lance to your cursor, where it freezes everything around it; press again to shatter them and call it back (10 s cooldown).",
            ExtraDesc = "20% more damage and 10% more reach",
            AreaDesc = "every sweep, crystal burst and Winterfall is 25% bigger",
        };

        /// Its upgrade card (ElementalistCards, Elementalist.cs).
        static UpgradeDef FrostLanceCard() => new UpgradeDef { Kind = CardKind.WeaponMod, ShieldCard = true, Rarity = Rarity.Rare, Weapons = new[] { WeaponId.FrostLance }, MaxStacks = 1, Name = "Rime Counter", Desc = "A perfect parry primes the Frost Lance's Rime Counter: the next step skips its wind-up and adds one more chill",
            Apply = s => s.RimeCounter = true };

        /// Another (ElementalistCards, Elementalist.cs).
        static UpgradeDef FrostLanceCard2() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.FrostLance }, MaxStacks = 2, Name = "Glacier", Desc = "The Frost Lance reaches 20% farther, and its freezes last 0.6 s longer",
            Apply = s => { s.IceReachMult += 0.2f; s.IceFreezeBonus += 0.6f; } };

        public const float FlBaseInterval = 0.4f, FlComboReset = 1.0f, FlShatterMult = 2.5f;
        public const float FlArcR = 178f, FlArcHalf = 1.38f, FlBackR = 200f, FlBackHalf = 1.48f;
        public const float FlRowX0 = 30f, FlRowX1 = 285f, FlRowW = 34f;
        public const float FlBurstR = 70f, FlQuakeSpeed = 820f, FlCrystalTime = 6f;
        public const int FlSteps = 4, FlBurstMost = 2, FlBurstMostBig = 3, FlCrystalMost = 14;
        /// Where each step plants its crystals, aim-relative px (x ahead), before the size cards.
        public static readonly V2[][] FlPlants =
        {
            new[] { V2.FromAngle(-0.95f) * 112f, V2.FromAngle(-0.05f) * 118f, V2.FromAngle(0.85f) * 112f },
            new[] { V2.FromAngle(0.52f) * 188f, V2.FromAngle(-0.42f) * 186f },
            new[] { new V2(150f, 0f), new V2(200f, 22f), new V2(250f, 6f), new V2(262f, 74f) },
            new V2[0],
        };
        public static readonly float[] FlDur = { 0.54f, 0.56f, 0.6f, 0.95f };    // how long each step's look plays
        public static readonly float[] FlLife = { 0.6f, 2.4f, 0.72f, 1f };       // the effect's life (the rime lingers)
        public static readonly float[] FlGap = { 0.36f, 0.36f, 0.46f, 0.8f };    // until the next step (at the base interval)
        public static readonly float[] FlWind = { 0f, 0f, 0f, 0.2f };            // the wind-up a Rime Counter skips
        public static readonly float[] FlMult = { 0.7f, 0.7f, 0.8f, 0.7f };      // x the weapon's damage (the quake: each crystal)
        public static readonly float[] FlKnock = { 40f, 45f, 26f, 45f };         // px shoved
        public const int FlFreezeAt = 3;
        public const float FlChillHold = 3f, FlChillSlow = 0.3f, FlFreezeTime = 2.4f, FlHeavyFreeze = 1.2f;
        public static readonly Rgba FlColor = new Rgba(0.56f, 0.89f, 1f);
        static readonly Sfx[] FlStepSounds = { Sfx.FrostCrescent, Sfx.FrostBackhand, Sfx.FrostFan, Sfx.FrostSlamWind };  // FrostSoundBank.cs

        /// When a step's hit lands (s into the step).
        public static float FlHitAt(int step) => step == 3 ? 0.25f : 0.1f;

        class FrostStrike
        {
            public int Owner, Step, Bonus;
            public V2 O;
            public float Aim, Age, Scale, Dmg, Knock;
            public bool Counted;
            public bool Done;
        }
        readonly List<FrostStrike> frostStrikes = new List<FrostStrike>();

        /// A crystal the Shatterquake has caught: it bursts when the ring gets to it.
        class FrostFuse
        {
            public int Zone, Owner, Bonus;
            public float T, Dmg;
            public Dictionary<int, int> Hits;  // the quake's bursts on each enemy so far (FlBurstMost)
        }
        readonly List<FrostFuse> frostFuses = new List<FrostFuse>();

        float FlScale(Player p) => AreaMult(p) * (1f + 0.1f * ExtraShots(p)) * p.Stats.IceReachMult;

        /// Host, every tick the Frost Lance is out (and you're up): the next step of the chain while Fire is held.
        void TickFrostLance(Player p, float dt)
        {
            p.FlIdle += dt;
            if (p.FlIdle > FlComboReset)
                p.FlStep = 0;
            if (!p.Firing || p.ParryActive || p.FireCd > 0f || State == MatchState.GameOver)
                return;
            int step = p.FlStep % FlSteps, extra = ExtraShots(p);
            var s = new FrostStrike
            {
                Owner = p.Id, Step = step, O = p.Pos, Aim = p.Aim, Scale = FlScale(p),
                Dmg = p.Weapon.Damage * FlMult[step] * p.Stats.DmgMult * (1f + 0.2f * extra) * HomingCost(p),
                Knock = FlKnock[step],
            };
            if (p.FlRime)
            {
                p.FlRime = false;  // the Rime Counter: no wind-up, one more chill
                s.Age = FlWind[step];
                s.Bonus = 1;
            }
            frostStrikes.Add(s);
            // Pos the origin, Pos2 (aim, owner * 8 + step), Radius the size; alpha 0.5 marks a Rime Counter (the look skips the wind-up too).
            BroadcastFx(FxKind.FrostStep, s.O, new V2(s.Aim, p.Id * 8 + step), FlColor.WithAlpha(s.Bonus > 0 ? 0.5f : 1f), s.Scale, FlLife[step],
                FlStepSounds[step]);
            p.FireCd = FlGap[step] * (p.Weapon.FireInterval / FlBaseInterval) / FireRate(p);
            p.FlStep = (step + 1) % FlSteps;
            p.FlIdle = 0f;
            p.Run.ShotsFired++;
        }

        /// Host, every tick: each strike's hits land at their moments; chill wears off; the quake's bursts.
        void TickFrostStrikes(float dt)
        {
            for (int i = frostStrikes.Count - 1; i >= 0; i--)
            {
                var s = frostStrikes[i];
                s.Age += dt;
                Player owner;
                if (!Players.TryGetValue(s.Owner, out owner) || s.Age >= FlDur[s.Step])
                {
                    frostStrikes.RemoveAt(i);
                    continue;
                }
                if (s.Done || s.Age < FlHitAt(s.Step))
                    continue;
                s.Done = true;
                if (s.Step == 3)
                    Shatterquake(owner, s);
                else
                {
                    LandFrostHit(owner, s);
                    PlantCrystals(owner, s);
                }
            }
            TickFrostFuses(dt);
            foreach (var e in Enemies.Values)
                if (e.FrostChill > 0 && (e.FrostChillT -= dt) <= 0f)
                    e.FrostChill = 0;
        }

        /// Is this enemy (rel: from the strike's origin, aim-relative frame) inside the step's hit?
        static bool FrostTouches(int step, float scale, V2 rel, float r)
        {
            if (step == 2)
                return rel.X >= FlRowX0 * scale - r && rel.X <= FlRowX1 * scale + r && Math.Abs(rel.Y) <= FlRowW * scale + r;
            float d = rel.Length, a = Math.Abs((float)Math.Atan2(rel.Y, rel.X));
            return d <= (step == 0 ? FlArcR : FlBackR) * scale + r && a <= (step == 0 ? FlArcHalf : FlBackHalf) + r / Math.Max(d, 1f);
        }

        void LandFrostHit(Player owner, FrostStrike s)
        {
            float c = (float)Math.Cos(-s.Aim), sn = (float)Math.Sin(-s.Aim);
            foreach (var e in AllFoes(by: owner.Id))
            {
                if (!Targetable(e))
                    continue;
                V2 w = e.Pos - s.O, rel = new V2(w.X * c - w.Y * sn, w.X * sn + w.Y * c);
                if (!FrostTouches(s.Step, s.Scale, rel, e.Radius))
                    continue;
                if (!s.Counted)
                {
                    s.Counted = true;
                    owner.Run.ShotsHit++;
                }
                V2 push = w.Length > 1f ? w / w.Length : V2.FromAngle(s.Aim);
                FrostHit(owner, e, s.Dmg, 1 + s.Bonus, false, push * s.Knock);
            }
        }

        // ---- the ice garden

        void PlantCrystals(Player owner, FrostStrike s)
        {
            foreach (V2 at in FlPlants[s.Step])
                AddZone(ZoneKind.FrostCrystal, owner, ClampToArena(s.O + at.Rotated(s.Aim) * s.Scale, 14f), FlBurstR * s.Scale, FlCrystalTime);
            int n = 0;
            Zone oldest = null;
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.FrostCrystal && z.Owner == owner.Id)
                {
                    n++;
                    if (oldest == null || z.Id < oldest.Id)
                        oldest = z;
                }
            for (; n > FlCrystalMost; n--)  // (they come in order of their ids)
            {
                Zones.Remove(oldest.Id);
                oldest = null;
                foreach (var z in Zones.Values)
                    if (z.Kind == ZoneKind.FrostCrystal && z.Owner == owner.Id && (oldest == null || z.Id < oldest.Id))
                        oldest = z;
            }
        }

        /// The butt of the lance hits the floor: every crystal of theirs bursts as the ring reaches it.
        void Shatterquake(Player owner, FrostStrike s)
        {
            BroadcastFx(FxKind.FrostBurst, s.O, FlColor, 4f, 0.9f, Sfx.FrostSlam);
            var hits = new Dictionary<int, int>();
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.FrostCrystal && z.Owner == owner.Id && !frostFuses.Exists(f => f.Zone == z.Id))
                    frostFuses.Add(new FrostFuse { Zone = z.Id, Owner = owner.Id, Bonus = s.Bonus, T = z.Pos.DistanceTo(s.O) / FlQuakeSpeed, Dmg = s.Dmg, Hits = hits });
        }

        void TickFrostFuses(float dt)
        {
            for (int i = frostFuses.Count - 1; i >= 0; i--)
            {
                var f = frostFuses[i];
                if ((f.T -= dt) > 0f)
                    continue;
                frostFuses.RemoveAt(i);
                Zone z;
                Player owner;
                if (!Zones.TryGetValue(f.Zone, out z) || z.Kind != ZoneKind.FrostCrystal || !Players.TryGetValue(f.Owner, out owner))
                    continue;
                Zones.Remove(z.Id);
                BroadcastFx(FxKind.FrostBurst, z.Pos, new V2(z.Radius, 0f), FlColor, 5f, 0.9f, Sfx.FrostBloom);
                foreach (var e in FoesInCircle(z.Pos, z.Radius, by: owner.Id))
                {
                    int had;
                    f.Hits.TryGetValue(e.Id, out had);
                    if (had >= (Heavy(e) ? FlBurstMostBig : FlBurstMost))
                        continue;
                    if (f.Hits.Count == 0)
                        owner.Run.ShotsHit++;
                    f.Hits[e.Id] = had + 1;
                    V2 push = e.Pos - z.Pos;
                    FrostHit(owner, e, f.Dmg, 1 + f.Bonus, true, push.Length > 1f ? push / push.Length * FlKnock[3] : V2.Zero);
                }
            }
        }

        /// One frost hit: shatter a frozen enemy (shatter hits), else hurt it, chill it, maybe freeze it; then the shove.
        void FrostHit(Player owner, Enemy e, float dmg, int chill, bool shatter, V2 shove)
        {
            bool frozen = IceFrozen(e);
            if (shatter && frozen)
            {
                dmg *= FlShatterMult;
                e.FrozenT = e.StunT;  // the ice breaks (a stun underneath still holds it)
                e.FrostChill = 0;
                BroadcastFx(FxKind.FrostBurst, e.Pos, FlColor, 1f, 0.9f, Sfx.FrostShatter);
                frozen = false;
            }
            WeaponHurt(e, dmg, owner.Id);
            if (e.Hp <= 0f)
                return;
            if (chill > 0 && !frozen)
                Chill(e, chill, FlChillHold, 1f - FlChillSlow, false, owner.Stats.IceFreezeBonus);  // Chill.cs
            if (!IceFrozen(e))
                PushFoe(e, shove);
        }

        /// Parry: the step in your hands breaks (its hits still to come never land); your place in the chain stays.
        void ResetFrostChain(Player p)
        {
            bool live = false;
            foreach (var s in frostStrikes)
                if (s.Owner == p.Id && s.Age < FlDur[s.Step] * 0.75f)
                {
                    live = true;
                    s.Age = FlDur[s.Step];  // (removed next tick; nothing more lands)
                }
            if (live)
                BroadcastFx(FxKind.FrostBreak, p.Pos, new V2(p.Aim, p.Id), FlColor, 0f, 0.5f, Sfx.FrostBreak);
            p.FireCd = 0f;
        }

        /// A perfect parry with the Frost Lance out primes the Rime Counter.
        void PrimeRime(Player p)
        {
            if (p.Weapon.Id == WeaponId.FrostLance && p.Stats.RimeCounter)  // (only with the Rime Counter card)
                p.FlRime = true;
        }

        /// Off when you put it away or go down: the chain starts over.
        void ClearFrostLance(Player p)
        {
            p.FlStep = 0;
            p.FlRime = false;
        }

        // --- Network: the player's Frost Lance fields (SyncPlayer) ---

        void SyncFrostLance(NetSync s, Player p)
        {
            s.Bool(ref p.FlRime);  // the Frost Lance's Rime Counter
        }
    }
}
