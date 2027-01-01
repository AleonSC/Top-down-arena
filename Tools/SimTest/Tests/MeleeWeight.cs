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
        foreach (var id in new[] { WeaponId.TwinBlades, WeaponId.Greatsword, WeaponId.Lance, WeaponId.Katana })
            Check(Cues(Defs.WeaponOf(id), true, 2f, 1f, false)[0].Count == 0, id + " has its own feel and sends none");
        foreach (var id in new[] { WeaponId.Vowguard, WeaponId.TwinTessen, WeaponId.Nunchaku, WeaponId.BloodLash, WeaponId.BloodBlast, WeaponId.BoneGuard, WeaponId.VectorBlade, WeaponId.BulwarkBarrier })
            Check(Game.LightMeleeFeel(id) && Game.PlainMeleeFeel(id), id + " hits with a light weight");
        // The shove goes by the weapon's size: one normal hit of each, on something light.
        var big = new[] { WeaponId.Nodachi }; var medium = new[] { WeaponId.Lightbringer }; var small = new[] { WeaponId.TwinBlades };
        foreach (var id in big.Concat(medium).Concat(small))
        {
            float want = big.Contains(id) ? 26f : medium.Contains(id) ? 18f : 10f, far = MeleeShove(id, dt);
            Check(Math.Abs(far - want) < 2f && Game.MeleeKnockBy(id) == want, id + ": a normal hit shoves " + want + " px (" + far.ToString("0.0") + ")");
        }
        Check(Math.Abs(MeleeShove(WeaponId.Halberd, dt) - 9f) < 1.5f, "the Halberd's moves have their own: its Sweep shoves 9 px");
        Check(Math.Abs(MeleeShove(WeaponId.Rapier, dt) - 6f) < 1.5f, "so do the Rapier's: its Thrust shoves 6 px");
        float first = BoMotion.River[0].Hits[0].Push;
        Check(Math.Abs(MeleeShove(WeaponId.BoStaff, dt) - first) < 1.5f && Game.MeleeKnockBy(WeaponId.BoStaff) == 18f, "and the Bo Staff's: Twin Tap's first shoves " + first + " px");
        Check(MeleeShove(WeaponId.TwinTessen, dt) == 0f && TessenMotion.Of(TessenMotion.Unfurl).Hits.Last().Knock == 26f, "the Twin Tessen's first cut doesn't shove: the Great Unfurl's last does");
        // The bite: heard only when the swing lands, once for a sweep that lands in steps.
        foreach (var id in new[] { WeaponId.Halberd, WeaponId.Quarterstaff, WeaponId.Rapier, WeaponId.TwinTessen, WeaponId.BloodLash, WeaponId.BearTotem })
        {
            int hit = MeleeBites(id, true, dt), miss = MeleeBites(id, false, dt);
            Check(hit > 0 && hit <= 40 && miss == 0, id + ": a hit sounds like one (" + hit + " bites in 3 s, " + miss + " at nothing)");
        }
    }

    /// How far the weapon's first hit shoves a Grunt.
    static float MeleeShove(WeaponId id, float dt)
    {
        var w = Defs.WeaponOf(id);
        var s = new Session { StartWave = 1 };
        s.HostOffline(w.Role, w.Kit, 0, 0);
        var g = s.Game;
        g.HostStart();
        g.Bot = false;
        var me = g.Me;
        me.Kit = w.Kit; me.Role = w.Role; me.Def = Defs.Get(w.Role); me.Weapon = w;
        g.Props.Clear(); g.Layout = LayoutId.Open; g.RoomsUp = false;
        V2 from = new V2(640f, 380f), at = from + new V2(60f, 0f);
        g.Enemies.Clear();
        var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            .Invoke(g, new object[] { EnemyType.Grunt, at, 0f, 0, false });
        e.Hp = e.MaxHp = 1e6f; e.SpawnT = 0f; e.FrozenT = 99f;
        bool hit = false; int after = 0;
        for (int f = 0; f < 2f / dt && after < 0.3f / dt; f++)
        {
            g.State = MatchState.Fighting;
            foreach (int k in g.Enemies.Keys.ToList())
                if (g.Enemies[k] != e)
                    g.Enemies.Remove(k);
            e.FireT = 99f; me.Pos = from; me.Hp = me.MaxHp = 500f;
            if (hit) { after++; g.Bullets.Clear(); ((List<Swing>)typeof(Game).GetField("pendingSwings", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(g)).Clear(); }  // (that hit alone)
            g.FixedStep(dt, new PlayerInput { Fire = !hit, AimAt = new V2(900f, 380f) });
            hit |= e.Hp < e.MaxHp;
        }
        return e.Pos.DistanceTo(at);
    }

    /// How many times the weapon's bite is heard in 3 s of held Fire, at a dummy or at nothing.
    static int MeleeBites(WeaponId id, bool foe, float dt)
    {
        var w = Defs.WeaponOf(id);
        var s = new Session { StartWave = 1 };
        s.HostOffline(w.Role, w.Kit, 0, 0);
        var g = s.Game;
        g.HostStart();
        g.Bot = false;
        var me = g.Me;
        me.Kit = w.Kit; me.Role = w.Role; me.Def = Defs.Get(w.Role); me.Weapon = w;
        g.Props.Clear(); g.Layout = LayoutId.Open; g.RoomsUp = false;
        V2 from = new V2(640f, 380f), at = from + new V2(55f, 0f);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        g.Enemies.Clear();
        var e = foe ? (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false }) : null;
        int n = 0;
        for (int f = 0; f < 3f / dt; f++)
        {
            g.State = MatchState.Fighting;
            foreach (int k in g.Enemies.Keys.ToList())
                if (g.Enemies[k] != e)
                    g.Enemies.Remove(k);
            if (e != null)
            {
                e.Hp = e.MaxHp = 1e6f; e.SpawnT = 0f; e.FireT = 99f; e.Pos = at;
            }
            me.Pos = from; me.Hp = me.MaxHp = 500f;
            g.Sounds.Clear();
            g.FixedStep(dt, new PlayerInput { Fire = true, AimAt = at });
            n += g.Sounds.Count(c => c.Sfx == Game.MeleeBite(id));
        }
        return n;
    }

    /// Every weapon with an Alt (WeaponDef.BotAlt) says so in its lobby text.
    static void AltTextTest()
    {
        var silent = Defs.Weapons.Where(w => w.BotAlt != null && (w.Desc ?? "").IndexOf("Alternative Fire:", StringComparison.Ordinal) < 0).Select(w => w.Name).ToList();
        Check(silent.Count == 0, "every weapon with an Alt describes it (" + (silent.Count == 0 ? "all" : string.Join(", ", silent)) + ")");
    }
}
