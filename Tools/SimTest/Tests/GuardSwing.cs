using System;
using System.Collections.Generic;
using Arena;

static partial class Program
{
    /// A host's fight with a Guard in it, put where a test wants it (GuardSwing.cs, GuardBat.cs).
    sealed class GuardRig
    {
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        readonly System.Reflection.MethodInfo spawn = typeof(Game).GetMethod("SpawnEnemyAt", Hidden);
        readonly Session[] s;
        readonly float dt;
        readonly Enemy keep;
        public readonly Game G;
        public readonly Player Me, Friend;
        public readonly V2 Home = new V2(800f, 450f);
        public V2 You;
        public Action Each;

        public GuardRig(float dt, int seed)
        {
            this.dt = dt;
            s = StartPlain(dt, seed);
            G = s[0].Game;
            Me = G.Players[1]; Friend = G.Players[2];
            Run(s, dt, 8f, () => G.State == MatchState.Fighting);
            ((List<EnemyType>)typeof(Game).GetField("spawnQueue", Hidden).GetValue(G)).Clear(); ClearSquads(G);
            keep = Put(EnemyType.Grunt, new V2(1500f, 80f));  // (keeps the wave fighting)
            You = Home;
            Clear();
        }

        public Enemy Put(EnemyType type, V2 at)
        {
            var e = (Enemy)spawn.Invoke(G, new object[] { type, at, 0f, 0, false });
            e.SpawnT = 0f; e.Pos = at; e.Hp = e.MaxHp = 1e6f; e.Variant = EnemyVariant.None; e.BatCd = 99f; e.Phase = (byte)(type == EnemyType.Rioter ? 2 : 0);
            return e;
        }

        public void Clear()
        {
            foreach (var e in G.Enemies.Values) if (e != keep) e.Hp = 0f;
            Step(0.2f);
        }

        /// Runs for `time` s (or until), you held at You with full health each tick; Each sees every tick, with what it cost you still to read.
        public void Step(float time, Func<bool> until = null) => Run(s, dt, time, until, () =>
        {
            Each?.Invoke();
            keep.Hp = keep.MaxHp; keep.Pos = new V2(1500f, 80f); keep.FireT = 99f; keep.FrozenT = 1f;
            Friend.Pos = new V2(150f, 820f); Friend.Downed = true;
            Me.Pos = You; Me.Hp = Me.MaxHp; Me.InvulnT = 0f; G.Bullets.Clear();
        });
    }

    /// The riot Guard's string (GuardSwing.cs): forehand, backhand, then the smash, in that order; only near you; each lands in its own zone; the
    /// stick is stuck after a smash; a shield stops the blows; a Sergeant's crack reaches past the wedge.
    static void GuardSwingTest(float dt)
    {
        var r = new GuardRig(dt, 23);
        var g = r.G;
        var e = r.Put(EnemyType.Guard, r.Home + new V2(-300f, 0f));
        var blows = new List<byte>(); var cost = new Dictionary<byte, float>();
        float start = 0f, swungAt = 0f, stuckMoved = 0f, stuckFor = 0f, nearest = 1e9f, contact = 0f; byte last = 0; V2 was = e.Pos;
        float dealt = r.Me.Run.DamageTaken;
        r.Each = () =>
        {
            float took = r.Me.Run.DamageTaken - dealt; dealt = r.Me.Run.DamageTaken;
            byte st = e.LarderStage;
            if (st != last && last == Game.LarderIdle) start = Math.Max(start, e.Pos.DistanceTo(r.Me.Pos));
            if (st != last && (st == Game.BatonActing || st == Game.BatonActingBack || st == Game.SmashStuck)) { blows.Add(st); cost[st] = took; swungAt = Math.Max(swungAt, e.Pos.DistanceTo(r.Me.Pos)); }
            else contact += took;
            if (st == Game.SmashStuck && last == st) { stuckMoved += e.Pos.DistanceTo(was); stuckFor += dt; }
            nearest = Math.Min(nearest, e.Pos.DistanceTo(r.Me.Pos));
            was = e.Pos; last = st;
        };
        r.Step(8f, () => blows.Count >= 6 && e.LarderStage == Game.LarderIdle);
        Console.WriteLine("  guard's string: {0}; took {1:0}, {2:0}, {3:0}; begins {4:0} px off; stuck {5:0.00} s; nearest {6:0} px, {7:0} by touch", string.Join(" ", blows), cost.GetValueOrDefault(Game.BatonActing), cost.GetValueOrDefault(Game.BatonActingBack), cost.GetValueOrDefault(Game.SmashStuck), start, stuckFor / 2f, nearest, contact);
        bool order = blows.Count >= 6;
        for (int i = 0; i < blows.Count; i++) order &= blows[i] == (i % 3 == 0 ? Game.BatonActing : i % 3 == 1 ? Game.BatonActingBack : Game.SmashStuck);
        Check(order, "it swings forehand, then backhand, then smashes, every time");
        Check(start <= Game.BatonTrigger + e.Radius + 6f, "it only begins when you're close");
        Check(cost[Game.BatonActing] > 0f && cost[Game.BatonActingBack] > 0f && cost[Game.SmashStuck] > cost[Game.BatonActing] * 2f, "each blow lands on you standing there, the smash hardest");
        Check(stuckMoved < 0.5f && Math.Abs(stuckFor / 2f - Game.StuckTime) < 0.1f, "after a smash its stick is stuck: it stands for StuckTime");
        Check(contact < 0.01f && nearest > Game.GuardStand - 6f, "it keeps to arm's length: none of it is from touching you");

        // Out of the wedge once its way is set: the smash misses. Then right up against it while it's stuck: that doesn't hurt.
        blows.Clear(); cost.Clear(); contact = 0f; last = e.LarderStage;
        r.Step(4f, () => Game.SmashLocked(e));
        Check(Game.SmashLocked(e), "it gets to a smash whose way is set");
        float way = e.Facing;
        r.You = e.Pos + V2.FromAngle(way + 1.2f) * 44f;
        r.Step(1f, () => e.LarderStage == Game.SmashStuck);
        r.Step(dt * 2f);
        Check(Math.Abs(MathX.WrapPi(e.Facing - way)) < 1e-3f && cost.GetValueOrDefault(Game.SmashStuck) == 0f, "a step to the side once it's set and the smash misses");
        contact = 0f; r.You = e.Pos + V2.FromAngle(way + 1.2f) * 8f;
        r.Step(0.4f);
        Check(e.LarderStage == Game.SmashStuck && contact == 0f, "a Guard with its stick stuck doesn't hurt by touch");

        // Gone far off in the middle of the string: it breaks off.
        r.You = r.Home; e.Pos = r.Home + new V2(-60f, 0f);
        r.Step(4f, () => e.LarderStage == Game.BatonActing);
        r.You = e.Pos + new V2(Game.BreakOff + 60f, 0f);
        r.Step(0.3f);
        Check(e.LarderStage == Game.LarderIdle, "with you gone it breaks the string off");

        // A shield facing it stops all three, and the smash leaves it reeling, not stuck.
        r.You = r.Home; e.Pos = r.Home + new V2(-60f, 0f); e.LarderCd = 0f; blows.Clear(); cost.Clear();
        r.Me.Pos = r.You;
        bool smashed = false, reeled = false; float hurt0 = r.Me.Run.DamageTaken; var watch = r.Each;
        r.Each = () => { watch(); g.HoldParry = true; r.Me.ParryHp = 100f; r.Me.ParryBroken = 0f; r.Me.Aim = (e.Pos - r.Me.Pos).Angle; smashed |= e.LarderStage == Game.SmashWinding; reeled |= smashed && e.StunT > 0.5f; };
        r.Step(5f, () => reeled);
        Console.WriteLine("  on a raised shield: hurt {0:0}, reeling {1}", r.Me.Run.DamageTaken - hurt0, reeled);
        Check(reeled && e.LarderStage == Game.LarderIdle, "a smash on a shield leaves it reeling");
        Check(r.Me.Run.DamageTaken - hurt0 < 0.01f, "a shield facing it stops every blow");
        g.HoldParry = false; r.Each = watch; e.Hp = 0f; r.Step(0.3f);

        // Past the wedge: only a Sergeant's crack gets there.
        Func<bool, float> Past = sergeant =>
        {
            var o = r.Put(EnemyType.Guard, r.Home + new V2(-130f, 0f));
            if (sergeant) o.Variant = EnemyVariant.Sergeant;
            float d0 = r.Me.Run.DamageTaken;
            r.Each = () => { o.Pos = r.Home + new V2(-130f, 0f); if (o.LarderStage == Game.LarderIdle) { o.LarderStage = Game.SmashWinding; o.LarderT = 0.2f; o.Facing = 0f; } };
            r.Step(0.8f);
            o.Hp = 0f; r.Each = null; r.Step(0.3f);
            return r.Me.Run.DamageTaken - d0;
        };
        float plain = Past(false), sarge = Past(true);
        Console.WriteLine("  130 px ahead of a smash: a Guard's {0:0}, a Sergeant's {1:0}", plain, sarge);
        Check(plain == 0f && sarge > 0f, "a Sergeant's smash cracks the floor on past the wedge, a Guard's doesn't");
    }

    /// "Move along" (GuardBat.cs): a Guard bats a Rioter down the lane it showed; it hurts and shoves you, misses if you leave the lane, stops at a wall, and
    /// lies stunned; a Sergeant bats two; a hit on the Guard makes it let go; none of it with nobody to bat, or without a clear line.
    static void GuardBatTest(float dt)
    {
        var r = new GuardRig(dt, 23);
        var g = r.G;
        Enemy e = null, o = null;
        float hurt = 0f, far = 0f, stun = 0f; int flights = 0; bool held = false, flying = false; var lanes = new List<float>();
        Action<bool, int> Set = (sergeant, rioters) =>
        {
            r.Each = null; r.Clear();
            r.You = r.Home + new V2(80f, 0f);
            e = r.Put(EnemyType.Guard, r.Home + new V2(-90f, 0f)); e.BatCd = 0f; if (sergeant) e.Variant = EnemyVariant.Sergeant;
            o = null;
            for (int i = 0; i < rioters; i++) { var x = r.Put(EnemyType.Rioter, e.Pos + new V2(-20f, i % 2 == 0 ? 45f : -45f)); if (!sergeant) x.Speed = 0f; o = o ?? x; }
            float d0 = r.Me.Run.DamageTaken; hurt = far = stun = 0f; flights = 0; held = false; flying = false; lanes.Clear();
            typeof(Game).GetField("lastBat", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(g, -99f);
            r.Each = () =>
            {
                hurt = r.Me.Run.DamageTaken - d0;
                bool now = false;
                foreach (var x in g.Enemies.Values)
                    if (x.Type == EnemyType.Rioter) { held |= x.BatBy != 0; now |= !x.BatWay.IsZero; if (!x.BatWay.IsZero) far = Math.Max(far, x.Pos.DistanceTo(e.Pos)); stun = Math.Max(stun, x.StunT); }
                if (now && !flying) { flights++; lanes.Add(e.Facing); }
                flying = now;
            };
        };
        Func<bool> Done = () => flights > 0 && !flying;

        Set(false, 1);
        r.Step(3f, Done);
        Console.WriteLine("  bat: held {0}, flights {1}, hurt {2:0}, stunned {3:0.00} s", held, flights, hurt, stun);
        Check(held && flights == 1 && hurt > 0f, "a Guard hauls a Rioter in and bats it into you");
        Check(stun > Game.BatDaze - 0.1f, "the Rioter lies stunned where it lands");
        Check(e.BatCd > Game.BatEvery - 2f, "then not again for BatEvery");

        Set(false, 1);
        r.Step(3f, () => Game.BatLocked(e));
        float way = e.Facing;
        r.You += new V2(0f, 70f);
        r.Step(2f, Done);
        Console.WriteLine("  out of the lane: hurt {0:0}, it flew {1:0} px", hurt, far);
        Check(hurt == 0f && Math.Abs(MathX.WrapPi(lanes[0] - way)) < 1e-3f, "leave the lane once it's set and it misses");
        Check(Math.Abs(far - Game.BatLane) < 25f, "a Rioter that hits nobody flies to the lane's end");

        Set(true, 2);
        r.Step(4f, () => flights >= 2 && !flying);
        Check(flights == 2, "a Sergeant bats two, one after the other (" + flights + ")");

        Set(false, 0);
        r.Step(1.5f);
        Check(!held && flights == 0 && e.LarderStage != Game.BatWinding, "with no Rioter by it, no bat");

        Set(false, 1);
        r.Step(3f, () => held);
        r.Step(0.2f);
        Check(Game.WindingUp(e), "hauling one in is a wind-up a hit can counter");
        typeof(Game).GetMethod("CancelAttack", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(g, new object[] { e });
        r.Step(0.6f);
        Check(flights == 0 && o.BatBy == 0, "countered, it lets the Rioter go");

        Set(false, 1);
        r.Step(3f, () => held);
        e.Hp = 0f;
        r.Step(1f);
        Check(flights == 0 && o.BatBy == 0 && o.Hp > 0f, "killed, it lets the Rioter go");

        // On a shield: nothing gets through.
        Set(false, 1);
        var watch = r.Each;
        r.Each = () => { watch(); g.HoldParry = true; r.Me.ParryHp = 100f; r.Me.ParryBroken = 0f; r.Me.Aim = MathX.Pi; };
        r.Step(3f, Done);
        Check(flights == 1 && hurt == 0f, "a shield stops a batted Rioter (" + hurt.ToString("0") + ")");
        g.HoldParry = false;
    }
    /// A Guard's rally (RiotBrains.cs): a Rioter near a Guard runs GuardRallySpeedUp faster than one alone.
    static void GuardRallyTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var queueField = typeof(Game).GetField("spawnQueue", flags);
        var s = StartPlain(dt, 23);
        var g = s[0].Game;
        Run(s, dt, 8f, () => g.State == MatchState.Fighting);
        ((List<EnemyType>)queueField.GetValue(g)).Clear(); ClearSquads(g);
        foreach (var e0 in g.Enemies.Values) e0.Hp = 0f;
        Run(s, dt, 0.3f);
        g.Bullets.Clear(); g.DevSetGod(1, true);
        var me = g.Players[1]; var friend = g.Players[2];
        Func<bool, float> Pace = withGuard =>
        {
            me.Pos = new V2(1500f, 450f); friend.Downed = true;
            var r = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Rioter, new V2(300f, 450f), 0f, 0, false });
            Enemy guard = null;
            if (withGuard) { guard = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Guard, new V2(300f, 450f), 0f, 0, false }); guard.SpawnT = 0f; guard.Hp = guard.MaxHp = 1e6f; }
            r.SpawnT = 0f; r.Hp = r.MaxHp = 1e6f;
            V2 start = r.Pos;
            Run(s, dt, 1f, null, () => { me.Pos = new V2(1500f, 450f); if (guard != null) guard.Pos = r.Pos + new V2(-110f, 0f); });
            float d = r.Pos.DistanceTo(start);
            r.Hp = 0f; if (guard != null) guard.Hp = 0f;
            Run(s, dt, 0.3f);
            return d;
        };
        float alone = Pace(false), rallied = Pace(true);
        Console.WriteLine("  guard rally: rioter 1 s alone {0:0} px, with a guard {1:0} px", alone, rallied);
        Check(alone > 20f && rallied > alone * 1.1f, "a Rioter beside a Guard runs faster than one alone");
    }
    /// The Rioter crowd (RiotBrains.cs): Rioters touching you slow your walk, compounding, barely with one, a lot with a pile.
    static void RioterCrowdTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var queueField = typeof(Game).GetField("spawnQueue", flags);
        var s = StartPlain(dt, 29);
        var g = s[0].Game;
        Run(s, dt, 8f, () => g.State == MatchState.Fighting);
        ((List<EnemyType>)queueField.GetValue(g)).Clear(); ClearSquads(g);
        foreach (var e0 in g.Enemies.Values) e0.Hp = 0f;
        Run(s, dt, 0.3f);
        var me = g.Players[1];
        me.Pos = new V2(800f, 450f);
        Check(Math.Abs(g.CrowdSlow(me) - 1f) < 1e-4f, "no Rioters: no slow");
        var far = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Rioter, me.Pos + new V2(80f, 0f), 0f, 0, false });
        far.SpawnT = 0f; far.Pos = me.Pos + new V2(80f, 0f);
        Check(Math.Abs(g.CrowdSlow(me) - 1f) < 1e-4f, "a Rioter 80 px off doesn't slow you");
        var ring = new List<Enemy>();
        float[] at = new float[11];
        for (int i = 0; i < 10; i++)
        {
            var r = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Rioter, me.Pos, 0f, 0, false });
            r.SpawnT = 0f; r.Pos = me.Pos + V2.FromAngle(i * 0.628f) * (me.Def.BodyR + r.Radius + 2f);
            ring.Add(r);
            at[i + 1] = g.CrowdSlow(me);
        }
        Console.WriteLine("  rioter crowd: speed x{0:0.00} with 1, x{1:0.00} with 3, x{2:0.00} with 6, x{3:0.00} with 10", at[1], at[3], at[6], at[10]);
        Check(at[1] > 0.93f && at[1] < 1f, "one Rioter on you is barely felt");
        Check(at[6] < at[3] && at[3] < at[1], "each Rioter on you slows you more");
        Check(at[10] < 0.72f && at[10] >= Game.CrowdSlowMin, "a pile of Rioters slows you a lot, down to the floor");
    }
    /// Rioter bottles (RiotBrains.cs): only some Rioters carry one; they throw at a player 110-300 px away, a plain Rioter never does.
    static void RioterBottleTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var queueField = typeof(Game).GetField("spawnQueue", flags);
        var s = StartPlain(dt, 29);
        var g = s[0].Game;
        Run(s, dt, 8f, () => g.State == MatchState.Fighting);
        ((List<EnemyType>)queueField.GetValue(g)).Clear(); ClearSquads(g);
        var anchor = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, new V2(1500f, 80f), 0f, 0, false });  // keeps the wave fighting
        foreach (var e0 in g.Enemies.Values) if (e0 != anchor) e0.Hp = 0f;
        Run(s, dt, 0.3f, null, () => { anchor.FrozenT = 1f; anchor.FireT = 99f; anchor.Pos = new V2(1500f, 80f); });
        g.Bullets.Clear(); g.DevSetGod(1, true);
        var me = g.Players[1]; var friend = g.Players[2];
        int bottlers = 0, total = 40, early = 0;
        int wave0 = g.Wave; g.Wave = Game.BottleFromWave - 1;
        for (int i = 0; i < total; i++) { var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Rioter, new V2(100f, 100f), 0f, 0, false }); if (Game.BottleRioter(e)) early++; e.Hp = 0f; }
        Check(early == 0, "no Rioter carries a bottle before wave 6 (" + early + " of " + total + ")");
        // The Campaign counts the wave the player sees: its waves 5 and 6 are both the track's wave 3 (and not wave 6 itself, its 11 and 12).
        Func<int> campaignBottlers = () =>
        {
            int with = 0;
            for (int i = 0; i < total; i++) { var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Rioter, new V2(100f, 100f), 0f, 0, false }); if (Game.BottleRioter(e)) with++; e.Hp = 0f; }
            return with;
        };
        bool long0 = g.LongRun; int leg0 = g.Leg;
        g.LongRun = true; g.Wave = Game.BottleFromWave / 2; g.Leg = 0;
        Check(g.LongLegs && g.ShownWave == Game.BottleFromWave - 1, "the bottle test's Campaign is on wave 5");
        int camp1 = campaignBottlers();
        g.Leg = 1;
        int camp2 = campaignBottlers();
        Check(camp1 == 0 && camp2 > 0, "a Campaign's Rioters have no bottles on wave 5, some from wave 6 (" + camp1 + ", " + camp2 + " of " + total + ")");
        g.LongRun = long0; g.Leg = leg0;
        g.Wave = Math.Max(Game.BottleFromWave, wave0);
        for (int i = 0; i < total; i++) { var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Rioter, new V2(100f, 100f), 0f, 0, false }); if (Game.BottleRioter(e)) bottlers++; e.Hp = 0f; }
        Run(s, dt, 0.3f);
        Check(bottlers >= 4 && bottlers <= 22, "some Rioters carry a bottle, not all (" + bottlers + " of " + total + ")");
        float bottleReach = 0f;
        bool keptBottle = true;
        Func<bool, int> Throws = want =>
        {
            Enemy r; int tries = 0;
            do { r = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Rioter, new V2(1200f, 450f), 0f, 0, false }); if (Game.BottleRioter(r) == want) break; r.Hp = 0f; } while (++tries < 400);
            r.SpawnT = 0f; r.Hp = r.MaxHp = 1e6f; r.Speed = 0f;
            friend.Downed = true; g.Bullets.Clear();
            var seen = new HashSet<int>(); float reach = 0f;
            Run(s, dt, 10f, null, () => { anchor.FrozenT = 1f; anchor.FireT = 99f; anchor.Pos = new V2(1500f, 80f); me.Pos = new V2(1000f, 450f); r.Pos = new V2(1200f, 450f); foreach (var b in g.Bullets.Values) if (b.Kind == Defs.BottleShot) { seen.Add(b.Id); reach = Math.Max(reach, b.Pos.DistanceTo(r.Pos)); } });
            if (want) keptBottle = Game.BottleRioter(r);
            r.Hp = 0f; Run(s, dt, 0.3f);
            if (want) bottleReach = reach;
            return seen.Count;
        };
        int thrown = Throws(true), plain = Throws(false);
        Console.WriteLine("  bottles in 10 s: bottle rioter {0}, plain rioter {1}", thrown, plain);
        Check(thrown == 1, "a bottle Rioter throws its one bottle, once");
        Check(!keptBottle, "after its throw it has no bottle left");
        Check(plain == 0, "a plain Rioter never throws");
        Check(bottleReach > 150f, "a bottle flies straight out, not in circles (got " + bottleReach.ToString("0") + " px from the thrower)");

        // A wall between: no throw (it can't aim through it), and it keeps its bottle.
        g.DevSetLayout(HubCross);
        Solid wall = default(Solid);
        bool found = false;
        foreach (var so in g.ActiveLayout.Solids)
            if (!so.Edge && !so.Round && (!found || Math.Min(so.HW, so.HH) < Math.Min(wall.HW, wall.HH))) { wall = so; found = true; }
        Check(found, "the Cross floor plan has a wall to hide behind");
        if (found)
        {
            V2 across = wall.HW <= wall.HH ? new V2(1f, 0f) : new V2(0f, 1f);
            float off = (wall.HW <= wall.HH ? wall.HW : wall.HH) + 70f;
            V2 rAt = wall.Pos - across * off, meAt = wall.Pos + across * off;
            Enemy r; int tries = 0;
            do { r = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Rioter, rAt, 0f, 0, false }); if (Game.BottleRioter(r)) break; r.Hp = 0f; } while (++tries < 400);
            r.SpawnT = 0f; r.Hp = r.MaxHp = 1e6f; r.Speed = 0f; r.LarderCd = 0f;
            g.Bullets.Clear();
            int walled = 0; bool wound = false;
            Run(s, dt, 6f, null, () => { anchor.FrozenT = 1f; anchor.FireT = 99f; anchor.Pos = new V2(1500f, 80f); me.Pos = meAt; r.Pos = rAt; wound |= r.Phase == 1; foreach (var b in g.Bullets.Values) if (b.Kind == Defs.BottleShot) walled++; });
            Console.WriteLine("  through a wall ({0:0} px apart): bottles {1}", rAt.DistanceTo(meAt), walled);
            Check(rAt.DistanceTo(meAt) <= Game.BottleMax, "the wall test is within bottle range");
            Check(walled == 0 && !wound, "a Rioter doesn't wind up or throw a bottle through a wall");
            Check(Game.BottleRioter(r), "it keeps its bottle for when it sees you");
            r.Hp = 0f; Run(s, dt, 0.3f);
        }
        g.DevSetLayout(LayoutId.Open);

        // A bottle that hits cuts: a short bleed. A parried one smashes: nothing comes back, no cut.
        g.DevSetGod(1, false); friend.Downed = true; g.Bullets.Clear();
        foreach (var e0 in g.Enemies.Values) e0.Hp = 0f;
        Run(s, dt, 0.3f);
        me.Pos = new V2(1000f, 450f); me.Hp = me.MaxHp; me.InvulnT = 0f; me.Parrying = false; me.BleedT = 0f;
        var cut = typeof(Game).GetMethod("ShotHitsPlayer", flags);
        var bot = (Bullet)typeof(Game).GetMethod("SpawnBullet", flags).Invoke(g, new object[] { Defs.BottleShot, me.Pos, new V2(0f, 0f), 0f, 1f, Defs.BulletDamage(Defs.BottleShot), 0, false, 0f });
        cut.Invoke(g, new object[] { me, bot });
        Check(me.BleedT > 2f, "a bottle that hits leaves you bleeding (" + me.BleedT.ToString("0.0") + " s)");
        float hp0 = me.Hp;
        Run(s, dt, 0.2f, null, () => { anchor.FrozenT = 1f; anchor.FireT = 99f; anchor.Pos = new V2(1500f, 80f); me.Pos = new V2(1000f, 450f); });
        me.InvulnT = 0f;
        float afterHit = me.Hp;
        Run(s, dt, 3.5f, null, () => { anchor.FrozenT = 1f; anchor.FireT = 99f; anchor.Pos = new V2(1500f, 80f); me.Pos = new V2(1000f, 450f); });
        Check(me.BleedT <= 0f, "the bleed runs out");
        Check(me.Hp < afterHit - 3f, "the bleed hurts a little over its time (" + (afterHit - me.Hp).ToString("0.0") + " hp)");
        g.Bullets.Clear(); me.BleedT = 0f; me.Parrying = true; me.ParryBroken = 0f; me.Aim = 0f; me.Hp = me.MaxHp; me.InvulnT = 0f;
        var bot2 = (Bullet)typeof(Game).GetMethod("SpawnBullet", flags).Invoke(g, new object[] { Defs.BottleShot, me.Pos + new V2(me.Def.BodyR + 6f, 0f), new V2(-330f, 0f), 0f, 1f, Defs.BulletDamage(Defs.BottleShot), 0, false, 0f });
        var reflects = (List<Bullet>)typeof(Game).GetField("reflects", flags).GetValue(g);
        reflects.Clear();
        bool stopped = (bool)typeof(Game).GetMethod("ShieldsStop", flags).Invoke(g, new object[] { me, bot2 });
        Check(stopped && reflects.Count == 0, "a parried bottle smashes on the shield, nothing is sent back");
        Check(me.BleedT <= 0f, "a parried bottle doesn't cut");
    }
}
