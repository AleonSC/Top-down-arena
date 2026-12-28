using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The loadout preview's dummies fight (Showcase.cs): Grunts on their spots that turn, wind up and fire like a run's.
static partial class Program
{
    static void ShowcaseFightTest(float dt)
    {
        // What the dummies do over `secs`: each volley's shooter and time, how many shots it had, whether a wind-up came right before it.
        Func<Showcase, float, List<Tuple<int, float, int, bool>>> watch = (sc, secs) =>
        {
            var seen = new HashSet<int>(sc.Game.Bullets.Keys);
            var wound = new Dictionary<int, float>();
            var found = new List<Tuple<int, float, int, bool>>();
            for (int f = 0; f < (int)(secs / dt); f++)
            {
                sc.Step(dt);
                float t = f * dt;
                foreach (var by in sc.Game.Bullets.Values.Where(b => Defs.IsEnemyShot(b.Kind) && b.ShooterId != 0 && seen.Add(b.Id)).ToList().GroupBy(b => b.ShooterId))
                {
                    float at;
                    found.Add(Tuple.Create(by.Key, t, by.Count(), wound.TryGetValue(by.Key, out at) && t - at < 0.1f));
                }
                foreach (var e in sc.Game.Enemies.Values)
                    if (e.Winding)
                        wound[e.Id] = t;
            }
            return found;
        };

        {
            var sc = new Showcase();
            sc.Show(Role.Dps, Kit.Soldier, 0, Upgrades.FirstAbility(Role.Dps, Kit.Soldier, 0), false);
            int facing = 0, looked = 0, near = 0;
            var last = new Dictionary<int, V2>();
            var spread = new List<float>();
            for (int f = 0; f < (int)(15f / dt); f++)
            {
                sc.Step(dt);
                foreach (var e in sc.Game.Enemies.Values.Where(e => e.SpawnT <= 0f))
                {
                    looked++;
                    if (Math.Abs(MathX.WrapPi((sc.Me.Pos - e.Pos).Angle - e.Facing)) < 0.06f) facing++;
                }
                var now = sc.Game.Bullets.Values.Where(b => Defs.IsEnemyShot(b.Kind)).ToList();
                foreach (var by in now.Where(b => !last.ContainsKey(b.Id)).GroupBy(b => b.ShooterId).Where(g => g.Count() == 3))
                {
                    var a = by.OrderBy(b => b.Id).Select(b => b.Vel.Angle).ToList();
                    spread.Add(Math.Abs(MathX.WrapPi(a[2] - a[0])));
                }
                foreach (var gone in last.Where(k => now.All(b => b.Id != k.Key)))
                    if (gone.Value.DistanceTo(sc.Me.Pos) < 40f) near++;
                last = now.ToDictionary(b => b.Id, b => b.Pos);
            }
            float hp = sc.Me.Hp / sc.Me.MaxHp;
            sc.Stop();
            Console.WriteLine("  showcase fight: facing you {0} of {1} ticks, {2} spreads, {3} shots stopped at you", facing, looked, spread.Count, near);
            Check(looked > 0 && facing >= looked * 0.98f, "the preview's dummies face you");
            Check(spread.Count >= 6 && spread.All(s => Math.Abs(s - 0.44f) < 0.02f), "they fire the Grunt's three-shot spread");
            Check(near >= 3 && hp > 0.999f, "their shots reach you and hurt nobody");
        }

        {
            var sc = new Showcase();
            sc.Show(Role.Dps, Kit.Soldier, 0, Upgrades.FirstAbility(Role.Dps, Kit.Soldier, 0), true);  // (an ability demo: nobody dies to your gun)
            sc.Idle = false;
            watch(sc, 2f);
            var v = watch(sc, 12f);
            float gap = 0f;
            for (int i = 1; i < v.Count; i++)
                gap = Math.Max(gap, v[i].Item2 - v[i - 1].Item2);
            Console.WriteLine("  showcase fight: {0} volleys in 12 s from {1} dummies, longest gap {2:0.00} s, {3} after a wind-up", v.Count, v.Select(k => k.Item1).Distinct().Count(), gap, v.Count(k => k.Item4));
            Check(v.Count >= 12 && gap < 2f, "they keep firing in turn, with no long rest");
            Check(v.All(k => k.Item4), "every volley comes right after a wind-up");
            sc.Idle = true;
            watch(sc, 0.1f);
            var held = watch(sc, 6f);
            bool wind = sc.Game.Enemies.Values.Any(e => e.Winding);
            Check(held.Count == 0 && !wind, "IDLE: they hold their fire");
            sc.Idle = false;
            Check(watch(sc, 4f).Count > 0, "IDLE off: they fire again");
            sc.Stop();
        }

        // The two demos that answer hits: the volleys come faster while they're up, wind-ups and all, and they do answer.
        foreach (var id in new[] { AbilityId.LightningRod, AbilityId.JuggernautSuit })
        {
            var found = false;
            foreach (Kit kit in Enum.GetValues(typeof(Kit)))
                for (int pick = 0; pick < 2 && !found; pick++)
                {
                    if (Upgrades.UltGap(Role.Tank, kit) || Upgrades.Ultimate(Role.Tank, Upgrades.UltKitOf(Role.Tank, kit, pick), pick) != id)
                        continue;
                    found = true;
                    var sc = new Showcase();
                    sc.Show(Role.Tank, kit, 0, Upgrades.FirstAbility(Role.Tank, kit, 0), true, true, pick);
                    var before = watch(sc, 1.2f);
                    for (int f = 0; f < 60 && !(sc.Me.RodT > 0f || sc.Me.JuggT > 0f); f++) sc.Step(dt);
                    var v = watch(sc, 5f);
                    int answers = id == AbilityId.LightningRod ? sc.Game.Enemies.Values.Count(e => e.Hp < e.MaxHp - 0.5f) : sc.Me.JuggShards;
                    Console.WriteLine("  showcase fight: {0}: {1} volleys in 5 s, {2} after a wind-up, answers {3}", id, v.Count, v.Count(k => k.Item4), answers);
                    Check(v.Count >= 9 && v.All(k => k.Item4), id + "'s demo: the dummies fire faster, wind-ups and all");
                    Check(answers > 0, id + "'s demo: their hits are answered");
                    sc.Stop();
                }
            Check(found, id + " is a tank's ultimate");
        }
    }
}
