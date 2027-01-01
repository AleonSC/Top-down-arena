using System.Linq;
using System;
using System.Collections.Generic;
using System.Threading;
using Arena;

// Living Bolt (LivingBolt.cs): key 1 of the DPS Elementalist's Ultimate row reaching the run and a save; the channel (rooted, no hop);
// a click with nobody there zips to the cursor (260 px at most), shocking who's on the path; Fire held ricochets between enemies at the
// cursor, and off a lone one and back; it grows; the weapon put away; the end (the pull, the slam, the small balls), on time or by the
// key again; going down; mastered; a client's hops reaching the host; the bot's rule.
static partial class Program
{
    static void LivingBoltTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var hostAbility = typeof(Game).GetMethod("HostAbility", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var masteredField = typeof(Game).GetField("castMastered", flags);

        // --- The lobby: key 1 of the DPS Elementalist's Ultimate row -----------------------------------------------------
        var def = Upgrades.Ability(AbilityId.LivingBolt);
        Check(def.Name == "Living Bolt" && def.Cooldown == 80f && def.Choice == AbilityDef.Ult && def.UltKey == 1 && def.Role == Role.Dps && def.Kit == Kit.Elementalist,
            "Living Bolt is the DPS Elementalist's ultimate on key 1, 80 s");
        Check(Upgrades.Ultimate(Role.Dps, Kit.Elementalist, 1) == AbilityId.LivingBolt && Upgrades.Ultimate(Role.Dps, Kit.Elementalist) == AbilityId.BulletRain
            && Upgrades.Ultimate(Role.Tank, Kit.Elementalist, 1) == AbilityId.LightningRod,
            "key 1 is Living Bolt; Bullet Rain stays the default; the tank's key 1 is still Lightning Rod");
        Check(Upgrades.ClampUlt(Role.Dps, Kit.Elementalist, 1) == 1 && Content.UltFallsBack(3) && Content.UltFallsBack(1),
            "key 1 is the DPS's; other keys and roles fall back to the default");

        int port = nextPort++;
        var host = new Session { AutoStart = 3, StartWave = 3 };
        host.Host(port, "Volt", Role.Dps, 0, 0, Kit.Elementalist, 0, 1);
        var client = new Session();
        client.Join("127.0.0.1", port, "Friend", Role.Dps, 0, 0, Kit.Elementalist, 0, 1);
        var s = new[] { host, client };
        Run(s, dt, 3, () => host.Lobby.Count == 2 && client.Lobby.Count == 2 && !host.Game.Running);
        int cid = host.Lobby.Values.First(e => e.Id != 1).Id;
        Run(s, dt, 2, () => host.Lobby[cid].Ult == 1 && client.Lobby[1].Ult == 1);
        Check(host.Lobby[1].Ult == 1 && host.Lobby[cid].Ult == 1 && client.Lobby[1].Ult == 1 && host.Lobby[1].UltId == AbilityId.LivingBolt, "the pick reaches the host and the other player");
        host.StartMatch();
        WaitForGame(host, client, dt);
        var g = host.Game;
        var cg = client.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        Check(g.Players[1].Slots[Upgrades.UltSlot].Id == AbilityId.LivingBolt && cg.Players[cid].Slots[Upgrades.UltSlot].Id == AbilityId.LivingBolt,
            "in the run both players' ultimate is Living Bolt, on both games");
        var save = new RunSave { Wave = 4 };
        save.Seats.Add(new SeatSave { Name = "Volt", Role = Role.Dps, Kit = Kit.Elementalist, Ult = 1 });
        save.Seats.Add(new SeatSave { Name = "Tank", Role = Role.Tank, Kit = Kit.Elementalist, Ult = 1 });
        var back = RunSave.Parse(save.ToText());
        Check(back.Seats[0].Ult == 1 && back.Seats[1].Ult == 1, "a saved run keeps key 1");

        // --- On the host's game -------------------------------------------------------------------------------------------
        var me = g.Players[1];
        var ally = g.Players[cid];
        g.DevSetGod(cid, true);
        g.DevSetGod(1, true);
        V2 home = new V2(500f, 450f);
        var mine = new HashSet<int>();
        Func<V2, EnemyType, Enemy> make = (at, type) =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            e.Hp = e.MaxHp = 1e6f; e.SpawnT = 0f; e.FrozenT = 999f; e.Pos = at; mine.Add(e.Id); return e;
        };
        bool fire = false;
        V2 aim = home + new V2(300f, 0f);
        Action<float> step = secs =>
        {
            int n = Math.Max(1, (int)Math.Round(secs / dt));
            for (int f = 0; f < n; f++)
            {
                foreach (var id in g.Enemies.Keys.Where(k => !mine.Contains(k)).ToList()) g.Enemies.Remove(id);
                foreach (var id in g.Bullets.Values.Where(x => x.Owner != 1).Select(x => x.Id).ToList()) g.Bullets.Remove(id);
                foreach (var e in g.Enemies.Values) if (mine.Contains(e.Id)) e.FrozenT = Math.Max(e.FrozenT, 0.5f);  // (they stay put)
                ally.Pos = new V2(150f, 150f);
                host.Poll(); client.Poll();
                g.FixedStep(dt, new PlayerInput { AimAt = aim, Fire = fire });
            }
        };
        Action reset = () =>
        {
            foreach (var id in mine) g.Enemies.Remove(id);
            mine.Clear(); g.Bullets.Clear(); g.Effects.Clear();
            foreach (var id in g.Zones.Keys.ToList()) g.Zones.Remove(id);
            var sq = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
            while (sq.Count < 400) sq.Add(EnemyType.Grunt);
            me.Hp = me.MaxHp; me.Downed = false; me.UltT = 0f; me.BoltT = 0f; me.BoltUp = false; me.BoltLockT = 0f;
            me.BoltDashes = me.BoltShocks = me.BoltSlammed = me.BoltSmallHits = me.BoltHits = 0;
            me.Slots[Upgrades.UltSlot].Charges = 1; me.Slots[Upgrades.UltSlot].Timer = 0f; me.Pos = home; masteredField.SetValue(g, false);
            fire = false; aim = home + new V2(300f, 0f);
            g.State = MatchState.Fighting;
        };
        Action cast = () => hostAbility.Invoke(g, new object[] { 1, Upgrades.UltSlot, me.Pos, false });
        float dmg = me.Stats.DmgMult;
        Action click = () => { fire = true; step(dt); fire = false; step(dt); };

        Func<Enemy, float> took = e => e.MaxHp - e.Hp;
        Action charged = () => { reset(); cast(); step(Game.BoltChannel + dt); };

        // The channel: rooted, and a click does nothing yet.
        reset();
        cast();
        Check(Math.Abs(me.BoltT - (Game.BoltChannel + Game.BoltTime)) < 1e-3f && me.UltT == me.BoltT && Game.BoltOn(me) && !Game.BoltCharged(me),
            "casting: a 0.5 s channel, then 10 s");
        Check(Game.BoltSpeed(me) == 0f, "you can't move while it channels");
        click();
        Check(me.BoltDashes == 0 && me.Pos.DistanceTo(home) < 1f, "a click in the channel doesn't hop");

        // A click with nobody at the cursor zips there, shocking what's on the path.
        step(Game.BoltChannel);
        Check(Game.BoltCharged(me) && Game.BoltSpeed(me) == 1f, "past the channel you're the ball and roll freely");
        var onPath = make(home + new V2(90f, 12f), EnemyType.Grunt);
        var heavyType = HeavyFoe(moving: true);
        var heavy = make(home + new V2(170f, -20f), heavyType);
        var offPath = make(home + new V2(90f, 140f), EnemyType.Grunt);
        foreach (var e in new[] { onPath, heavy, offPath }) e.FrozenT = 0f;
        aim = home + new V2(1000f, 0f);
        click();
        float midway = me.Pos.DistanceTo(home);
        step(Game.BoltTravel);
        float moved = me.Pos.DistanceTo(home);
        Console.WriteLine("  livingbolt: a click 1000 px away moved {0:0} px; the grunt on the path took {1:0}, the heavy {2:0}, the one off it {3:0}", moved, took(onPath), took(heavy), took(offPath));
        Check(midway > 20f && midway < Game.BoltRange - 10f, "a zip travels: part way along after two ticks");
        Check(Math.Abs(moved - Game.BoltRange) < 2f && me.BoltDashes == 1, "a click with nobody there zips you to the cursor, 260 px at most");
        Check(took(onPath) >= Game.BoltDamage * dmg - 0.5f && onPath.StunT > 0f, "an enemy on the path is shocked (30) and stunned");
        Check(took(heavy) >= Game.BoltDamage * dmg - 0.5f && heavy.StunT <= 0f, "a heavy (" + heavyType + ") is hurt but not stunned");
        Check(offPath.Hp == offPath.MaxHp, "one off the path is left alone");
        Check(g.Effects.Any(e => e.Kind == FxKind.LivingBolt), "with the hop's look");
        Check(me.InvulnT > 0f, "you can't be hurt on the way");
        aim = me.Pos + new V2(0f, 200f);
        fire = true; step(0.5f); fire = false; step(dt);
        Check(me.BoltDashes == 2, "holding Fire with nobody there zips once, not again and again");

        // Held: from enemy to enemy at the cursor, each in its turn; one away from the cursor is left alone.
        charged();
        var pack = new[] { make(home + new V2(200f, -70f), EnemyType.Grunt), make(home + new V2(230f, 60f), EnemyType.Grunt), make(home + new V2(130f, 30f), EnemyType.Grunt) };
        var away = make(home + new V2(-180f, 0f), EnemyType.Grunt);
        aim = home + new V2(190f, 0f);
        int shots = g.Bullets.Values.Count(b => b.Owner == 1);
        fire = true; step(1.5f);
        Check(me.DrawT == 0f, "holding Fire doesn't draw the weapon underneath");
        fire = false; step(0.2f);
        var each = pack.Select(e => (int)Math.Round(took(e) / (Game.BoltDamage * dmg))).ToArray();
        Console.WriteLine("  livingbolt: 1.5 s held among three: {0} hops, hits {1}", me.BoltDashes, string.Join("/", each));
        Check(me.BoltDashes >= 9 && me.BoltDashes <= 12, "Fire held: a new enemy every 0.14 s");
        Check(each.All(n => n >= 3) && away.Hp == away.MaxHp, "all three at the cursor are hit in turn, the one behind you never");
        Check(me.BoltHits >= 9 && Game.BoltGrowth(me) > 0.4f, "every hit grows it");
        Check(g.Bullets.Values.Count(b => b.Owner == 1) == shots, "nothing else fires: the weapon is put away");

        // A lone one: off it and back.
        charged();
        var lone = make(home + new V2(150f, 0f), EnemyType.Grunt);
        aim = lone.Pos;
        fire = true; step(2f); fire = false; step(0.2f);
        float perSec = took(lone) / 2f;
        Console.WriteLine("  livingbolt: a lone grunt took {0:0} a second (x{1:0.00}), {2} hops", perSec, dmg, me.BoltDashes);
        Check(perSec > 120f * dmg && perSec < 180f * dmg, "a lone one is hit about five times a second");

        // The end: everyone near dragged in, then the slam, harder with every hit, and the small balls.
        charged();
        var nearBy = make(home + new V2(0f, 120f), EnemyType.Grunt);
        var big = make(home + new V2(-110f, 0f), heavyType);
        var farOff = make(home + new V2(0f, -420f), EnemyType.Grunt);
        me.BoltHits = 10;
        me.BoltT = Game.BoltRise;
        V2 bigAt = big.Pos;
        step(0.4f);
        Check(Game.BoltEnding(me) && nearBy.Pos.DistanceTo(me.Pos) < 75f && big.Pos.DistanceTo(bigAt) < 30f, "risen: the near ones are dragged in, a heavy isn't");
        click();
        Check(me.BoltDashes == 0, "no hops any more");
        step(Game.BoltRise - 0.4f);
        float slam = (Game.BoltSlamDamage + 10 * Game.BoltSlamPerHit) * dmg;
        Console.WriteLine("  livingbolt: the slam after 10 hits: {0:0} to the grunt, {1:0} to the heavy", took(nearBy), took(big));
        Check(me.BoltT == 0f && me.UltT == 0f && !me.BoltUp && !Game.BoltOn(me), "it ends on time");
        Check(took(nearBy) >= slam - 0.5f && took(big) >= slam - 0.5f && farOff.Hp == farOff.MaxHp && me.BoltSlammed == 2, "and slams: 100 and 5 a hit within 148 px");
        Check(g.Effects.Any(e => e.Kind == FxKind.LivingBoltSlam && (int)Math.Round(e.Pos2.Y) == Game.BoltSmall), "with the slam's look, and seven small balls");
        step(dt);
        var outer = make(Game.BoltSmallAt(me.Pos, 0, Game.BoltSmall, 0.3f), EnemyType.Grunt);
        step(Game.BoltSmallTime + 0.1f);
        Console.WriteLine("  livingbolt: one in a small ball's way took {0:0}", took(outer));
        Check(Math.Abs(took(outer) - Game.BoltSmallDamage * dmg) < 1f && me.BoltSmallHits >= 1, "a small ball hits who it meets, once, for 25");

        // The key again: the slam, early.
        charged();
        nearBy = make(home + new V2(0f, 60f), EnemyType.Grunt);
        Check(g.BoltPress(me, Upgrades.UltSlot), "the key pressed again brings it down");
        hostAbility.Invoke(g, new object[] { 1, Upgrades.UltSlot, me.Pos, false });
        Check(Game.BoltEnding(me) && !g.BoltPress(me, Upgrades.UltSlot), "at once, and only once");
        step(Game.BoltRise + 2 * dt);
        Check(!Game.BoltOn(me) && took(nearBy) >= Game.BoltSlamDamage * dmg - 0.5f, "and it slams");

        // Going down ends it, with no slam.
        charged();
        nearBy = make(home + new V2(0f, 100f), EnemyType.Grunt);
        me.Downed = true;
        step(dt);
        Check(me.BoltT == 0f && !me.BoltUp && nearBy.Hp == nearBy.MaxHp, "going down ends it at once, with no slam");
        me.Downed = false; me.Hp = me.MaxHp;

        // Mastered.
        reset();
        me.MasteryXp[AbilityId.LivingBolt] = 1e6f;
        cast();
        Check(Math.Abs(me.BoltT - (Game.BoltChannel + Game.BoltTimeMastered)) < 1e-3f, "mastered: 13 s");
        step(Game.BoltChannel + dt);
        me.BoltT = 0.02f;
        step(0.05f);
        Check(g.Effects.Any(e => e.Kind == FxKind.LivingBoltSlam && (int)Math.Round(e.Pos2.Y) == Game.BoltSmallMastered), "mastered: it breaks into twelve");
        me.MasteryXp.Remove(AbilityId.LivingBolt);

        // A client's hops: its own game moves it and the host shocks along the path.
        reset();
        g.DevSetGod(cid, true);
        ally.Slots[Upgrades.UltSlot].Charges = 1; ally.Slots[Upgrades.UltSlot].Timer = 0f;
        hostAbility.Invoke(g, new object[] { cid, Upgrades.UltSlot, ally.Pos, false });
        Check(ally.BoltUp, "the client's ultimate is cast on the host");
        V2 cHome = new V2(150f, 150f);
        var cTarget = make(cHome + new V2(120f, 0f), EnemyType.Grunt);
        var cme = cg.Players[cid];
        bool cFire = false;
        Action<float> both = secs =>
        {
            int n = Math.Max(1, (int)Math.Round(secs / dt));
            for (int f = 0; f < n; f++)
            {
                foreach (var id in g.Enemies.Keys.Where(k => !mine.Contains(k)).ToList()) g.Enemies.Remove(id);
                cTarget.FrozenT = Math.Max(cTarget.FrozenT, 0.5f);
                host.Poll(); client.Poll();
                g.FixedStep(dt, new PlayerInput { AimAt = aim });
                cg.FixedStep(dt, new PlayerInput { AimAt = cHome + new V2(240f, 0f), Fire = cFire });
                Nap(1);
            }
        };
        cme.Pos = cHome; ally.Pos = cHome;
        both(Game.BoltChannel + 0.4f);
        Check(Game.BoltCharged(cme), "the client's game sees its own charge");
        cme.Pos = cHome; ally.Pos = cHome;
        cFire = true; both(1f); cFire = false;
        both(0.3f);
        Console.WriteLine("  livingbolt: a client's second held on a lone grunt: the host counted {0} hops and {1} hits, its own game {2}", ally.BoltDashes, ally.BoltHits, cme.BoltHits);
        Check(ally.BoltDashes >= 8 && ally.BoltHits >= 4 && took(cTarget) >= 4 * Game.BoltDamage * ally.Stats.DmgMult - 0.5f, "a client ricochets on its own game and the host shocks along the way");
        Check(cme.BoltHits == ally.BoltHits, "its own game sees it grow");

        // The bot's rule.
        Check(def.Bot(new BotSense { Me = me, HaveTarget = true, TargetD = 200f }) && !def.Bot(new BotSense { Me = me, HaveTarget = false }), "a bot casts it with a target in reach");

        host.Leave(""); client.Leave("");
    }
}
