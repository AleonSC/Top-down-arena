using System.Linq;
using System;
using Arena;

// An ability's shots: their own sound (Combat.cs shotSfx), never the shooter's weapon sound, on the host and on clients (Msg.Spawn).
static partial class Program
{
    static void AbilityShotSoundsTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawnBullet = typeof(Game).GetMethod("SpawnBullet", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Solo", Role.Healer, 0, 0, Kit.Soldier);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        var weapon = me.Weapon.Sound;
        Check(weapon != Sfx.PillMortarToss, "the shooter's weapon has a sound of its own (" + weapon + ")");

        // An ability's shot with its own sound.
        g.Sounds.Clear(); client.Game.Sounds.Clear();
        g.shotSfx = Sfx.PillMortarToss;
        spawnBullet.Invoke(g, new object[] { Defs.DpsShot, me.Pos, new V2(300f, 0f), 0f, 1f, 1f, me.Id, false, 0f });
        g.shotSfx = null;
        Check(g.Sounds.Any(c => c.Sfx == Sfx.PillMortarToss) && !g.Sounds.Any(c => c.Sfx == weapon), "the host hears the ability shot's own sound, not the weapon's");
        var heard = clientHeard;  // (Program.cs Step: every sound the client's game raised)
        heard.Clear();
        Run(s, dt, 0.3f);
        Check(heard.Contains(Sfx.PillMortarToss) && !heard.Contains(weapon),
            "and so does the client (the sound rides in Msg.Spawn)");

        // A silent ability shot stays silent everywhere; a plain weapon shot still plays the weapon's sound.
        g.Sounds.Clear(); client.Game.Sounds.Clear(); heard.Clear();
        g.shotSfx = Sfx.None;
        spawnBullet.Invoke(g, new object[] { Defs.DpsShot, me.Pos, new V2(300f, 0f), 0f, 1f, 1f, me.Id, false, 0f });
        g.shotSfx = null;
        spawnBullet.Invoke(g, new object[] { Defs.DpsShot, me.Pos, new V2(300f, 0f), 0f, 1f, 1f, me.Id, false, 0f });
        heard.Clear();
        Run(s, dt, 0.3f);
        int weaponHeard = heard.Count(x => x == weapon);
        Check(weaponHeard == 1, "a silent ability shot plays nothing on the client, a plain shot its weapon sound (" + weaponHeard + " weapon sounds)");
    }
}
