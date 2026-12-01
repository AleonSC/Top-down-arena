using System.Linq;
using System;
using Arena;

// Fixes from the November 2026 code audit: a strong slow ends on time under a weak one that is topped up every tick
// (Slows.cs), a piercing shot inside two overlapping enemies hits each once (Combat.cs PrevHit), a kill's coins carry
// all its gold (Coins.cs), Stop clears the per-run lists (RunReset.cs), the host ignores NaN input and resent dodges
// (GameNet.cs, Dodge.cs), and a run save cut short is refused (SaveData.cs).
static partial class Program
{
    static void AuditFixesTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
        var tickSlow = typeof(Game).GetMethod("TickSlow", flags);
        Action<Enemy, float> tick = (e, secs) => { for (int f = 0; f < secs / dt; f++) tickSlow.Invoke(null, new object[] { e, dt }); };

        // Slows: a freeze under Wet (0.2 s at 0.75, topped up every tick) ends after its 1 s, then the wet slow applies.
        var sg = new Game(new Session());
        var a = new Enemy();
        sg.Slow(a, 1f, 0.1f);
        for (int f = 0; f < 1.5f / dt; f++) { sg.Slow(a, 0.2f, 0.75f); tickSlow.Invoke(null, new object[] { a, dt }); }
        Check(Math.Abs(a.SlowMult - 0.75f) < 1e-4f, "a 1 s freeze under a topped-up weak slow ends on time (x" + a.SlowMult.ToString("0.00") + " at 1.5 s)");
        tick(a, 0.3f);
        Check(a.SlowMult == 1f && a.SlowT <= 0f, "...and the weak slow wears off when it stops being topped up");
        // A longer, weaker slow waits under a short, strong one.
        var b = new Enemy();
        sg.Slow(b, 3f, 0.5f);
        sg.Slow(b, 1f, 0.1f);
        Check(Math.Abs(b.SlowMult - 0.1f) < 1e-4f, "the stronger slow applies first");
        tick(b, 1.2f);
        Check(Math.Abs(b.SlowMult - 0.5f) < 1e-4f && b.SlowT > 1.5f, "then the longer, weaker one takes over for its remaining time");
        tick(b, 2f);
        Check(b.SlowMult == 1f, "...and ends");
        // The same slow again lasts the longer of the two; a weaker, shorter one changes nothing.
        var c = new Enemy();
        sg.Slow(c, 2f, 0.5f); sg.Slow(c, 1f, 0.5f); sg.Slow(c, 0.5f, 0.8f);
        Check(Math.Abs(c.SlowMult - 0.5f) < 1e-4f && Math.Abs(c.SlowT - 2f) < 1e-4f && c.SlowT2 <= 0f, "a repeated slow keeps the longer time; a weaker, shorter one is dropped");

        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 1 }, port, false, "Host", Role.Dps, 0, 0);
        var g = host.Game;
        host.StartMatch();
        for (int f = 0; f < 60 * 8 && g.State != MatchState.Fighting; f++) Step(host, dt);
        g.Bot = false;
        g.DevSetGod(1, true);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var spawnBullet = typeof(Game).GetMethod("SpawnBullet", flags);
        Func<V2, EnemyType, Enemy> make = (where, type) => { var e = (Enemy)spawn.Invoke(g, new object[] { type, where, 0f, 0, false }); e.Hp = e.MaxHp = 1e5f; e.SpawnT = 0f; return e; };

        // Piercing: a slow shot sitting inside two overlapping enemies hits each of them once.
        g.Enemies.Clear(); g.Bullets.Clear();
        var at = new V2(700f, 450f);
        var e1 = make(at, EnemyType.Brute); var e2 = make(at, EnemyType.Brute);
        var shot = (Bullet)spawnBullet.Invoke(g, new object[] { Defs.DpsShot, at, new V2(1f, 0f), 0f, 5f, 10f, 1, false, 0f });
        shot.Pierce = 5;
        var me = g.Players[1];
        me.Pos = new V2(200f, 200f);
        for (int f = 0; f < 0.3f / dt; f++)
        {
            e1.Pos = e2.Pos = at; e1.FrozenT = e2.FrozenT = 1f;
            host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(200f, 900f) });
        }
        Console.WriteLine("  audit: pierce damage {0:0} + {1:0}, pierce left {2}", e1.MaxHp - e1.Hp, e2.MaxHp - e2.Hp, shot.Pierce);
        Check(e1.Hp < e1.MaxHp && e2.Hp < e2.MaxHp && shot.Pierce == 3 && g.Bullets.ContainsKey(shot.Id), "a piercing shot inside two overlapping enemies hits each once, not by turns");

        // Network input: NaN or infinity from a client is ignored, not spread through the host's game.
        Func<V2, float, System.IO.BinaryReader> input = (pos, aim) =>
        {
            var ms = new System.IO.MemoryStream();
            var bw = new System.IO.BinaryWriter(ms);
            bw.Write(pos); bw.Write(aim); bw.Write(new V2(500f, 500f)); bw.Write(false); bw.Write(false); bw.Write(0f); bw.Write(0f); bw.Write(false); bw.Write((byte)0); bw.Write(false); bw.Write((byte)0); bw.Write(0f);  // ..., draw, release, focus, sprint, bot, steer, last snapshot applied (Msg.Input)
            ms.Position = 0;
            return new System.IO.BinaryReader(ms);
        };
        me.Pos = new V2(300f, 300f);
        g.OnInput(1, input(new V2(float.NaN, 10f), 0.5f));
        g.OnInput(1, input(new V2(400f, 400f), float.PositiveInfinity));
        Check(me.Pos.IsFinite && me.Pos.DistanceTo(new V2(300f, 300f)) < 0.01f && !float.IsInfinity(me.Aim), "input with NaN or infinity is ignored");
        g.OnInput(1, input(new V2(400f, 400f), 0.5f));
        Check(me.Pos.DistanceTo(new V2(400f, 400f)) < 0.01f, "...and good input still moves you");
        // A client's dodges: the host grants the invulnerability at most once per cooldown.
        Func<bool, System.IO.BinaryReader> dodgeMsg = free => { var ms = new System.IO.MemoryStream(); var bw = new System.IO.BinaryWriter(ms); bw.Write(V2.Zero); bw.Write(free); ms.Position = 0; return new System.IO.BinaryReader(ms); };
        me.InvulnT = 0f;
        g.OnDodge(1, dodgeMsg(false));
        bool first = me.InvulnT > 0f;
        me.InvulnT = 0f;
        g.OnDodge(1, dodgeMsg(false));
        Check(first && me.InvulnT == 0f, "a second dodge message inside the cooldown is ignored");
        g.OnDodge(1, dodgeMsg(true));
        bool freeIn = me.InvulnT > 0f;
        me.InvulnT = 0f;
        g.OnDodge(1, dodgeMsg(true));
        Check(freeIn && me.InvulnT == 0f, "one wall kick's free dodge gets in under the cooldown, a second doesn't");

        // Run saves: a save cut short (no end line) isn't loaded; old saves without one still are.
        var runText = "arena-run 2\nwave 3\nseat\nname Host\n";
        Check(RunSave.Parse(runText) == null && RunSave.Parse(runText + "end 1\n") != null && RunSave.Parse("arena-run 1\nwave 3\nseat\nname Host\n") != null,
            "a run save needs its end line (format 2); format 1 saves load without it");

        // Coins: a boss kill's coins add up to all its gold (at most 6 coins, the last one carries the rest).
        var drop = typeof(Game).GetMethod("DropCoins", flags);
        g.Coins.Clear();
        var boss = new Enemy { Def = Defs.Get(EnemyType.Warden), Pos = at };
        drop.Invoke(g, new object[] { boss });
        int owners = Math.Max(1, g.Players.Count);
        int gold = g.Coins.Values.Sum(k => k.Value), coins = g.Coins.Count;
        int want = owners * ((int)Math.Round(boss.Def.Xp * Game.VectorsPerXp) + Game.VectorDropBig);  // (and a boss always drops a big bonus pickup)
        Console.WriteLine("  audit: boss drops {0} vectors in {1} pickups (want {2})", gold, coins, want);
        Check(gold == want && coins <= owners * (Game.MaxCoinsPerKill + 1), "a boss kill drops all its vectors in at most 6 pickups (+ its big bonus one) for each player");

        // Stop clears the per-run lists (a stale entry keyed by enemy id would land on the next run's enemies).
        var steer = typeof(Game).GetField("steerMem", flags);
        var stars = typeof(Game).GetField("stuckStars", flags);
        g.Stop();
        Check(((System.Collections.ICollection)steer.GetValue(g)).Count == 0 && ((System.Collections.ICollection)stars.GetValue(g)).Count == 0 && g.Ink.Count == 0, "Stop clears the per-run lists (steering, stuck stars, ink)");
        host.Leave("");
    }
}
