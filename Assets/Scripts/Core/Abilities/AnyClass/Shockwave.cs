using System;
using System.Collections.Generic;

namespace Arena
{
    /// Shockwave (the universal very rare ability), look "Quake" of the card ability rework (Docs/CardAbilityRework.md). You leap (ShockwaveLeap s,
    /// untouchable) and punch the floor: that sends one `FxKind.Shockwave` and starts a wave at your feet: its front runs out to ShockwaveRange (ShockwaveCapRange mastered)
    /// in ShockwaveSweep s, fast then slowing (`ShockwaveR`). Enemy bullets vanish as the front reaches them; each enemy it reaches
    /// takes ShockwaveDamage once and is shoved ShockwaveKnock px straight away from where you landed (Heavies ShockwaveHeavyKnock,
    /// bosses not at all: they and the Heavies rock back on their heels, RockBack.cs). Every screen draws the wave from the effect's age (Game/ShockwaveLook.cs).
    public partial class Game
    {
        /// Its entry (SoldierAbilities, Soldier.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef ShockwaveDef() => new AbilityDef
        {
            Id = AbilityId.Shockwave, Instant = true,
            Name = "Shockwave", Cooldown = 14f, Desc = "Leap and punch the floor: the shockwave erases bullets and shoves enemies back.",
            Capstone = "The wave runs out 300 px.",
            Bot = b => b.Danger,
        };

        public const float ShockwaveRange = 230f;  // (public: the preview places its scene by it)
        const float ShockwaveDamage = 60f;
        public const float ShockwaveLeap = 0.3f, ShockwaveSweep = 0.42f, ShockwaveKnock = 120f, ShockwaveHeavyKnock = 50f, ShockwaveCapRange = 300f;
        public const float ShockwaveFxTime = 1.6f;  // the wave, then the scorch and dust settling
        public static readonly Rgba ShockwaveColor = new Rgba(1f, 0.64f, 0.36f);

        class ShockRun
        {
            public V2 Pos;
            public int Owner;
            public float Age = -ShockwaveLeap, Range, Dmg;  // (below 0: still up in its leap)
            public readonly HashSet<int> Hit = new HashSet<int>();
        }
        readonly List<ShockRun> shockRuns = new List<ShockRun>();

        /// How far a wave reaching `range` has gone `age` seconds after the cast (ease out).
        public static float ShockwaveR(float age, float range)
        {
            if (age <= 0f)
                return 0f;
            float u = Math.Min(1f, age / ShockwaveSweep);
            return range * (1f - (float)Math.Pow(1f - u, 3f));
        }

        /// The cast (inside BeginCast/EndCast): the wave's hits land after the cast is over, so its mastery power goes into
        /// its damage now, and its mastery XP counts what is in reach now (each enemy, and a hit per 5 enemy shots).
        void CastShockwave(Player p, bool cap, float dmg)
        {
            float range = cap ? ShockwaveCapRange : ShockwaveRange;
            shockRuns.Add(new ShockRun { Pos = p.Pos, Owner = p.Id, Range = range, Dmg = dmg * castPower });
            p.InvulnT = Math.Max(p.InvulnT, ShockwaveLeap + 0.1f);  // nothing touches you up there
            int shots = 0;
            foreach (var b in Bullets.Values)
                if (Defs.IsEnemyShot(b.Kind) && b.Pos.CloserThan(p.Pos, range))
                    shots++;
            foreach (var e in Enemies.Values)
                if (Targetable(e) && e.Pos.DistanceTo(p.Pos) - e.Radius <= range)
                    castHits++;
            castHits += (shots + 4) / 5;
        }

        /// Host, every tick: the fronts move out, erasing bullets and hitting what they reach.
        void TickShockwaves(float dt)
        {
            for (int i = shockRuns.Count - 1; i >= 0; i--)
            {
                var w = shockRuns[i];
                bool up = w.Age < 0f;
                w.Age += dt;
                if (w.Age < 0f)
                    continue;
                if (up)
                    ShockwaveLands(w);
                TickShockRun(w);
                if (w.Age >= ShockwaveSweep + 0.05f)
                    shockRuns.RemoveAt(i);
            }
        }

        /// The leap comes down and the fist goes into the floor: the wave starts where you are now.
        void ShockwaveLands(ShockRun w)
        {
            w.Age = 0f;
            Player p;
            if (Players.TryGetValue(w.Owner, out p))
                w.Pos = p.Pos;
            BroadcastFx(FxKind.Shockwave, w.Pos, new V2(w.Owner, 0f), ShockwaveColor, w.Range, ShockwaveFxTime, Sfx.ShockwaveCast);
        }

        void TickShockRun(ShockRun w)
        {
            float r = Math.Max(24f, ShockwaveR(w.Age, w.Range));
            EraseEnemyBullets(w.Pos, r);
            var snap7 = SnapFoes(w.Owner);
            foreach (var e in snap7)
            {
                if (!Targetable(e) || w.Hit.Contains(e.Id))
                    continue;
                float d = e.Pos.DistanceTo(w.Pos);
                if (d - e.Radius > r)
                    continue;
                w.Hit.Add(e.Id);
                string was = CreditTo("ability:" + Upgrades.Ability(AbilityId.Shockwave).Name);  // (the session recording)
                HurtEnemy(e, w.Dmg, w.Owner);
                dmgSrc = was;
                if (e.Hp <= 0f)
                    continue;
                RockBack(e, AwayFrom(e.Pos, w.Pos, V2.FromAngle(e.Facing + MathX.Pi)) * ShockwaveKnock);  // (bosses and Heavies only)
                if (e.Def.IsBoss)
                    continue;
                ShoveFrom(e, w.Pos, Heavy(e) ? ShockwaveHeavyKnock : ShockwaveKnock);  // slides (Knock.cs)
            }
            Free(snap7);
        }
    }
}
