using System;

namespace Arena
{
    /// Blade Fan (DPS Ninja): kunai circle you, cutting enemies and erasing bullets, then fly out. Press again to throw them early.
    /// Mastered: twice the kunai.
    public partial class Game
    {
        /// Its entry (NinjaAbilities, Ninja.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef BladeFanDef() => new AbilityDef
        {
            Id = AbilityId.BladeFan, Kit = Kit.Ninja, Role = Role.Dps, Choice = 2,
            Name = "Blade Fan", Cooldown = 12f, Desc = "Spinning kunai cut enemies around you, then fly out in a ring.",
            Capstone = "Throws twice as many kunai.",
            Bot = b => b.Danger || b.HaveTarget && b.TargetD < 260f,
        };

        /// Its upgrade card (NinjaCards, Ninja.cs).
        static UpgradeDef BladeFanCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.BladeFan, MaxStacks = 2, Name = "Storm of Steel", Desc = "Blade Fan throws 6 more kunai",
            Apply = s => s.FanExtraKunai += 6 };

        const int FanKunai = 12;
        const float FanDamage = 18f;
        public const float OrbitTime = 4f, BladeOrbitR = 60f, OrbitTurns = 2.2f, OrbitSpin = 0.25f, OrbitCutGap = 0.5f, OrbitBladeR = 8f;  // how long the kunai circle you, how far out, turns a second, how long they take to spiral out, the gap between cuts on one enemy, a kunai's reach

        void CastBladeFan(Player p, bool cap)
        {
            p.OrbitN = (FanKunai + p.Stats.FanExtraKunai) * (cap ? 2 : 1);
            p.OrbitT = OrbitTime;
            p.OrbitClock = 0f;
            p.OrbitCut.Clear();
            BroadcastFx(FxKind.Ring, p.Pos, new Rgba(0.75f, 0.65f, 1f), BladeOrbitR + 10f, 0.3f, Sfx.NinjaFanOpen);
        }

        /// Where the i-th of a player's orbiting kunai is `el` seconds after the cast (the host, and every screen from the replicated timer).
        public static V2 OrbitBladeAt(Player p, int i, float el)
        {
            float rad = BladeOrbitR * MathX.Clamp01(el / OrbitSpin);  // they spiral out from the body
            return p.Pos + V2.FromAngle(MathX.Tau * (i / (float)Math.Max(1, p.OrbitN) + OrbitTurns * el)) * rad;
        }

        public static V2 OrbitBlade(Player p, int i) => OrbitBladeAt(p, i, OrbitTime - p.OrbitT);

        /// Host, every tick: the circling kunai cut what they touch and erase enemy bullets they meet.
        void TickOrbit(Player p, float dt)
        {
            if (p.OrbitT <= 0f)
                return;
            if (p.Downed)
            {
                p.OrbitT = 0f;
                p.OrbitN = 0;
                return;
            }
            p.OrbitT -= dt;
            if (p.OrbitT <= 0f)
            {
                ReleaseOrbit(p);
                return;
            }
            p.OrbitClock += dt;
            for (int i = 0; i < p.OrbitN; i++)
            {
                V2 b = OrbitBlade(p, i);
                EraseEnemyBullets(b, OrbitBladeR + 6f);
                foreach (var e in FoesInCircle(b, OrbitBladeR, by: p.Id))
                {
                    float last;
                    if ((p.OrbitCut.TryGetValue(e.Id, out last) && p.OrbitClock - last < OrbitCutGap))
                        continue;
                    p.OrbitCut[e.Id] = p.OrbitClock;
                    float dmg = FanDamage * p.Stats.DmgMult * NinjaHitMult(p.Id, Defs.KunaiShot, e);
                    HurtEnemy(e, dmg, p.Id);
                    ModHit(e, p.Id, dmg, Defs.KunaiShot, (e.Pos - p.Pos).Normalized());
                }
            }
        }

        /// Host: the orbit ends (time ran out, or Blade Fan was pressed again) and the kunai fly out from where they are, the old Blade Fan's ring.
        void ReleaseOrbit(Player p)
        {
            int n = p.OrbitN;
            float el = OrbitTime - Math.Max(0f, p.OrbitT);
            p.OrbitT = 0f;
            p.OrbitN = 0;
            if (n <= 0)
                return;
            shotSfx = Sfx.None;  // (the volley's one NinjaFanBurst below)
            for (int i = 0; i < n; i++)
            {
                V2 from = OrbitBladeAt(p, i, el), d = (from - p.Pos).Normalized();
                if (d.IsZero)
                    d = V2.FromAngle(MathX.Tau * i / n);
                SpawnBullet(Defs.KunaiShot, from, d * 600f, 0f, 0.7f, FanDamage * p.Stats.DmgMult, p.Id).Pierce += 1;
            }
            shotSfx = null;
            Sounds.Add(Sfx.NinjaFanBurst);
        }

        /// True if this slot is a Blade Fan that is circling you now: pressing it throws the kunai instead of casting again.
        public bool OrbitRelease(Player p, int slot) => p.Slots[slot].Id == AbilityId.BladeFan && p.OrbitT > 0f;
    }
}
