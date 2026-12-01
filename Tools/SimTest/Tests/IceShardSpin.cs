using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

static partial class Program
{
    /// Ice Shards' Shard Spin (Core/IceShardSpin.cs): held Alt spins the orbit as a contact ring; it hurts and chills what
    /// touches it, not what stands outside, the shards stay instead of launching, the guest sees it, and letting go ends it.
    static void IceShardSpinTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Frost", Role.Dps, 2, 0, Kit.Elementalist);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Check(me.Weapon.Id == WeaponId.IceShards, "the Elementalist DPS's third key is Ice Shards (" + me.Weapon.Id + ")");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        V2 from = new V2(400f, 450f);
        Func<V2, Enemy> Dummy = at =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        Action<float, bool> Step = (secs, alt) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                me.Pos = from; queue.Clear();
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = from + new V2(200f, 0f), WeaponAction = alt } : new PlayerInput()); }
            }
        };
        queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear();
        Dummy(from + new V2(-370f, 300f));  // (far off: keeps the wave going)
        var touching = Dummy(from + new V2(Game.SpinR, 0f));
        var outside = Dummy(from + new V2(0f, -(Game.SpinR + Game.SpinShardR + touching.Radius + 40f)));
        me.Orbiters = 6;
        Step(1f, true);
        bool spinning = me.ShardSpin, seen = client.Game.Players[1].ShardSpin;
        float cut = touching.MaxHp - touching.Hp, missed = outside.MaxHp - outside.Hp;
        float want = me.Weapon.Damage * me.Stats.DmgMult * 6 * Game.SpinHitsPerShard;
        Console.WriteLine("  shard spin: on {0} (guest sees {1}); in 1 s the touching enemy took {2:0} (about {3:0} a second), the one outside {4:0}; {5} shards still in orbit; chilled {6}",
            spinning, seen, cut, want, missed, me.Orbiters, touching.IceSlowT > 0f);
        Check(spinning && seen, "held Alt spins the shards, and the guest sees it");
        Check(cut > want * 0.8f && cut < want * 1.2f && missed == 0f, "the ring cuts what touches it (6 shards' worth a second), not what stands outside");
        Check(me.Orbiters == 6 && touching.IceSlowT > 0f, "spinning shards stay in the ring instead of launching, and chill what they cut");
        Step(0.5f, false);
        Check(!me.ShardSpin && !client.Game.Players[1].ShardSpin, "letting go of Alt ends the spin");
        // Boarding a Trojan Horse (or the Literal Tank) mid-spin: the let-go never reaches the host (HostWeaponDash returns
        // early while riding), so the spin ends on boarding instead of cutting from inside and blocking the next launch.
        Step(0.3f, true);
        bool before = me.ShardSpin;
        me.HorseId = 999;  // (aboard: HostWeaponDash drops the let-go)
        typeof(Game).GetMethod("TickShardSpin", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(g, new object[] { dt });
        bool riding = Game.Riding(me), spinRiding = me.ShardSpin;
        me.HorseId = 0;
        Console.WriteLine("  shard spin before boarding {0}, aboard {1} (riding {2})", before, spinRiding, riding);
        Check(before && riding && !spinRiding, "boarding a ride or tank ends the spin");
        host.Leave(""); client.Leave("");
    }
}
