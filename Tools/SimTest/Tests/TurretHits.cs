using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arena;

// Room turret hits (Core/RoomTurretStandIn.cs, owner Dec 5): each map turret has a hidden stand-in enemy, so every weapon that
// can hurt an enemy hurts a turret too, with no turret code of its own. This fires every weapon (fire and Alt) at a turret and
// fails on any that leaves it whole: a new weapon that can't hit turrets is caught here. Also: the stand-in holds no wave,
// draws no kill, stays pinned, takes no heals, and its death wrecks the turret on both screens.
static partial class Program
{
    /// Weapons that deal no damage to enemies at all (nothing for a turret to take).
    static readonly HashSet<WeaponId> TurretHitsExempt = new HashSet<WeaponId> { WeaponId.OutOfAmmo };

    static void TurretHitsTest(float dt)
    {
        int port = nextPort++;
        var host = new Session();
        host.Host(port, "Host", Role.Dps);
        var client = new Session();
        client.Join("127.0.0.1", port, "Friend", Role.Tank);
        WaitForLobby(host, client);
        PollBoth(host, client, 80);
        client.StartHangout();
        WaitForPractice(host, client, dt);
        var both = new[] { host, client };
        Run(both, dt, 1f);
        var g = host.Game;
        var cg = client.Game;
        var me = g.Me;
        var them = g.Players[cg.MyId];
        var F = BindingFlags.NonPublic | BindingFlags.Instance;
        var clearWrecks = typeof(Game).GetMethod("ClearTrapWrecks", F);
        g.DevSetGod(me.Id, true);
        g.DevSetGod(them.Id, true);
        V2 mePos = new V2(500f, 450f), post0 = new V2(640f, 450f), post = post0;
        Action place = () =>
        {
            me.Pos = me.Disp = mePos;
            them.Pos = them.Disp = cg.Me.Pos = cg.Me.Disp = new V2(500f, 800f);  // (out of the line of fire)
        };
        Action tick = () =>
        {
            place();
            host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = post }); g.Update(dt);
            Step(client, dt);
        };
        Func<Enemy> standIn = () => g.Enemies.Values.FirstOrDefault(e => e.Type == EnemyType.RoomTurret);
        Func<bool> standing = () => g.RoomTrapList.Any(t => t.Kind == TrapKind.Turret && t.Pos.DistanceTo(post) < 1f);
        Action fresh = () =>
        {
            g.DevRemoveTrapAt(post);
            clearWrecks.Invoke(g, null);
            g.DevPlaceTrap(TrapKind.Turret, post, 0f);
            for (int i = 0; i < 3; i++) tick();
        };

        // The stand-in: one per turret, pinned, planted (no wave, no contact), at the turret's health.
        fresh();
        var s = standIn();
        Check(s != null && g.Enemies.Values.Count(e => e.Type == EnemyType.RoomTurret) == 1 && s.Pos.DistanceTo(post) < 1f, "a room turret has one stand-in enemy at its post");
        Check(Game.IsPlanted(EnemyType.RoomTurret) && !Game.IsTrap(EnemyType.RoomTurret) && Game.IsHidden(s) && g.Foes() == 0, "it is planted (holds no wave), a target, and drawn by the turret's own look");
        Check(cg.Enemies.Values.Count(e => e.Type == EnemyType.RoomTurret) == 1, "the friend's game has it too (their lock-ons find it)");
        s.Pos += new V2(60f, 0f);
        tick();
        Check(standIn().Pos.DistanceTo(post) < 1f, "pulled or shoved, it is put back on its post");
        float full = s.MaxHp;
        s.Hp = full * 0.5f;
        tick();
        Run(both, dt, 0.2f);
        Check(Math.Abs(g.TurretHpFrac(post) - 0.5f) < 0.02f && Math.Abs(cg.TurretHpFrac(post) - 0.5f) < 0.02f, "a hit on it is a hit on the turret: its bar on both screens (" + (cg.TurretHpFrac(post) * 100f).ToString("0") + "%)");
        standIn().Hp = full;
        tick();
        Check(Math.Abs(standIn().Hp - full * 0.5f) < 0.5f, "a heal on it is undone (turrets don't heal)");
        int score0 = g.Score;
        standIn().Hp = 0f;
        Run(both, dt, 0.3f);
        Check(!standing() && standIn() == null && g.Score == score0, "at zero it wrecks the turret, with no kill score");
        Check(!cg.RoomTrapList.Any(t => t.Kind == TrapKind.Turret && t.Pos.DistanceTo(post) < 1f), "and the friend's game loses the turret too");

        // Every weapon, fire and Alt, aimed at a turret: each one wears it down (at the first of these ranges that suits it:
        // a guard that keeps close, a charged lob that lands by its draw).
        var missed = new List<string>();
        string broke = null;
        int tried = 0;
        foreach (var w in Defs.Weapons)
        {
            if (TurretHitsExempt.Contains(w.Id))
                continue;
            tried++;
            me.Weapon = w;
            bool hit = false;
            foreach (float range in new[] { 140f, 70f, 300f })
            {
                g.DevRemoveTrapAt(post);
                post = mePos + new V2(range, 0f);
                fresh();
                try
                {
                    for (int f = 0; f < 240 && !hit; f++)
                    {
                        place();
                        host.Poll(); g.FixedStep(dt, new PlayerInput { Fire = f % 60 < 45, WeaponAction = f % 30 == 5, AimAt = post }); g.Update(dt);
                        Step(client, dt);
                        var si = standIn();
                        hit = !standing() || si != null && si.Hp < si.MaxHp - 0.01f;
                    }
                }
                catch (Exception ex) { broke = w.Name + ": " + ex.GetType().Name + " " + ex.Message; break; }
                g.Bullets.Clear(); g.Minions.Clear(); g.Zones.Clear();
                if (hit || broke != null)
                    break;
            }
            if (broke != null)
                break;
            if (!hit)
                missed.Add(w.Name);
        }
        Check(broke == null, "every weapon fires at a turret without breaking" + (broke != null ? " (" + broke + ")" : ""));
        Check(missed.Count == 0, "every weapon that hurts enemies wears down a room turret (" + (tried - missed.Count) + "/" + tried + (missed.Count > 0 ? "; missed: " + string.Join(", ", missed) : "") + ")");
        g.DevRemoveTrapAt(post);
        post = post0;
        tick();
        Check(standIn() == null, "a turret taken away takes its stand-in with it");
    }
}
