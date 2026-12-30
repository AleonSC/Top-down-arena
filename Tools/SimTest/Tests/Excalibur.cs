using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// Excalibur (Excalibur.cs): key 3 of the DPS Knight's Ultimate row; the draw (slowed, no swings) and the lake flung out at its end;
// Fire's three swings, one into the next (who each hits, once; the shots they cut; the crater and the split; the sword stuck), starting over
// when Fire is let go; the weapon put away; the fields reaching a client; the Round Table (the twelve landing, going round, flying
// out; the sword driven in and gone); going down (no end); mastered; the bot's rule.
static partial class Program
{
    static void ExcaliburTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var hostAbility = typeof(Game).GetMethod("HostAbility", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var spawnBullet = typeof(Game).GetMethods(flags).First(m => m.Name == "SpawnBullet" && m.GetParameters().Length == 9);
        var masteredField = typeof(Game).GetField("castMastered", flags);

        // --- The lobby -----------------------------------------------------------------------------------------------------
        var def = Upgrades.Ability(AbilityId.Excalibur);
        Check(def.Name == "Excalibur" && def.Cooldown == 70f && def.Choice == AbilityDef.Ult && def.UltKey == 3 && def.Role == Role.Dps && def.Kit == Kit.Knight,
            "Excalibur is the DPS Knight's ultimate on key 3, 70 s");
        Check(Upgrades.Ultimate(Role.Dps, Kit.Knight, 3) == AbilityId.Excalibur && Upgrades.Ultimate(Role.Dps, Kit.Knight) == AbilityId.WarhornVolley
            && Upgrades.Ultimate(Role.Dps, Kit.Knight, 1) == AbilityId.Ballista && Upgrades.Ultimate(Role.Dps, Kit.Knight, 2) == AbilityId.WarStandard,
            "key 3 is Excalibur; Warhorn Volley, Ballista and War Standard keep keys 0-2");

        int port = nextPort++;
        var host = new Session { AutoStart = 3, StartWave = 3 };
        host.Host(port, "Arthur", Role.Dps, 0, 0, Kit.Knight, 0, 3);
        var client = new Session();
        client.Join("127.0.0.1", port, "Friend", Role.Tank, 0, 0, Kit.Soldier, 0, 0);
        var s = new[] { host, client };
        Run(s, dt, 3, () => host.Lobby.Count == 2 && client.Lobby.Count == 2 && !host.Game.Running);
        Run(s, dt, 2, () => client.Lobby[1].Ult == 3);
        Check(host.Lobby[1].UltId == AbilityId.Excalibur && client.Lobby[1].Ult == 3, "the pick reaches the other player");
        host.StartMatch();
        WaitForGame(host, client, dt);
        var g = host.Game;
        var cg = client.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        Check(g.Players[1].Slots[Upgrades.UltSlot].Id == AbilityId.Excalibur, "in the run the ultimate is Excalibur");
        int cid = host.Lobby.Values.First(e => e.Id != 1).Id;

        var me = g.Players[1];
        var ally = g.Players[cid];
        g.DevSetGod(cid, true);
        g.DevSetGod(1, true);
        V2 home = new V2(700f, 450f);
        var mine = new HashSet<int>();
        var pinned = new Dictionary<Enemy, V2>();
        Func<V2, EnemyType, Enemy> put = (at, type) =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            e.Hp = e.MaxHp = 1e6f; e.SpawnT = 0f; e.Pos = at; mine.Add(e.Id); return e;
        };
        Func<V2, EnemyType, Enemy> pin = (at, type) => { var e = put(at, type); pinned[e] = at; return e; };
        Func<float, float, V2> polar = (deg, r) => home + V2.FromAngle(deg * MathX.Pi / 180f) * r;
        bool fire = false, keepShots = false, free = false;
        V2 aim = home + new V2(300f, 0f);
        Action<float> step = secs =>
        {
            int n = Math.Max(1, (int)Math.Round(secs / dt));
            for (int f = 0; f < n; f++)
            {
                foreach (var id in g.Enemies.Keys.Where(k => !mine.Contains(k)).ToList()) g.Enemies.Remove(id);
                if (!keepShots)
                    foreach (var id in g.Bullets.Values.Where(x => x.Owner != 1).Select(x => x.Id).ToList()) g.Bullets.Remove(id);
                foreach (var kv in pinned) { kv.Key.Pos = kv.Value; kv.Key.FireT = 99f; }  // (they stay put and hold fire)
                ally.Pos = new V2(150f, 150f);
                if (!free) me.Pos = home;
                host.Poll(); client.Poll();
                g.FixedStep(dt, new PlayerInput { AimAt = aim, Fire = fire });
            }
        };
        Action reset = () =>
        {
            foreach (var id in mine) g.Enemies.Remove(id);
            me.ExcT = 0f; me.ExcUp = false;
            fire = false; keepShots = false; free = false; aim = home + new V2(300f, 0f);
            step(1.2f);  // (what the last one left on its way: the table flying out)
            mine.Clear(); pinned.Clear(); g.Bullets.Clear(); g.Effects.Clear();
            var sq = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
            while (sq.Count < 400) sq.Add(EnemyType.Grunt);
            me.Hp = me.MaxHp; me.Downed = false; me.UltT = 0f;
            me.ExcHits = me.ExcCuts = 0; Array.Clear(me.ExcSwung, 0, Game.ExcSwings);
            me.Slots[Upgrades.UltSlot].Charges = 1; me.Slots[Upgrades.UltSlot].Timer = 0f; me.Pos = home; masteredField.SetValue(g, false);
            g.State = MatchState.Fighting;
        };
        Action cast = () => hostAbility.Invoke(g, new object[] { 1, Upgrades.UltSlot, me.Pos, false });
        Action drawn = () => { cast(); step(Game.ExcDraw + 0.25f); };  // (and the lake gone by)
        Func<Enemy, float> took = e => e.MaxHp - e.Hp;
        float dmg = me.Stats.DmgMult;
        Func<Enemy, float, bool> hurt = (e, by) => Math.Abs(took(e) - by * dmg) < 1f;
        Func<V2, bool, int> shot = (at, wide) => ((Bullet)spawnBullet.Invoke(g, new object[] { wide ? Defs.BigShot : Defs.SmallShot, at, new V2(0f, 0f), 0f, 5f, 5f, 0, false, 0f })).Id;

        // --- The draw, and the lake flung out --------------------------------------------------------------------------------
        reset();
        var near = pin(polar(180f, 100f), EnemyType.Grunt);
        var rim = pin(polar(-90f, 200f), EnemyType.Grunt);
        var dry = pin(polar(90f, 300f), EnemyType.Grunt);
        var heavyType = HeavyFoe(moving: true);
        var heavy = pin(polar(45f, 150f), heavyType);
        cast();
        Check(Math.Abs(me.ExcT - (Game.ExcDraw + Game.ExcTime + Game.ExcEnd)) < 1e-3f && me.UltT == me.ExcT && Game.ExcOn(me) && !Game.ExcReady(me),
            "casting: the draw, then 10 s, then the end");
        Check(Game.ExcSpeed(me) == Game.ExcDrawMove, "you walk at half speed while the sword is drawn");
        fire = true; step(Game.ExcFloodAt - 0.05f); fire = false;
        Check(me.ExcSwung.Sum() == 0 && took(near) == 0f, "Fire in the draw doesn't swing, and nothing is hit yet");
        float nearD = near.Pos.DistanceTo(home);
        pinned.Remove(near); pinned.Remove(rim);
        step(0.22f);
        Check(hurt(near, Game.ExcFloodDamage) && took(rim) == 0f && near.AirT > 0f, "the lake is flung out from you: 60 and off its feet, the near ones first");
        step(0.5f);
        Console.WriteLine("  excalibur: the flood: 100 px off {0:0} (pushed {1:0} px), 200 px {2:0}, a heavy {3:0}, 300 px {4:0}", took(near), near.Pos.DistanceTo(home) - nearD, took(rim), took(heavy), took(dry));
        Check(hurt(near, Game.ExcFloodDamage) && hurt(rim, Game.ExcFloodDamage) && hurt(heavy, Game.ExcFloodDamage) && took(dry) == 0f, "once each, out to 220 px, not past it");
        Check(near.Pos.DistanceTo(home) - nearD > 60f && heavy.AirT <= 0f, "and pushed back; a heavy keeps its feet");
        Check(Game.ExcReady(me) && Game.ExcSpeed(me) == Game.ExcMove, "past the draw the sword is out and you move at 90%");

        // --- The Heave --------------------------------------------------------------------------------------------------------
        reset();
        drawn();
        var front = pin(polar(0f, 150f), EnemyType.Grunt);
        var right = pin(polar(80f, 180f), EnemyType.Grunt);
        var left = pin(polar(-80f, 180f), EnemyType.Grunt);
        var behind = pin(polar(180f, 120f), EnemyType.Grunt);
        var past = pin(polar(0f, 260f), EnemyType.Grunt);
        fire = true; step(dt); fire = false;
        Check(me.ExcSwung[0] == 1 && Game.ExcSwingNo(me) == 1 && Game.ExcSwingAge(me) >= 0f, "Fire starts the Heave");
        step(Game.ExcHeaveFrom - 2f * dt);
        Check(took(front) + took(right) + took(left) == 0f, "it's dragged round first: nothing hit for 0.7 s");
        step(0.07f);
        Check(took(right) > 0f && took(left) == 0f, "then it comes round from your right");
        step(0.4f);
        Check(hurt(front, Game.ExcSwingDamage[0]) && hurt(right, Game.ExcSwingDamage[0]) && hurt(left, Game.ExcSwingDamage[0]) && took(behind) == 0f && took(past) == 0f,
            "to your left: 200 once each in front, none behind or past its reach");
        Check(Game.ExcSwingAge(me) < 0f && me.ExcSwung.Sum() == 1, "with Fire let go it stops there");

        // --- Held Fire: all three, one into the next --------------------------------------------------------------------------
        reset();
        drawn();
        front = pin(polar(0f, 150f), EnemyType.Grunt);
        behind = pin(polar(180f, 120f), EnemyType.Grunt);
        var split = pin(polar(0f, Game.ExcCraterAt + Game.ExcCraterR + 80f), EnemyType.Grunt);
        var aside = pin(home + new V2(Game.ExcCraterAt + Game.ExcCraterR + 60f, 90f), EnemyType.Grunt);
        heavy = pin(polar(20f, 170f), heavyType);
        int shots = g.Bullets.Values.Count(b => b.Owner == 1);
        float up = Game.ExcSwingDamage[1] * Game.LaunchMult;  // (the Heave threw it up: 25% more while it is)
        fire = true;
        step(Game.ExcSwingTime[0] + Game.ExcSwingTime[1] - 0.02f);
        Check(me.ExcSwung[0] == 1 && me.ExcSwung[1] == 1 && hurt(behind, Game.ExcSwingDamage[1]) && hurt(front, Game.ExcSwingDamage[0] + up),
            "the Spin goes all the way round: 260, behind you too (25% more to what the Heave threw up)");
        step(0.2f);
        Check(me.ExcSwung[2] == 1 && Game.ExcSpeed(me) == Game.ExcChopMove, "then the sword goes up overhead, and you slow down");
        step(Game.ExcChopAt - 0.1f);
        Console.WriteLine("  excalibur: the three: in front {0:0}, behind {1:0}, on the split {2:0}, beside it {3:0}, a heavy ({4}) {5:0}", took(front), took(behind), took(split), took(aside), heavyType, took(heavy));
        Check(hurt(front, Game.ExcSwingDamage[0] + up + Game.ExcSwingDamage[2]) && hurt(split, Game.ExcSwingDamage[2]) && took(aside) == 0f && hurt(behind, Game.ExcSwingDamage[1]),
            "the Chop: 650 in its crater and along the split, not beside it or behind you");
        Check(hurt(heavy, Game.ExcSwingDamage.Sum()) && front.AirT > 0f && heavy.AirT <= 0f, "it throws them up, not heavies, who take it all the same");
        Check(Game.ExcSpeed(me) == 0f, "and the sword is stuck: you can't walk");
        step(Game.ExcSwingTime.Sum() - (Game.ExcSwingTime[0] + Game.ExcSwingTime[1] - 0.02f + 0.2f + Game.ExcChopAt - 0.1f) + 0.03f);
        Check(me.ExcSwung[0] == 2 && Game.ExcSwingOf(Game.ExcSwingNo(me)) == 0 && Game.ExcSpeed(me) == Game.ExcMove, "held on, it starts again from the Heave");
        float before = took(front);
        step(4f * Game.ExcSwingTime.Sum() / 2f);
        Console.WriteLine("  excalibur: held on one enemy: {0:0} a second", (took(front) - before) / (2f * Game.ExcSwingTime.Sum()));
        Check(g.Bullets.Values.Count(b => b.Owner == 1) == shots, "your weapon fires nothing: it's put away");

        // Let go: a swing under way is finished, and soon it starts over from the Heave.
        reset();
        drawn();
        fire = true; step(Game.ExcSwingTime[0] + 0.1f); fire = false;
        step(Game.ExcSwingTime[1]);
        Check(me.ExcSwung[1] == 1 && me.ExcSwung[2] == 0, "let go in the Spin: it's finished, and no Chop follows");
        fire = true; step(dt); fire = false;
        Check(me.ExcSwung[2] == 1, "Fire again at once goes on to the Chop");
        step(Game.ExcSwingTime[2]);
        fire = true; step(Game.ExcSwingTime[0] - 0.1f); fire = false;
        step(0.1f + Game.ExcChain + 0.2f);
        fire = true; step(dt); fire = false;
        Check(me.ExcSwung[0] == 3 && me.ExcSwung[1] == 1 && Game.ExcSwingOf(Game.ExcSwingNo(me)) == 0, "left alone for half a second it starts over from the Heave");

        // --- Shots cut --------------------------------------------------------------------------------------------------------
        reset();
        drawn();
        keepShots = true;
        int small = shot(polar(0f, 120f), false), big = shot(polar(30f, 120f), true), back = shot(polar(180f, 120f), false);
        fire = true; step(dt); fire = false;
        step(Game.ExcHeaveTo + 0.03f);
        Check(!g.Bullets.ContainsKey(small) && g.Bullets.ContainsKey(big) && g.Bullets.ContainsKey(back) && me.ExcCuts == 1, "the Heave cuts the small shots it meets, not big ones or those behind you");
        g.Bullets.Clear();
        me.ExcStep = 2; me.ExcRest = 0f;
        fire = true; step(dt); fire = false;
        big = shot(polar(5f, 140f), true);
        step(Game.ExcChopAt + 0.03f);
        Check(!g.Bullets.ContainsKey(big), "the Chop breaks every shot in its crater, big ones too");

        // --- The fields reach the client ---------------------------------------------------------------------------------------
        reset();
        drawn();
        fire = true; step(0.2f); fire = false;
        for (int i = 0; i < 4; i++) { host.Poll(); client.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = aim }); cg.FixedStep(dt, new PlayerInput()); Nap(1); }
        var seen = cg.Players[1];
        Check(seen.ExcT > 0f && Math.Abs(seen.ExcAge - me.ExcAge) < 0.2f && Game.ExcSwingNo(seen) == 1 && Math.Abs(Game.ExcSwingAge(seen) - Game.ExcSwingAge(me)) < 0.2f && Game.ExcOn(seen),
            "the client sees the sword, its age and how far the swing is");

        // --- The Round Table --------------------------------------------------------------------------------------------------
        reset();
        drawn();
        fire = true; step(0.3f);
        me.ExcT = Game.ExcEnd + 0.02f;
        step(0.3f);
        Check(!Game.ExcEnding(me) && Game.ExcSwingAge(me) > 0f, "its time up mid-swing: the swing is finished first");
        while (!Game.ExcEnding(me)) step(dt);
        Check(me.ExcSwung.Sum() == 1 && Game.ExcSpeed(me) == Game.ExcEndMove, "then the end begins, whatever you press");
        var under = pin(home + V2.FromAngle(Game.ExcRingAngle(0)) * Game.ExcRingR, EnemyType.Grunt);  // where the first comes down
        var inside = pin(polar(180f, 100f), EnemyType.Grunt);
        var path = pin(home + V2.FromAngle(Game.ExcRingAngle(2) + Game.ExcRingTurned(9f)) * 480f, EnemyType.Grunt);
        var between = pin(home + V2.FromAngle(Game.ExcRingAngle(2) + Game.ExcRingTurned(9f) + MathX.Pi / 12f) * 480f, EnemyType.Grunt);
        step(Game.ExcRingAt - 0.05f);
        Check(took(under) == 0f, "nothing before they land");
        step(0.1f);
        Check(hurt(under, Game.ExcRingLand) && took(inside) == 0f, "a sword of light lands on one: 60");
        step(Game.ExcRingHit - Game.ExcRingAt);
        Check(hurt(under, Game.ExcRingLand + Game.ExcRingRound) && hurt(inside, Game.ExcRingRound), "the twelve go round: 180 to everyone at the table");
        step(Game.ExcPlantAt - Game.ExcRingHit);
        Check(Game.ExcOn(me) && Game.ExcSpeed(me) == 0f, "you drive the sword into the floor");
        step(0.3f);
        Console.WriteLine("  excalibur: the Round Table: where one lands {0:0}, inside {1:0}, 480 px out in one's way {2:0}, between two {3:0}", took(under), took(inside), took(path), took(between));
        Check(hurt(under, Game.ExcRingLand + Game.ExcRingRound + Game.ExcRingFly) && hurt(inside, Game.ExcRingRound + Game.ExcRingFly), "and fly out: 120 to all of them");
        Check(hurt(path, Game.ExcRingFly) && took(between) == 0f, "and to who is in a sword's way further out, not between two");
        step(0.2f);
        Check(me.ExcT == 0f && me.UltT == 0f && !me.ExcUp && !Game.ExcOn(me) && me.ExcSwung.Sum() == 1, "then it's over");
        fire = false;

        // Going down ends it at once.
        reset();
        drawn();
        behind = pin(polar(180f, 100f), EnemyType.Grunt);
        me.Downed = true;
        step(dt);
        me.Downed = false; me.Hp = me.MaxHp;
        step(2f);
        Check(me.ExcT == 0f && !me.ExcUp && took(behind) == 0f, "going down ends it at once, with no Round Table");

        // Mastered.
        reset();
        me.MasteryXp[AbilityId.Excalibur] = 1e6f;
        cast();
        Check(Math.Abs(me.ExcT - (Game.ExcDraw + Game.ExcTimeMastered + Game.ExcEnd)) < 1e-3f && me.ExcMastered, "mastered: 13 s");
        step(Game.ExcDraw + 2f * dt);
        split = pin(polar(0f, Game.ExcCraterAt + (Game.ExcCraterR + Game.ExcSplit) * 1.25f), EnemyType.Grunt);
        me.ExcStep = 2; me.ExcRest = 0f;
        fire = true; step(dt); fire = false;
        step(Game.ExcChopAt + 0.03f);
        Check(hurt(split, Game.ExcSwingDamage[2]), "and the split reaches 30% further");
        me.MasteryXp.Remove(AbilityId.Excalibur);

        // The bot's rule.
        Check(def.Bot(new BotSense { Me = me, HaveTarget = true, TargetD = 200f }) && !def.Bot(new BotSense { Me = me, HaveTarget = true, TargetD = 400f }),
            "a bot casts it with a target within 260 px");

        host.Leave(""); client.Leave("");
    }
}
