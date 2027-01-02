using System;
using System.Collections.Generic;

namespace Arena
{
    /// Runic Array (DPS Arcanist's ultimate): a rune rift opens behind you and pours spectral blades on its own, each curving in on an enemy near
    /// your cursor. Mastered: it lasts longer.
    public partial class Game
    {
        /// Its entry (ArcanistAbilities, Arcanist.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef RunicArrayDef() => new AbilityDef
        {
            Id = AbilityId.RunicArray, Kit = Kit.Arcanist, Role = Role.Dps, Choice = AbilityDef.Ult, FillsGaps = true,
            Name = "Runic Array", Cooldown = 65f,
            Desc = "Open a rune rift behind you that pours homing blades at enemies near your cursor.",
            Capstone = "It lasts 9 s.",
        };

        const float ArrayTimeMastered = 9f;
        public const float ArrayTime = 6f, ArrayOpen = 0.45f, ArrayEvery = 0.1f, ArrayLock = 130f, ArrayShotDmg = 8f;
        public const float ArrayLaunch = 380f, ArrayTop = 1000f, ArrayShotLife = 1.6f, ArrayBehind = 50f, ArrayLift = 22f, ArrayRiftH = 46f;

        void CastRunicArray(Player p)
        {
            p.ArrayT = castMastered ? ArrayTimeMastered : ArrayTime;
            arrayRuns.Remove(p.Id);  // (a fresh rift opens again)
            BroadcastFx(FxKind.Ring, ArrayRift(p.Pos, p.Aim), new Rgba(0.78f, 0.62f, 1f), ArrayRiftH + 20f, 0.4f, Sfx.RunicArrayOpen);
        }

        /// The middle of Runic Array's rift: behind `pos` facing `aim`, lifted a little (the look draws it here too).
        public static V2 ArrayRift(V2 pos, float aim) => pos - V2.FromAngle(aim) * ArrayBehind + new V2(0f, -ArrayLift);

        class ArrayRun { public float Since, Next; public int N; }
        readonly Dictionary<int, ArrayRun> arrayRuns = new Dictionary<int, ArrayRun>();

        /// Host, from TickArcanist: after ArrayOpen the rift lets out a blade every ArrayEvery, each to the next enemy near the
        /// cursor in turn (nearest first); with none there it flies straight at the cursor.
        void TickArray(Player p, float dt)
        {
            ArrayRun run;
            if (p.ArrayT <= 0f || p.Downed)
            {
                arrayRuns.Remove(p.Id);
                return;
            }
            if (!arrayRuns.TryGetValue(p.Id, out run))
                arrayRuns[p.Id] = run = new ArrayRun { Next = ArrayOpen };
            run.Since += dt;
            while (run.Since >= run.Next && p.ArrayT > 0.25f)
            {
                run.Next += ArrayEvery;
                ArrayBlade(p, run.N++);
            }
        }

        readonly List<Enemy> arrayMarks = new List<Enemy>();

        void ArrayBlade(Player p, int n)
        {
            arrayMarks.Clear();
            foreach (var e in AllFoes(by: p.Id))
                if (Targetable(e) && e.Pos.CloserThan(p.AimAt, ArrayLock + e.Radius))
                    arrayMarks.Add(e);
            arrayMarks.Sort((x, y) => x.Pos.DistanceTo(p.AimAt).CompareTo(y.Pos.DistanceTo(p.AimAt)));
            float side = n % 2 == 0 ? -1f : 1f;
            V2 rift = ArrayRift(p.Pos, p.Aim);
            V2 from = rift + new V2(0f, ((n * 7) % 9 / 4f - 1f) * ArrayRiftH * 0.7f);  // up and down the rift's height
            V2 f = V2.FromAngle(p.Aim), s = new V2(-f.Y, f.X) * side;
            float dmg = ArrayShotDmg * p.Stats.DmgMult;
            if (arrayMarks.Count == 0)
            {
                V2 to = p.AimAt - from;
                shotSfx = Sfx.RunicArrayBlade;
                SpawnBullet(Defs.SpectralBlade, from, (to.Length > 1f ? to.Normalized() : f) * ArrayTop, 0f, ArrayShotLife * 0.6f, dmg, p.Id);
                shotSfx = null;
                return;
            }
            shotSfx = Sfx.RunicArrayBlade;
            var b = SpawnBullet(Defs.SpectralBlade, from, (f * 0.4f + s).Normalized() * ArrayLaunch, 0f, ArrayShotLife, dmg, p.Id);
            shotSfx = null;
            b.HomeOn = arrayMarks[n % arrayMarks.Count].Id;
            b.Homing = 0f;
            b.ArrayBlade = true;
            b.Pulled = true;  // the host sends its course
        }

        /// Host, from MoveBullets: a rift blade curves in on its enemy, turning harder and speeding up as it goes. If that one
        /// dies first it takes the nearest other within ArrayLock x 2; with none it flies on straight.
        void SteerArrayBlade(Bullet b, float dt)
        {
            Enemy e;
            if (!TryFoe(b.HomeOn, out e) || !Targetable(e))
            {
                e = null;
                float bestD = ArrayLock * 2f;
                foreach (var o in AllFoes(by: b.Owner))
                {
                    float d = o.Pos.DistanceTo(b.Pos);
                    if (Targetable(o) && d < bestD)
                    {
                        bestD = d;
                        e = o;
                    }
                }
                b.HomeOn = e != null ? e.Id : 0;
                if (e == null)
                {
                    b.ArrayBlade = false;
                    return;
                }
            }
            float age = b.Life0 - b.Life;
            float have = b.Vel.Angle, diff = MathX.WrapPi((e.Pos - b.Pos).Angle - have);
            float speed = Math.Min(ArrayTop, b.Vel.Length + dt * 1500f);
            b.Vel = V2.FromAngle(have + diff * Math.Min(1f, dt * (3f + age * 16f))) * speed;
        }
    }
}
