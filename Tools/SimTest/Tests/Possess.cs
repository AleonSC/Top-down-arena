using System;
using System.Linq;
using Arena;

static partial class Program
{
    /// Possess (Core/Possess.cs): the Healer Arcanist's second 1st ability.
    static void PossessTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var hostAbility = typeof(Game).GetMethod("HostAbility", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var damage = typeof(Game).GetMethod("Damage", flags, null, new[] { typeof(Player), typeof(float), typeof(string) }, null);
        var shoot = typeof(Game).GetMethod("SpawnBullet", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Healer", Role.Healer, 0, 1, Kit.Arcanist);
        var client = JoinAs(port, false, "Friend", Role.Dps, 0, 0, Kit.Knight);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        var ally = g.Players[2];
        Check(me.Slots[0].Id == AbilityId.Possess, "the Healer Arcanist's 1st-ability key 2 is Possess");
        g.Enemies.Clear();
        V2 mePos = new V2(500f, 450f), allyPos = new V2(560f, 520f), aimAt = new V2(700f, 450f);
        V2 ctrl = mePos;
        bool fire = false;
        Func<EnemyType, V2, Enemy> add = (t, at) =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { t, at, 0f, 0, false });
            e.SpawnT = 0f;
            return e;
        };
        Action<float> step = secs =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                me.Pos = ctrl;
                ally.Pos = allyPos;
                foreach (var e in g.Enemies.Values) e.FireT = 99f;
                host.Poll(); client.Poll();
                g.FixedStep(dt, new PlayerInput { AimAt = aimAt, Fire = fire });
            }
        };
        var grunt = add(EnemyType.Grunt, new V2(700f, 450f));
        grunt.Hp = grunt.MaxHp = 200f;
        var victim = add(EnemyType.Brute, new V2(900f, 450f));
        victim.Hp = victim.MaxHp = 5000f;
        var chaser = add(EnemyType.Grunt, new V2(500f, 250f));
        chaser.Hp = chaser.MaxHp = 5000f;
        step(0.2f);

        // Cast: the enemy nearest the cursor is taken over; you stand where it stands.
        me.Slots[0].Timer = 0f; me.Slots[0].Charges = 1;
        hostAbility.Invoke(g, new object[] { 1, 0, aimAt, false });
        Check(me.PsUp && me.PsEnemy == grunt.Id && grunt.PsBy == 1 && me.PsBody.DistanceTo(mePos) < 1f && me.Pos.DistanceTo(grunt.Pos) < 1f,
            "Possess takes over the enemy nearest the cursor; you're moved into it and your body stays as a statue");
        ctrl = me.Pos;
        chaser.TargetId = 1; chaser.RetargetT = 3f;
        step(0.3f);
        Check(client.Game.Players[1].PsT > 0f && client.Game.Players[1].PsEnemy == grunt.Id && client.Game.Players[1].PsBody.DistanceTo(mePos) < 1f,
            "the client sees the possession and the statue");
        Check(chaser.TargetId != 1, "enemies drop you and look for someone else");

        // Move: the enemy follows you.
        ctrl = new V2(760f, 420f);
        step(0.2f);
        Check(grunt.Pos.DistanceTo(ctrl) < 2f, "the possessed enemy goes where you go");

        // Fire: its attack, and Soul Siphon heals the most-hurt teammate.
        ally.Hp = ally.MaxHp * 0.3f;
        float allyHp0 = ally.Hp;
        aimAt = victim.Pos;
        fire = true;
        step(1.5f);
        fire = false;
        Check(me.PsAttacks > 0 && victim.Hp < 5000f, "Fire is the enemy's attack (" + me.PsAttacks + " attacks, " + (5000f - victim.Hp) + " damage)");
        Check(me.PsHealed > 0f && ally.Hp > allyHp0, "Soul Siphon heals the hurt ally (" + me.PsHealed + ")");

        // Hits: on you go to the host; a stray shot on the statue hurts you at half.
        float meHp0 = me.Hp, gruntHp0 = grunt.Hp;
        damage.Invoke(g, new object[] { me, 10f, "Test" });
        Check(me.Hp == meHp0 && grunt.Hp < gruntHp0, "a hit on you lands on the enemy you're in");
        shoot.Invoke(g, new object[] { (byte)10, me.PsBody, V2.Zero, 0f, 0.5f, 20f, 0, false, 0f });
        step(0.1f);
        Check(me.Hp < meHp0, "a stray enemy shot on the statue hurts you (" + (meHp0 - me.Hp) + ")");
        Check(!me.Slots.Any(sl => sl.Id == AbilityId.Possess && sl.Timer <= 0f), "the cooldown runs from the cast");

        // Press again: let go. Back to the statue; the host is hollowed.
        float before = grunt.Hp;
        hostAbility.Invoke(g, new object[] { 1, 0, aimAt, false });
        Check(!me.PsUp && me.Pos.DistanceTo(mePos) < 1f && grunt.PsBy == 0, "pressed again: your spirit snaps back to the statue");
        Check(grunt.Hp <= before - grunt.MaxHp * Game.PsHollow * 0.5f && grunt.StunT > 0f, "the host is hollowed: health lost and stunned (" + (before - grunt.Hp) + ")");
        ctrl = mePos;
        step(0.3f);
        Check(client.Game.Players[1].PsT <= 0f, "the client sees it end");

        // The time runs out.
        aimAt = grunt.Pos;
        me.Slots[0].Timer = 0f; me.Slots[0].Charges = 1;
        hostAbility.Invoke(g, new object[] { 1, 0, aimAt, false });
        Check(me.PsUp, "cast again");
        ctrl = me.Pos;
        step(Game.PsTime - 0.4f);
        Check(me.PsUp, "still in it just before the time is up");
        step(0.6f);
        Check(!me.PsUp, "it ends after " + Game.PsTime + " s");
        ctrl = mePos;

        // Deep Possession (Rare): 1.5 s longer.
        var recalc = typeof(Game).GetMethod("Recalc", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        me.Taken.Add(Array.FindIndex(Upgrades.All, u => u.Name == "Deep Possession"));
        recalc.Invoke(g, new object[] { me });
        step(0.5f);
        aimAt = grunt.Pos;
        me.Slots[0].Timer = 0f; me.Slots[0].Charges = 1;
        hostAbility.Invoke(g, new object[] { 1, 0, aimAt, false });
        ctrl = me.Pos;
        step(Game.PsTime + 1.1f);
        Check(me.PsUp && Math.Abs(me.Stats.PsSiphonMult - 1.3f) < 0.001f, "Deep Possession: still in it 1.1 s past the usual time; the siphon heals 30% more");
        step(0.6f);
        Check(!me.PsUp, "Deep Possession: it ends after " + (Game.PsTime + 1.5f) + " s");
        ctrl = mePos;

        // Nobody in reach: most of the cooldown comes back.
        g.Enemies.Clear();
        me.Slots[0].Timer = 0f; me.Slots[0].Charges = 1;
        hostAbility.Invoke(g, new object[] { 1, 0, mePos + new V2(600f, 0f), false });
        Check(!me.PsUp && me.Slots[0].Charges >= 1 || me.Slots[0].Timer < 14f * 0.5f, "no enemy in reach: nothing taken, most of the cooldown back");

        foreach (var x in s) x.Leave("");
    }
}
