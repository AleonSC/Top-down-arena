using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arena;

// The skill rewards (Docs/SkillRewards.md): the perfect dodge, the opening a perfect parry leaves, counter hits, Flow and
// the boss grades. One host and one guest; enemies are put where the test wants them and hold their fire.
static partial class Program
{
    sealed class SkillRig
    {
        public Session Host, Client;
        public Game G;
        public Player Me, Friend, FriendOwn;
        public V2 MePos = new V2(400f, 300f), FriendPos = new V2(400f, 700f);
        public bool Pin = true;  // hold everyone in place
        public float Dt;
        public Action Each;
        const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
        static readonly MethodInfo Shoot = typeof(Game).GetMethod("SpawnBullet", F), Spawn = typeof(Game).GetMethod("SpawnEnemyAt", F), Hurt = typeof(Game).GetMethod("HurtEnemy", F),
            Dmg = typeof(Game).GetMethod("Damage", F);
        static readonly FieldInfo Src = typeof(Game).GetField("dmgSrc", F);

        public void Step(float secs, PlayerInput? mine = null, PlayerInput? theirs = null)
        {
            for (int f = 0; f < Math.Max(1, (int)Math.Round(secs / Dt)); f++)
            {
                if (Pin)
                {
                    Me.Pos = MePos;
                    Friend.Pos = FriendOwn.Pos = FriendPos;
                }
                Each?.Invoke();
                Host.Poll();
                Client.Poll();
                G.FixedStep(Dt, f == 0 && mine.HasValue ? mine.Value : new PlayerInput { AimAt = MePos + new V2(100f, 0f) });
                Client.Game.FixedStep(Dt, f == 0 && theirs.HasValue ? theirs.Value : new PlayerInput { AimAt = FriendPos + new V2(100f, 0f) });
            }
            Client.Poll();
        }

        public Bullet Shot(V2 from, V2 vel, int shooter = 0)
        {
            var b = (Bullet)Shoot.Invoke(G, new object[] { Defs.SmallShot, from, vel, 0f, 3f, 5f, 0, false, 0f });
            b.ShooterId = shooter;
            return b;
        }

        public Enemy Put(EnemyType type, V2 at)
        {
            var e = (Enemy)Spawn.Invoke(G, new object[] { type, at, 0f, 0, false });
            e.SpawnT = 0f;
            e.Pos = at;
            e.Hp = e.MaxHp = 1000f;
            e.FireT = 99f;
            return e;
        }

        /// A 10-damage weapon hit (or another source) by player `id`; how much health it took.
        public float Hit(Enemy e, int id = 1, string src = "weapon", float dmg = 10f)
        {
            float hp = e.Hp;
            object was = Src.GetValue(G);
            Src.SetValue(G, src);
            Hurt.Invoke(G, new object[] { e, dmg, id });
            Src.SetValue(G, was);
            return hp - e.Hp;
        }

        public void Damage(Player p, float amount)
        {
            p.InvulnT = 0f;
            Dmg.Invoke(G, new object[] { p, amount, "Test" });
        }

        public void Clear()
        {
            G.Bullets.Clear();
            foreach (var e in G.Enemies.Values.ToList())
                G.Enemies.Remove(e.Id);
            Me.InvulnT = Friend.InvulnT = 0f;
        }
    }

    static SkillRig SkillStart(float dt)
    {
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Host", Role.Dps, 0, 0, Kit.Soldier);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 0, Kit.Knight);
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(new[] { host, client }, dt, 6, () => g.State == MatchState.Fighting);
        g.Bot = client.Game.Bot = false;
        var rig = new SkillRig { Host = host, Client = client, G = g, Me = g.Players[1], Friend = g.Players[2], FriendOwn = client.Game.Me, Dt = dt };
        rig.Clear();
        return rig;
    }

    static void PerfectDodgeTest(float dt)
    {
        var r = SkillStart(dt);
        var g = r.G;
        var keep = r.Put(EnemyType.Grunt, new V2(1500f, 950f));  // (the wave goes on)
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(g);
        r.Each = () => { queue.Clear(); ClearSquads(g); keep.Hp = keep.MaxHp; keep.Pos = new V2(1500f, 950f); keep.FireT = 99f; };  // (nobody else walks in)
        r.Me.Stats.DamageTaken = 0f; r.Friend.Stats.DamageTaken = 0f;
        Func<Player, float> ult = p => p.Slots[Upgrades.UltSlot].Timer;
        Action<Player> ultOn = p => { p.Slots[Upgrades.UltSlot].Charges = 0; p.Slots[Upgrades.UltSlot].Timer = 40f; };
        Func<PlayerInput> dodge = () => new PlayerInput { Move = new V2(0f, -1f), Dodge = true, AimAt = r.MePos + new V2(100f, 0f) };
        FieldInfo cd = typeof(Game).GetField("dodgeCd", BindingFlags.NonPublic | BindingFlags.Instance);
        Action rest = () => { r.Pin = true; r.Step(1.4f); r.G.Bullets.Clear(); r.Me.InvulnT = 0f; r.Pin = false; ultOn(r.Me); };

        // A shot that crosses the spot you left inside the window.
        rest();
        float edge = r.Me.Def.HitR + 5f;
        r.Shot(r.MePos + new V2(-edge - 20f, 0f), new V2(400f, 0f));  // lands in about 0.05 s
        int n = r.Me.Run.PerfectDodges;
        r.Step(0.15f, dodge());
        Check(r.Me.Run.PerfectDodges == n + 1, "a dodge just before a shot lands is a perfect one (" + (r.Me.Run.PerfectDodges - n) + ")");
        Check((float)cd.GetValue(g) <= 0f, "it gives the dodge back at once");
        Check(Math.Abs(40f - ult(r.Me) - (0.15f + Game.PerfectDodgeUlt)) < 0.05f, "and takes " + Game.PerfectDodgeUlt + " s off the ultimate (" + (40f - ult(r.Me)).ToString("0.00") + ")");

        // The dodge it gave back can't be a perfect one.
        r.Pin = true; r.Step(dt); r.Pin = false;
        n = r.Me.Run.PerfectDodges;
        r.Me.InvulnT = 0f;
        r.Shot(r.MePos + new V2(-edge - 20f, 0f), new V2(400f, 0f));
        r.Step(0.15f, dodge());
        Check(r.Me.Run.PerfectDodges == n && (float)cd.GetValue(g) > 0f, "the free dodge isn't perfect again, and starts the cooldown");

        // Too early: the shot gets there after the window.
        rest();
        n = r.Me.Run.PerfectDodges;
        r.Shot(r.MePos + new V2(-edge - 400f * 0.3f, 0f), new V2(400f, 0f));
        r.Step(0.5f, dodge());
        Check(r.Me.Run.PerfectDodges == n && (float)cd.GetValue(g) > 0f, "a dodge 0.3 s early is an ordinary one");

        // A shot that was going to miss: nothing.
        rest();
        n = r.Me.Run.PerfectDodges;
        r.Shot(r.MePos + new V2(-edge - 20f, 40f), new V2(400f, 0f));
        r.Step(0.15f, dodge());
        Check(r.Me.Run.PerfectDodges == n, "a shot that was going to miss doesn't count");

        // A lunger's leap.
        rest();
        n = r.Me.Run.PerfectDodges;
        var l = r.Put(EnemyType.Lunger, r.MePos + new V2(-50f, 0f));
        l.Phase = 2; l.PhaseT = 0.3f; l.Facing = 0f;
        r.Step(0.15f, dodge());
        Check(r.Me.Run.PerfectDodges == n + 1, "dodging a Lunger's leap as it lands is perfect too");
        g.Enemies.Remove(l.Id);

        // A guest's: its own game gets the dodge back.
        r.Pin = true; r.Step(1.4f); g.Bullets.Clear(); r.Pin = false;
        ultOn(r.Friend); ultOn(r.FriendOwn);
        r.Friend.InvulnT = 0f;
        r.Shot(r.FriendPos + new V2(-r.Friend.Def.HitR - 5f - 26f, 0f), new V2(400f, 0f));
        n = r.Friend.Run.PerfectDodges;
        r.Step(0.2f, null, new PlayerInput { Move = new V2(0f, -1f), Dodge = true, AimAt = r.FriendPos + new V2(100f, 0f) });
        r.Step(0.05f);
        Check(r.Friend.Run.PerfectDodges == n + 1 && r.FriendOwn.PerfectDodges == 1, "a guest's perfect dodge counts on the host and reaches its own game");
        Check((float)cd.GetValue(r.Client.Game) <= 0f && 40f - ult(r.FriendOwn) > Game.PerfectDodgeUlt, "its own game gets the dodge back and the ultimate's share");
        r.Host.Leave(""); r.Client.Leave("");
    }

    static void ParryOpenTest(float dt)
    {
        var r = SkillStart(dt);
        var g = r.G;
        var foe = r.Put(EnemyType.Grunt, r.MePos + new V2(300f, 0f));
        r.Each = () => { foe.Pos = r.MePos + new V2(300f, 0f); foe.FireT = 99f; };
        g.HoldParry = false;
        r.Step(1f);
        float plain = r.Hit(foe), plain2 = r.Hit(foe, 2);
        var others = new HashSet<int>(g.Bullets.Keys);
        r.Shot(r.MePos + new V2(-200f, 300f), new V2(20f, 0f), foe.Id);  // (another round, far off: it must stay in step on both screens)
        int far = g.Bullets.Keys.First(id => !others.Contains(id));
        Func<float> Apart = () =>
        {
            Bullet here, there;
            return g.Bullets.TryGetValue(far, out here) && r.Client.Game.Bullets.TryGetValue(far, out there) ? (there.Life - here.Life) / dt : 99f;
        };
        r.Step(dt);
        float apart = Apart();
        r.Shot(r.MePos + new V2(60f, 0f), new V2(-300f, 0f), foe.Id);
        g.HoldParry = true;
        r.Step(0.15f);
        g.HoldParry = false;
        Check(r.Me.Run.PerfectParries == 1 && foe.OpenT > Game.ParryOpenTime - 0.3f, "a perfect parry leaves the shooter open (" + foe.OpenT.ToString("0.00") + " s)");
        Check(Math.Abs(r.Hit(foe) - plain * Game.ParryOpenMult) < 0.01f && Math.Abs(r.Hit(foe, 2) - plain2 * Game.ParryOpenMult) < 0.01f, "it takes " + Game.ParryOpenMult + "x from everyone while it's open");
        r.Step(0.2f);
        Enemy seen;
        Check(r.Client.Game.Enemies.TryGetValue(foe.Id, out seen) && seen.Open, "a guest sees it open");
        r.Step(0.3f);
        Check(Math.Abs(Apart() - apart) < 0.02f, "the slowed world slows a guest's rounds just as long as the host's (" + (Apart() - apart).ToString("0.00") + " ticks off)");
        r.Step(Game.ParryOpenTime);
        Check(foe.OpenT <= 0f && Math.Abs(r.Hit(foe) - plain) < 0.01f, "it closes after " + Game.ParryOpenTime + " s");

        // A boss: open once every ParryOpenTime + BossOpenGap.
        var up = typeof(Game).GetMethod("OpenUp", BindingFlags.NonPublic | BindingFlags.Instance);
        var boss = r.Put(EnemyType.Warden, new V2(1400f, 900f));
        up.Invoke(g, new object[] { boss });
        Check(boss.OpenT == Game.ParryOpenTime, "a boss opens too");
        boss.OpenT = 0f;
        up.Invoke(g, new object[] { boss });
        Check(boss.OpenT == 0f && boss.OpenGapT > 0f, "but not again until its gap is over");
        boss.OpenGapT = 0f;
        up.Invoke(g, new object[] { boss });
        Check(boss.OpenT == Game.ParryOpenTime, "then it can");
        r.Host.Leave(""); r.Client.Leave("");
    }

    static void CounterHitTest(float dt)
    {
        var r = SkillStart(dt);
        var g = r.G;
        var keep = r.Put(EnemyType.Grunt, new V2(1500f, 950f));
        r.Each = () => { keep.Hp = keep.MaxHp; keep.Pos = new V2(1500f, 950f); keep.FireT = 99f; };
        r.Step(0.6f);
        float plain = r.Hit(keep);
        r.Step(0.6f);

        // A shooter glowing.
        var e = r.Put(EnemyType.Grunt, r.MePos + new V2(200f, 0f));
        e.Winding = true; e.FireT = 0.1f;
        float took = r.Hit(e);
        Check(Math.Abs(took - plain - e.MaxHp * Game.CounterShare) < 1f, "a hit on a glowing shooter deals " + Game.CounterShare * 100f + "% of its health on top (" + took.ToString("0") + ")");
        Check(!e.Winding && e.DazeT > 0f && e.FireT > 1f && r.Me.Run.Counters == 1, "its volley is lost and it's dazed");
        e.Winding = true; e.DazeT = 0f;
        Check(Math.Abs(r.Hit(e) - plain) < 1f, "not twice in a row");
        e.CounterGapT = 0f; e.Winding = true;
        Check(Math.Abs(r.Hit(e) - plain) < 1f, "nor by a stream of hits already on it");
        r.Step(0.6f);
        e.CounterGapT = 0f; e.DazeT = 0f; e.Winding = true;
        Check(Math.Abs(r.Hit(e, 1, "minion") - plain) < 1f && Math.Abs(r.Hit(e, 1, null) - plain) < 1f, "a minion or a burn doesn't counter");
        Check(r.Hit(e, 1, "shot") > plain * 5f && r.Me.Run.Counters == 2, "but doesn't spoil one either, and an ability's shot does");
        Check(Math.Abs(r.Hit(keep) - plain) < 1f, "an enemy that isn't winding up takes the usual");

        // An elite: half.
        var el = r.Put(EnemyType.Grunt, r.MePos + new V2(200f, 60f));
        el.Elite = true; el.Winding = true;
        Check(Math.Abs(r.Hit(el) - plain - el.MaxHp * Game.CounterShare * 0.5f) < 2f, "an elite takes half that");

        // One that never shoots doesn't glow as its fire timer runs out, so there's nothing to counter; a shooter does.
        foreach (var kind in new[] { EnemyType.Grunt, EnemyType.Pylon, EnemyType.Grounder, EnemyType.GravityWell })
        {
            r.Clear();
            var o = r.Put(kind, r.MePos + new V2(260f, 0f));
            bool glowed = false;
            r.Each = () => { foreach (var x in g.Enemies.Values) glowed |= x.Winding; };
            o.FireT = 0.8f;
            r.Step(1.2f);
            Check(glowed == (kind == EnemyType.Grunt), kind + (kind == EnemyType.Grunt ? " glows before its volley" : " never shoots, so it never glows"));
        }
        r.Each = () => { keep.Hp = keep.MaxHp; keep.Pos = new V2(1500f, 950f); keep.FireT = 99f; };

        // Every melee wind-up goes back to rest, and none of them lands.
        var kinds = new Dictionary<EnemyType, Action<Enemy>>
        {
            { EnemyType.Lunger, o => { o.Phase = 1; o.PhaseT = 0.3f; } },
            { EnemyType.Fencer, o => { o.Phase = 1; o.PhaseT = 0.3f; } },
            { EnemyType.Acolyte, o => { o.Phase = 1; o.PhaseT = 0.3f; } },
            { EnemyType.HookThrower, o => { o.Phase = 1; o.PhaseT = 0.3f; } },
            { EnemyType.Thug, o => { o.LarderStage = Game.LarderWinding; o.LarderT = 0.3f; } },
            { EnemyType.Butcher, o => { o.LarderStage = Game.LarderWinding; o.LarderT = 0.3f; } },
            { EnemyType.Gulper, o => { o.LarderStage = Game.LarderWinding; o.LarderT = 0.3f; } },
            { EnemyType.Guard, o => { o.LarderStage = Game.BatonWinding; o.LarderT = 0.3f; } },
            { EnemyType.Pulsar, o => { o.Phase = 1; o.PhaseT = 0.5f; } },
            { EnemyType.Heliograph, o => { o.Phase = 1; o.PhaseT = 0.5f; } },
            { EnemyType.Gnomon, o => { o.Phase = 1; o.PhaseT = 0.5f; } },
        };
        foreach (var kv in kinds)
        {
            r.Clear();
            keep = r.Put(EnemyType.Grunt, new V2(1500f, 950f));
            var o = r.Put(kv.Key, r.MePos + new V2(70f, 0f));
            r.Me.Hp = r.Me.MaxHp;
            float dealt0 = r.Me.Run.DamageTaken;
            kv.Value(o);
            int c = r.Me.Run.Counters;
            Check(Game.WindingUp(o), kv.Key + " is winding up");
            r.Hit(o);
            Check(r.Me.Run.Counters == c + 1 && !Game.WindingUp(o), "a hit counters a " + kv.Key + " and its wind-up is over");
            r.Step(0.5f);
            Check(r.Me.Run.DamageTaken == dealt0, "a countered " + kv.Key + "'s attack never lands (" + (r.Me.Run.DamageTaken - dealt0).ToString("0") + ")");
        }

        // Bosses never.
        r.Clear();
        r.Put(EnemyType.Grunt, new V2(1500f, 950f));
        var boss = r.Put(EnemyType.Warden, new V2(1000f, 600f));
        boss.Winding = true;
        int before = r.Me.Run.Counters;
        r.Hit(boss);
        Check(r.Me.Run.Counters == before, "a boss can't be countered");
        r.Host.Leave(""); r.Client.Leave("");
    }

    static void FlowTest(float dt)
    {
        var r = SkillStart(dt);
        var g = r.G;
        var keep = r.Put(EnemyType.Grunt, new V2(1500f, 950f));
        r.Each = () => { keep.Hp = keep.MaxHp; keep.Pos = new V2(1500f, 950f); keep.FireT = 99f; };
        r.Me.Flow = 0f;
        Check(Game.FlowMult(r.Me) == 1f, "an empty Flow bar leaves the score alone");
        Func<float, int> kill = flow =>
        {
            r.Me.Flow = flow;
            var e = r.Put(EnemyType.Grunt, new V2(1200f, 900f));
            e.Score = 100;
            int s0 = g.Score;
            r.Hit(e, 1, "weapon", 5000f);
            r.Step(0.05f);
            return g.Score - s0;
        };
        int at0 = kill(0f);
        Check(at0 > 0 && r.Me.Flow == Game.FlowKill, "a kill adds " + Game.FlowKill + " Flow (" + r.Me.Flow + ")");
        int at100 = kill(100f);
        Check(at100 == at0 * 4 && r.Me.Flow == 100f, "a full bar makes a kill worth x4 (" + at0 + " -> " + at100 + "), and it tops out at 100");
        r.Step(1f);
        Check(r.Me.Flow == 100f, "it doesn't drain with time");
        r.Damage(r.Me, 5f);
        Check(Math.Abs(r.Me.Flow - 50f) < 0.01f, "a hit halves it");
        typeof(Game).GetMethod("DamageOverTime", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(g, new object[] { r.Me, 2f, "Test" });
        Check(Math.Abs(r.Me.Flow - 50f) < 0.01f, "a burn's tick doesn't");
        r.Friend.Flow = 73f;
        r.Step(0.3f);
        Check(Math.Abs(r.FriendOwn.Flow - 73f) < 0.6f && Math.Abs(r.Client.Game.Players[1].Flow - 50f) < 0.6f, "guests see everyone's Flow");
        float t0 = r.Me.Run.FlowTime;
        Check(t0 > 1f && r.Me.Run.FlowShare > 0f && r.Me.Run.FlowShare <= 1f, "the run keeps its average (" + r.Me.Run.FlowShare.ToString("0.00") + ")");
        r.Me.ReviveToken = false;
        r.Damage(r.Me, 99999f);
        Check(r.Me.Downed && r.Me.Flow == 0f, "going down empties it");

        // Rank XP: up to half the wave XP again, and the grades.
        var st = new RunStats { FlowSum = 5000f, FlowTime = 100f };
        var plain = Rank.Award(false, 10, 2, 0, RunMod.None, DifficultyLevel.Normal);
        var half = Rank.Award(false, 10, 2, 0, RunMod.None, DifficultyLevel.Normal, st);
        Check(half.Total - plain.Total == 50 && half.Lines.Any(l => l.Label == "Flow" && l.Xp == 50), "an average of half a bar over 10 waves is worth 50 XP");
        st.Grades.Add(BossGrade.Flawless); st.Grades.Add(BossGrade.S); st.Grades.Add(BossGrade.S);
        var graded = Rank.Award(false, 10, 2, 0, RunMod.None, DifficultyLevel.Normal, st);
        Check(graded.Total - half.Total == Rank.GradeXp(BossGrade.Flawless) + 2 * Rank.GradeXp(BossGrade.S) && graded.Lines.Any(l => l.Detail == "Flawless, 2 S"), "and boss grades pay on top");
        Check(Rank.Award(false, 10, 2, 0, RunMod.None, DifficultyLevel.Normal, st, 1).Total - half.Total == 2 * Rank.GradeXp(BossGrade.S), "a grade already paid isn't paid twice");
        r.Host.Leave(""); r.Client.Leave("");
    }

    static void BossGradesTest(float dt)
    {
        Check(Game.GradeFor(0f, false) == BossGrade.Flawless && Game.GradeFor(0.2f, false) == BossGrade.S && Game.GradeFor(0.7f, false) == BossGrade.A
            && Game.GradeFor(1.4f, false) == BossGrade.B && Game.GradeFor(1.6f, false) == BossGrade.C && Game.GradeFor(0.1f, true) == BossGrade.B, "the grades by health lost; going down caps it at a B");

        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = -5 }, port, false, "Host", Role.Dps, 0, 0, Kit.Soldier);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 0, Kit.Knight);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.ProfileOverride = new Profile(); client.Game.ProfileOverride = new Profile();
        Run(s, dt, 12, () => { var b = Find(host, EnemyType.Warden); return b != null && b.SpawnT <= 0f; });
        g.Bot = client.Game.Bot = false;
        var me = g.Players[1]; var friend = g.Players[2];
        me.InvulnT = 999f;  // (not god mode: that would leave the run out of the profile)
        var dmg = typeof(Game).GetMethod("Damage", BindingFlags.NonPublic | BindingFlags.Instance);
        friend.FightTaken = 0f; me.FightTaken = 0f;
        friend.InvulnT = 0f; friend.ShieldHp = 0f;
        float hp = friend.Hp;
        dmg.Invoke(g, new object[] { friend, friend.MaxHp * 0.1f, "Test" });
        float share = (hp - friend.Hp) / friend.MaxHp;
        friend.InvulnT = 999f;
        Check(Math.Abs(friend.FightTaken - share) < 0.01f && share > 0f, "health lost in the fight is counted (" + friend.FightTaken.ToString("0.00") + ")");
        Run(s, dt, 30, () => me.Run.Grades.Count > 0 && g.State == MatchState.Intermission, () =>
        {
            foreach (var e in g.Enemies.Values)
                if (e.SpawnT <= 0f) { e.Hp = 0f; e.LastHitBy = 1; }
        });
        Run(s, dt, 1f);
        Check(me.Run.Grades.Count == 1 && me.Run.Grades[0] == BossGrade.Flawless, "untouched: Flawless (" + string.Join(",", me.Run.Grades) + ")");
        Check(friend.Run.Grades.Count == 1 && friend.Run.Grades[0] == Game.GradeFor(share, false), "the other's own grade (" + string.Join(",", friend.Run.Grades) + ")");
        var rep = client.Game.WaveReport;
        Check(rep != null && rep.For(1) != null && rep.For(1).Grade == BossGrade.Flawless && rep.For(2).Grade == friend.Run.Grades[0], "the wave report brings them to every game");
        Check(g.Profile.BestGrade(EnemyType.Warden) == BossGrade.Flawless && client.Game.Profile.BestGrade(EnemyType.Warden) == friend.Run.Grades[0], "each game's profile keeps its own player's grade");
        Run(s, dt, 1.5f);
        Check(client.Game.Players[1].Run.Grades.Count == 1, "and the live run stats");

        // Saved with the run, and the profile keeps the best.
        var seat = new SeatSave { Name = "A", Role = Role.Dps, Kit = Kit.Soldier, Flow = 42f };
        seat.Run.Grades.Add(BossGrade.S); seat.Run.Grades.Add(BossGrade.C); seat.Run.PerfectDodges = 3; seat.Run.Counters = 7; seat.Run.FlowSum = 12f; seat.Run.FlowTime = 4f;
        var save = new RunSave { Id = "t", Wave = 6 };
        save.Seats.Add(seat);
        var back = RunSave.Parse(save.ToText(), "t");
        var bs = back.Seats[0];
        Check(bs.Flow == 42f && bs.Run.Grades.Count == 2 && bs.Run.Grades[0] == BossGrade.S && bs.Run.PerfectDodges == 3 && bs.Run.Counters == 7 && bs.Run.FlowShare > 0f, "a run save keeps Flow, the counts and the grades");
        var p = new Profile();
        p.BossGraded(EnemyType.Warden, BossGrade.A); p.BossGraded(EnemyType.Warden, BossGrade.C);
        var p2 = Profile.Parse(p.ToText());
        Check(p2.BestGrade(EnemyType.Warden) == BossGrade.A && p2.BestGrade(EnemyType.Colossus) == BossGrade.None, "the profile keeps the best grade against each boss");
        host.Leave(""); client.Leave("");
    }
}
