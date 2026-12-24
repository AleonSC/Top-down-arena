using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The weight of a melee hit (Core/MeleeHit.cs MeleeWeightCue): the hit-pause and shake of the melee weapons without a hit cue of their own.
static partial class Program
{
    /// Every weapon in PlainMeleeFeel sends its cue when it hits, with a weight in range, on the attacker's own screen and a
    /// client's; swinging at nothing sends none; damage upgrades don't make it heavier; a finisher weighs more than a quick
    /// cut; a held whirl (Heart Flail) sends the kick-only kind. No other weapon sends one.
    static void MeleeWeightTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var queueField = typeof(Game).GetField("spawnQueue", flags);

        // Fire at a dummy (or at nothing) for `secs`; the cues that came, on the attacker's screen and the friend's.
        Func<WeaponDef, bool, float, float, bool, List<float>[]> Cues = (w, foe, secs, dmgMult, tap) =>
        {
            int port = nextPort++;
            var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Swing", w.Role, w.Choice, 0, w.Kit);
            var client = JoinAs(port, false, "Friend", Role.Dps, 0, 0, Kit.Soldier);
            var s = new[] { host, client };
            WaitForGame(host, client, dt);
            var g = host.Game;
            g.Bot = client.Game.Bot = false;
            Run(s, dt, 6, () => g.State == MatchState.Fighting);
            var me = g.Players[1];
            Check(me.Weapon.Id == w.Id, w.Name + " is in hand (" + me.Weapon.Id + ")");
            g.DevSetGod(1, true); g.DevSetGod(2, true);
            var queue = (List<EnemyType>)queueField.GetValue(g);
            queue.Clear(); ClearSquads(g); g.Enemies.Clear(); g.Bullets.Clear();
            me.Stats.DmgMult *= dmgMult;
            V2 from = new V2(500f, 450f), at = from + new V2(w.Id == WeaponId.HeartFlail ? 100f : Math.Max(60f, w.Reach * 0.7f), 0f);
            var far = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, new V2(1500f, 80f), 0f, 0, false });  // keeps the wave going
            var near = foe ? (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false }) : null;
            var got = new[] { new List<float>(), new List<float>() };
            var seen = new HashSet<Effect>();
            for (int f = 0; f < secs / dt; f++)
            {
                queue.Clear();
                foreach (var e in new[] { far, near })
                    if (e != null)
                    {
                        e.Hp = e.MaxHp = 1e6f; e.SpawnT = 0f; e.FireT = 99f; e.DazeT = 1f;
                        e.Pos = e == near ? at : new V2(1500f, 80f);
                    }
                me.Pos = from; g.Players[2].Pos = new V2(150f, 820f);
                bool fire = !tap || f % 8 < 3;
                for (int i = 0; i < 2; i++)
                {
                    s[i].Poll();
                    s[i].Game.FixedStep(dt, i == 0 ? new PlayerInput { Fire = fire, AimAt = at } : new PlayerInput());
                    foreach (var fx in s[i].Game.Effects)
                        if (fx.Kind == FxKind.MeleeHit && (int)fx.Pos2.X == me.Id && seen.Add(fx))
                            got[i].Add(fx.Pos2.Y);
                }
            }
            host.Leave(""); client.Leave("");
            return got;
        };

        foreach (var w in Defs.Weapons.Where(w => Game.PlainMeleeFeel(w.Id)).GroupBy(w => w.Id).Select(x => x.First()))
        {
            bool tap = w.Id == WeaponId.HeartFlail;  // (held, it whirls)
            var hit = Cues(w, true, 5f, 1f, tap);
            Check(hit[0].Count > 0 && hit[0].All(x => x >= -1f && x <= 100f) && hit[0].Any(x => x >= 0f),
                w.Name + ": its hits send their weight (" + string.Join(" ", hit[0].Take(8)) + ")");
            Check(Math.Abs(hit[1].Count - hit[0].Count) <= 1, w.Name + ": and it reaches the other screen (" + hit[1].Count + " of " + hit[0].Count + ")");
        }
        var nod = Defs.WeaponOf(WeaponId.Nodachi);
        Check(Cues(nod, false, 3f, 1f, false)[0].Count == 0, "swinging at nothing sends no cue");
        var plain = Cues(nod, true, 5f, 1f, false)[0];
        var strong = Cues(nod, true, 5f, 3f, false)[0];
        Check(plain.Max() > plain.Min(), "a heavier move weighs more (" + plain.Min() + " to " + plain.Max() + ")");
        Check(strong.Max() == plain.Max() && strong.Min() == plain.Min(), "damage upgrades don't change the weight (" + strong.Min() + " to " + strong.Max() + ")");
        Check(Cues(Defs.WeaponOf(WeaponId.HeartFlail), true, 4f, 1f, false)[0].Any(x => x < 0f), "the Heart Flail's held whirl sends the kick-only kind");
        foreach (var id in new[] { WeaponId.TwinBlades, WeaponId.Lance, WeaponId.BulwarkBarrier })
            Check(Cues(Defs.WeaponOf(id), true, 2f, 1f, false)[0].Count == 0, id + " has its own feel and sends none");
    }

    /// Every weapon with an Alt (WeaponDef.BotAlt) says so in its lobby text.
    static void AltTextTest()
    {
        var silent = Defs.Weapons.Where(w => w.BotAlt != null && (w.Desc ?? "").IndexOf("Alternative Fire:", StringComparison.Ordinal) < 0).Select(w => w.Name).ToList();
        Check(silent.Count == 0, "every weapon with an Alt describes it (" + (silent.Count == 0 ? "all" : string.Join(", ", silent)) + ")");
    }
}
