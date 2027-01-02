using System;

namespace Arena
{
    /// The DPS Hemomancer's Arterial Spray (was Blood Boil). Press to open a vein: a 60° jet
    /// of blood follows your aim and hurts everything in it (Blood Price makes it hit harder as your health falls), slowing
    /// and bleeding what it soaks and pushing small enemies back. It drains you while it runs; press again to stop, and it
    /// sputters out at the blood floor (HemoFloor). The cooldown starts when it stops (like Blood Shell).
    /// Player.SprayOn is replicated, and the jet follows the replicated aim: Game/ArterialSprayLook.cs (look A "Jet" of
    /// Docs/Mockups/arterial-spray.html).
    public partial class Game
    {
        /// Its entry (HemomancerAbilities, Hemomancer.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef ArterialSprayDef() => new AbilityDef
        {
            Id = AbilityId.ArterialSpray, Kit = Kit.Hemomancer, Role = Role.Dps, Choice = 0,
            Name = "Arterial Spray", Cooldown = 8f, Desc = "Open a vein: a jet of blood hurts and bleeds everything in front of you.",
            Capstone = "The spray also washes away enemy bullets it touches.",
            Bot = b => b.HaveTarget && b.TargetD < 190f && b.Me.Hp > b.Me.MaxHp * 0.5f,
        };

        /// Its upgrade card (HemomancerCards, Hemomancer.cs).
        static UpgradeDef ArterialSprayCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.ArterialSpray, MaxStacks = 2, Name = "High Pressure", Desc = "Arterial Spray reaches 25% farther and hits 25% harder",
            Apply = s => { s.SprayReach += 0.25f; s.SprayMult += 0.25f; } };

        public const float SprayReach = 200f;                    // the jet's length...
        public const float SprayHalfArc = 30f * MathX.Pi / 180f; // ...and half its spread
        public const float SprayFloor = HemoFloor;               // it sputters out at the blood floor
        const float SprayDps = 30f, SprayDrain = 0.04f;          // damage a second to each enemy in it; your max health a second it costs
        const float SprayTickTime = 0.1f;                        // damage lands in ticks this far apart
        const float SprayBleed = 1.5f, SpraySlow = 0.2f, SprayPush = 40f;  // bleed added a tick (stacks up to 5); the slow; px/s small enemies are pushed

        /// Pressing Arterial Spray again while it runs closes the vein (no cooldown is spent for the press itself).
        public bool SprayRelease(Player p, int slot) => p.SprayOn && p.Slots[slot].Id == AbilityId.ArterialSpray;

        /// How far a player's jet reaches (High Pressure makes it longer).
        public static float SprayReachOf(Player p) => SprayReach * p.Stats.SprayReach;

        /// Is this point (with this radius) in the jet fired from `from` along `aim`?
        public static bool InSpray(V2 from, float aim, float reach, V2 pos, float radius)
        {
            if (pos.FartherThan(from, reach + radius))
                return false;
            return InGraspArc(from, aim, pos, radius + 6f, SprayHalfArc * 2f);  // (the same cone test as the Thresher)
        }

        /// Host: Arterial Spray was cast.
        void OpenSpray(Player p, float power, bool mastered)
        {
            p.SprayOn = true;
            p.SprayT = 0f;
            p.SprayTick = 0f;
            p.SprayPower = power;
            p.SprayMastered = mastered;
            BroadcastSound(Sfx.ArterialSprayOpen);  // the vein opens (HemomancerAbilitySoundBank.cs)
            HeldCue(p, Sfx.ArterialSprayGush, SprayGushEvery, silent: true);
            if (p.Hp <= p.MaxHp * SprayFloor + 0.01f)
                CloseSpray(p, true);  // nothing left to spray
        }

        /// Host, every tick: it drains you, and every SprayTickTime it hurts, slows and bleeds what's in the jet.
        void TickSpray(Player p, float dt)
        {
            if (!p.SprayOn)
                return;
            if (State == MatchState.GameOver)
            {
                CloseSpray(p, false);
                return;
            }
            p.SprayT += dt;
            PayHealth(p, p.MaxHp * SprayDrain * dt, "Arterial Spray");
            if (p.Hp <= p.MaxHp * SprayFloor + 0.01f)
            {
                CloseSpray(p, true);
                return;
            }
            HeldCue(p, Sfx.ArterialSprayGush, SprayGushEvery);  // the jet's pulsing gush
            p.SprayTick -= dt;
            if (p.SprayTick > 0f)
                return;
            p.SprayTick += SprayTickTime;
            var s = p.Stats;
            float reach = SprayReachOf(p), dmg = SprayDps * SprayTickTime * s.SprayMult * s.DmgMult * p.SprayPower;
            V2 from = p.Pos, dir = V2.FromAngle(p.Aim);
            foreach (var e in AllFoes(by: p.Id))
            {
                if (!InSpray(from, p.Aim, reach, e.Pos, e.Radius))
                    continue;
                HurtEnemy(e, dmg, p.Id);
                ApplyBleed(e, SprayBleed * p.SprayPower, p.Id);
                Slow(e, 0.3f, 1f - SpraySlow);
                V2 by = AwayFrom(e.Pos, from, dir) * SprayPush * SprayTickTime;
                if (Heavy(e))
                    RockBack(e, by);
                else
                    e.Pos = ClampToArena(e.Pos + by, e.Radius);
            }
            if (p.SprayMastered)
            {
                // Mastered: the jet washes enemy bullets away.
                var erase = new System.Collections.Generic.List<int>();
                foreach (var b in Bullets.Values)
                    if (Defs.IsEnemyShot(b.Kind) && InSpray(from, p.Aim, reach, b.Pos, b.Radius))
                        erase.Add(b.Id);
                foreach (int bid in erase)
                {
                    KillBullet(bid);
                }
            }
        }

        /// The vein closes (sputter: your health ran down to the floor; otherwise you pressed again). Its cooldown starts now.
        void CloseSpray(Player p, bool sputter)
        {
            p.SprayOn = false;
            for (int i = 0; i < p.Slots.Length; i++)
                if (p.Slots[i].Id == AbilityId.ArterialSpray && p.Slots[i].Charges <= 0)
                    p.Slots[i].Timer = Cooldown(p, i);
            if (sputter)
                BroadcastFx(FxKind.Bleed, p.Pos, new V2(p.Id, 0f), new Rgba(0.85f, 0.12f, 0.2f), 6f, 0.5f, Sfx.ArterialSprayClose);
            else
                BroadcastSound(Sfx.ArterialSprayClose);
        }

        const float SprayGushEvery = 0.35f;  // the held gush's spacing (its takes are 0.45 s, so they run together)
    }
}
