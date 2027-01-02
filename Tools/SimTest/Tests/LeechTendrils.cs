using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The Tank Hemomancer's Leech Tendrils: the Thresher (Core/LeechTendrils.cs) and its Alt, Swallow Whole (Core/SwallowWhole.cs).
static partial class Program
{
    sealed class LeechRig
    {
        public Session Host, Client;
        public Game G;
        public Player Me;
        public V2 At = new V2(500f, 450f);
        public float Dt;
        public List<EnemyType> Queue;
        public System.Reflection.MethodInfo Spawn;
        public Enemy Foe(EnemyType type, V2 off)
        {
            var e = (Enemy)Spawn.Invoke(G, new object[] { type, At + off, 0f, 0, false });
            e.MaxHp = e.Hp = 1e6f; e.Speed = 0f; e.FireT = 99f; e.SpawnT = 0f;
            if (type == EnemyType.Gatekeeper)
                e.T2 = 99f;  // (none of its own attacks: its charge would carry it off in the middle of a move)
            return e;
        }
        /// `press`: the Fire key down for the first two ticks; `alt`: the Alt key.
        public void Step(float secs, V2 aim, bool press = false, bool alt = false)
        {
            int n = Math.Max(1, (int)Math.Round(secs / Dt));
            for (int f = 0; f < n; f++)
            {
                Me.Pos = At; Queue.Clear(); G.State = MatchState.Fighting;
                foreach (var e in G.Enemies.Values) { e.FireT = 99f; e.Speed = 0f; }
                foreach (var x in new[] { Host, Client })
                {
                    x.Poll();
                    x.Game.FixedStep(Dt, x == Host ? new PlayerInput { AimAt = aim, Fire = press && f < 2, WeaponAction = alt && f < 2 } : new PlayerInput());
                    x.Game.Update(Dt);
                }
            }
        }
        public void Clear(V2 aim)
        {
            Step(2.6f, aim);
            Me.Hp = Me.MaxHp;  // (the less it has, the harder a Hemomancer hits)
            G.Enemies.Clear(); G.Effects.Clear(); Client.Game.Effects.Clear();
            Foe(EnemyType.Grunt, new V2(-380f, -330f));  // (one far off keeps the wave going)
        }
        public int Seen(FxKind kind, Func<int, bool> code) => Client.Game.Effects.Count(x => x.Kind == kind && (int)x.Pos2.X == 1 && code((int)x.Pos2.Y));
    }

    static LeechRig LeechSetUp(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        int port = nextPort++;
        var r = new LeechRig { Dt = dt, Spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags) };
        r.Host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Tank", Role.Tank, 2, 0, Kit.Hemomancer);
        r.Client = JoinAs(port, false, "Friend", Role.Dps);
        WaitForGame(r.Host, r.Client, dt);
        r.G = r.Host.Game;
        r.G.Bot = r.Client.Game.Bot = false;
        Run(new[] { r.Host, r.Client }, dt, 8, () => r.G.State == MatchState.Fighting);
        r.Me = r.G.Players[1];
        r.G.DevSetGod(2, true);
        r.Me.Stats.CritChance = 0f;
        r.Queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(r.G);
        ClearSquads(r.G);
        r.Clear(r.At + new V2(150f, 0f));
        return r;
    }

    /// One press plays it all: the three nearest in the arc are seized (a bite each) and lifted, a fourth and one behind are left alone; one comes down on
    /// either side of the cursor, each hitting everyone round it, then all three together in the middle for twice as much, and it heals once. Held ones are where
    /// the tendrils have them, stunned, off the floor. A boss isn't lifted: it's latched on to, and the slams come down on it. A stun drops them. Nobody there: still slams.
    static void LeechThresherTest(float dt)
    {
        var r = LeechSetUp(dt);
        var g = r.G; var me = r.Me;
        Check(me.Weapon.Id == WeaponId.LeechTendrils && me.Weapon.Name == "Leech Tendrils", "the Hemomancer tank's third weapon is Leech Tendrils");
        V2 aim = r.At + new V2(150f, 0f);
        Func<Enemy, float> Lost = e => e.MaxHp - e.Hp;
        var a = r.Foe(EnemyType.Grunt, new V2(100f, 0f));
        var b = r.Foe(EnemyType.Grunt, new V2(95f, 52f));
        var c = r.Foe(EnemyType.Grunt, new V2(95f, -52f));
        var by = r.Foe(EnemyType.Grunt, new V2(158f, 70f));      // by the first slam's spot
        var behind = r.Foe(EnemyType.Grunt, new V2(-90f, 0f));
        me.InvulnT = 0f; me.Hp = me.MaxHp * 0.5f;
        r.Step(Game.ThreshSeize - 0.06f, aim, true);
        Check(Lost(a) == 0f && Lost(b) == 0f, "nothing is hurt before the tendrils shut");
        r.Step(0.1f, aim);
        float bite = Lost(a);
        Check(bite > 0f && Math.Abs(Lost(b) - bite) < 0.5f && Math.Abs(Lost(c) - bite) < 0.5f && Lost(by) == 0f && Lost(behind) == 0f && me.Thresh.Ids.Count == 3, "the three nearest in the arc are seized and bitten (" + bite.ToString("0.0") + "), a fourth and one behind are left alone");
        Check(r.Seen(FxKind.Thresh, k => k >= Game.ThreshFxHold && k < Game.ThreshFxLatch) == 3, "the other screen hears whom they have");
        r.Step(Game.ThreshSlam1 - 0.12f - Game.ThreshSeize - 0.04f, aim);
        var first = g.Enemies[me.Thresh.Ids[0]];
        float z;
        Game.ThreshAt(0, 3, me.Thresh.T, me.Thresh.From[0], me.Pos, me.Thresh.Spots, out z);
        Check(z > 60f && Game.Airborne(first) && first.StunT > 0f && first.Pos.DistanceTo(r.At) < 125f, "the first is swung up over your head (" + z.ToString("0") + " px), stunned");
        r.Step(0.16f, aim);
        float slam = Lost(by);
        Check(Math.Abs(slam / bite - 2f) < 0.06f && Lost(first) > bite + 1f && first.Pos.DistanceTo(me.Thresh.Spots[0]) < 8f, "then down beside the cursor: it and whoever is there take the slam (" + slam.ToString("0.0") + ")");
        Check(Lost(behind) == 0f, "nothing behind you is touched");
        r.Step(Game.ThreshDrive - 0.05f - Game.ThreshSlam1, aim);
        float before = Lost(a), hp = me.Hp;
        bool all = me.Thresh.Ids.All(id => Game.Airborne(g.Enemies[id]));
        r.Step(0.12f, aim);
        float drive = Lost(a) - before;
        Console.WriteLine("  thresher: bite {0:0.0}, slam {1:0.0}, drive {2:0.0}; a {3:0} b {4:0} c {5:0} by {6:0}; healed {7:0.0}", bite, slam, drive, Lost(a), Lost(b), Lost(c), Lost(by), me.Hp - hp);
        Check(all && Math.Abs(drive / bite - 4f) < 0.1f && !me.Thresh.On, "all three go up together and are driven into the floor for twice a slam (" + drive.ToString("0.0") + "), and let go");
        Check(me.Hp - hp > Game.ThreshHeal * 0.9f && me.Hp - hp < Game.ThreshHeal * 1.4f, "it heals you once (" + (me.Hp - hp).ToString("0.0") + ")");
        Check(a.Pos.DistanceTo(aim) < Game.ThreshDriveR + 60f && Game.Airborne(a), "they're flung apart from there");
        Check(r.Seen(FxKind.Thresh, k => k >= 1 && k <= 3) == 3, "the other screen has the three spots");
        Check(g.Bullets.Values.All(x => x.Owner != 1), "the tendrils fire no bullets");

        float full = me.Weapon.Damage * me.Stats.DmgMult * (1f + Game.BloodMight);  // a slam, at full health

        // A lone one is the flail for both slams
        r.Clear(aim);
        a = r.Foe(EnemyType.Grunt, new V2(100f, 0f));
        r.Step(Game.ThreshTime + 0.05f, aim, true);
        Console.WriteLine("  a lone enemy takes {0:0.00} slams' worth", Lost(a) / full);
        Check(Math.Abs(Lost(a) / full - 4.5f) < 0.1f, "a lone enemy is swung for both slams and the drive: half, one, one and two");

        // A boss isn't lifted
        r.Clear(aim);
        var boss = r.Foe(EnemyType.Gatekeeper, new V2(150f, -20f));
        V2 at = boss.Pos;
        r.Step(Game.ThreshTime + 0.05f, aim, true);
        Check(boss.Pos.DistanceTo(at) < 12f && Lost(boss) / full > 4.2f, "a heavy one isn't lifted: latched on to, and every slam comes down on it (" + (Lost(boss) / full).ToString("0.00") + ")");
        Check(r.Seen(FxKind.Thresh, k => k >= Game.ThreshFxLatch) == 1, "the other screen hears it's latched on to");
        Check(boss.RockAt > 0f && boss.T - boss.RockAt < 0.6f, "and the drive rocks it back");

        // Stunned: they fall
        r.Clear(aim);
        a = r.Foe(EnemyType.Grunt, new V2(100f, 0f));
        r.Step(0.5f, aim, true);
        float was = Lost(a);
        bool on = me.Thresh.On;
        me.StunT = 0.5f;
        r.Step(0.26f, aim);
        Check(on && !me.Thresh.On && Lost(a) == was && !Game.Airborne(a) && r.Seen(FxKind.Thresh, k => k == Game.ThreshFxCut) == 1, "a stun drops them, unhurt");
        r.Step(1f, aim);

        // Nobody there
        r.Clear(aim);
        by = r.Foe(EnemyType.Grunt, new V2(150f, 0f));
        by.Pos = r.At + new V2(40f, 300f);
        r.Step(0.3f, aim, true);
        bool none = me.Thresh.Ids.Count == 0;
        by.Pos = aim;
        r.Step(Game.ThreshTime - 0.25f, aim);
        Check(none && Lost(by) > full * 3.5f, "with nobody seized the tendrils come down all the same");

        // Extra projectiles: one more each
        r.Clear(aim);
        me.Stats.ExtraShots = 2;
        for (int k = 0; k < 6; k++) r.Foe(EnemyType.Grunt, new V2(90f + 8f * k, -50f + 20f * k));
        r.Step(0.3f, aim, true);
        Check(me.Thresh.Ids.Count == Game.ThreshTendrils + 2, "an extra projectile: a tendril more (" + me.Thresh.Ids.Count + ")");
        me.Stats.ExtraShots = 0;
        r.Host.Leave(""); r.Client.Leave("");
    }

    /// The Alt: a lunge that pulls them in, bites and swallows up to five (gone: nothing can touch them, no screen shows them), heals for each, then spits them where
    /// the cursor is now, hitting everyone there. A boss is bitten, not swallowed. No Fire meanwhile; a cooldown. Going down brings them up again.
    static void LeechSwallowTest(float dt)
    {
        var r = LeechSetUp(dt);
        var g = r.G; var me = r.Me;
        V2 aim = r.At + new V2(180f, 0f), spit = r.At + new V2(40f, 220f);
        Func<Enemy, float> Lost = e => e.MaxHp - e.Hp;
        var a = r.Foe(EnemyType.Grunt, new V2(160f, 0f));
        var b = r.Foe(EnemyType.Grunt, new V2(200f, 30f));
        var edge = r.Foe(EnemyType.Grunt, new V2(180f, -Game.SwallowR - 18f));
        var there = r.Foe(EnemyType.Grunt, new V2(40f, 250f));
        me.InvulnT = 0f; me.Hp = me.MaxHp * 0.4f;
        float gap = edge.Pos.DistanceTo(aim);
        r.Step(Game.SwallowBite - 0.04f, aim, false, true);
        Check(Lost(a) == 0f && edge.Pos.DistanceTo(aim) < gap - 8f, "it breathes in first: one at the edge is drawn to it (" + (gap - edge.Pos.DistanceTo(aim)).ToString("0") + " px)");
        float hp = me.Hp;
        r.Step(0.08f, aim);
        float bite = Lost(a);
        Check(bite > 0f && a.GulpBy == 1 && b.GulpBy == 1 && there.GulpBy == 0 && Lost(there) == 0f, "the bite swallows them (" + bite.ToString("0.0") + " each)");
        r.Step(0.1f, aim);
        Enemy far;
        Check(r.Client.Game.Enemies.TryGetValue(a.Id, out far) && far.GulpBy != 0, "the other screen knows they're gone");
        float held = Lost(a);
        r.Step(Game.SwallowAim - Game.SwallowBite - 0.2f, aim, true);
        int fed = new[] { a, b, edge }.Count(e => Lost(e) > 0f);
        Console.WriteLine("  swallow whole: bite {0:0.0}, {1} swallowed, healed {2:0.0}", bite, fed, me.Hp - hp);
        Check(Lost(a) == held && !me.Thresh.On, "nothing touches them in there, and Fire waits");
        Check(me.Hp - hp > Game.SwallowHeal * fed * 0.85f && me.Hp - hp < Game.SwallowHeal * fed * 1.4f, "each mouthful heals you");
        r.Step(Game.SwallowLand - Game.SwallowAim + 0.12f, spit);
        float ball = Lost(a) - bite;
        Check(a.GulpBy == 0 && a.Pos.DistanceTo(spit) < 110f && Math.Abs(ball / bite - Game.SwallowSpitDmg / Game.SwallowBiteDmg) < 0.3f && Math.Abs(Lost(there) - ball) < 0.5f, "spat out at the cursor, hitting them and whoever is there (" + ball.ToString("0.0") + ")");
        Check(Game.Airborne(there) && r.Seen(FxKind.SwallowWhole, k => k == Game.SwallowFxSpit) == 1, "they're thrown up, and the other screen sees where");
        r.Step(1.2f, aim);
        r.Step(0.3f, aim, false, true);
        Check(g.Effects.Count(x => x.Kind == FxKind.SwallowWhole && (int)x.Pos2.Y == 0 && x.T < 0.35f) == 0 && g.HemomancerAltCd(WeaponId.LeechTendrils) > 0.3f, "not again for " + Game.SwallowCd + " s");

        // A boss is too big
        r.Clear(aim);
        r.Step(Game.SwallowCd - 2f, aim);
        var boss = r.Foe(EnemyType.Gatekeeper, new V2(180f, 0f));
        hp = me.Hp = me.MaxHp * 0.4f;
        me.InvulnT = 9f;  // (it hits back)
        r.Step(1.1f, aim, false, true);
        Check(boss.GulpBy == 0 && Lost(boss) > 0f && me.Hp > hp + Game.SwallowHeal * 0.85f, "a heavy one is bitten, not swallowed, and still heals you");
        float rocked = boss.RockAt, cannon = Game.SwallowBiteDmg + Game.SwallowSpitDmg;
        Check(rocked > 0f && r.Seen(FxKind.SwallowWhole, k => k == Game.SwallowFxLatch) == 1, "the bite rocks it, and the leech stays latched on (the other screen sees on whom)");
        r.Step(0.5f, boss.Pos + new V2(0f, 260f));  // (wherever the cursor is)
        Console.WriteLine("  on a boss: {0:0.0}, healed {1:0.0}", Lost(boss), me.Hp - hp);
        Check(Math.Abs(Lost(boss) / bite - cannon / Game.SwallowBiteDmg) < 0.3f && boss.RockAt > rocked, "it rips itself off for what the cannonball does, no more, which rocks it again");
        Check(me.Hp - hp > Game.SwallowHeal * Game.SwallowSips * 0.85f && me.Hp - hp < Game.SwallowHeal * Game.SwallowSips * 1.4f, "and " + Game.SwallowSips + " mouthfuls out of it heal you");

        // With a light one there too it's the cannonball
        r.Clear(aim);
        r.Step(Game.SwallowCd - 2f, aim);
        boss = r.Foe(EnemyType.Gatekeeper, new V2(180f, 0f));
        a = r.Foe(EnemyType.Grunt, new V2(150f, 0f));
        me.InvulnT = 9f;
        r.Step(1.1f, aim, false, true);
        Check(a.GulpBy == 1 && boss.GulpBy == 0 && r.Seen(FxKind.SwallowWhole, k => k == Game.SwallowFxLatch) == 0, "with a light one to swallow it doesn't latch on");
        r.Step(0.5f, aim);

        // They die, or get away, while it's on them: blood, at the cursor
        r.Clear(aim);
        r.Step(Game.SwallowCd - 2f, aim);
        boss = r.Foe(EnemyType.Gatekeeper, new V2(180f, 0f));
        me.InvulnT = 9f;
        r.Step(0.7f, aim, false, true);
        float nip = Lost(boss);
        boss.Hp = 0f;
        there = r.Foe(EnemyType.Grunt, new V2(0f, 200f));
        r.Step(1.1f, there.Pos);
        Check(Math.Abs(Lost(there) / nip - Game.SwallowSpitDmg / Game.SwallowBiteDmg) < 0.3f, "if they die with it on them it spits blood at the cursor");

        // Going down brings them up; a Thresher in hand is dropped
        r.Clear(aim);
        r.Step(Game.SwallowCd - 2f, aim);
        a = r.Foe(EnemyType.Grunt, new V2(120f, 0f));
        r.Step(0.5f, aim, true);
        bool on = me.Thresh.On;
        r.Step(0.1f, aim, false, true);
        Check(on && !me.Thresh.On, "the Alt drops a Thresher");
        a.Pos = aim;
        r.Step(0.6f, aim);
        bool inside = a.GulpBy == 1;
        me.Downed = true;
        r.Step(0.1f, aim);
        Check(inside && a.GulpBy == 0, "going down brings them up again");
        r.Host.Leave(""); r.Client.Leave("");
    }
}
