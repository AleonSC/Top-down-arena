using System;
using System.Linq;
using Arena;

// The smart bot's boss reads (Core/BotBosses.cs, Docs/BotAi.md step 1): each boss's warning shapes count as danger where
// they'll hit, the Duelist's guard and the Eclipse's moon hold its fire, and the Dual Reaper's chase is led over a hole.
static partial class Program
{
    static void BotBossReadsTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        V2 center = new V2(Game.Width / 2f, Game.Height / 2f);
        var (s, g, bot) = BotWeaponSetup(dt, BotSkill.Good, Role.Dps, 0);
        Func<EnemyType, V2, Enemy> boss = (type, at) =>
        {
            foreach (var o in g.Enemies.Values) o.Hp = 0f;
            Run(s, dt, 0.1f);
            var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, -7, false });
            e.SpawnT = 0f;
            Run(s, dt, 0.05f);  // (its fight's state starts on its first tick)
            return e;
        };

        // The Duelist's lunge: its warning line is danger, a step off it isn't; its raised guard holds the bot's fire from the front.
        var du = boss(EnemyType.Duelist, center + new V2(-300f, 0f));
        du.Duel.Dash = DuelDash.Lunge; du.Duel.DashWarn = 0.5f; du.Duel.DashFrom = du.Pos; du.Duel.DashAng = 0f; du.Duel.DashLen = 520f; du.Duel.DashDone = 0f;
        float onLine = g.BossReadDangerAt(bot, center, 0.1f), offLine = g.BossReadDangerAt(bot, center + new V2(0f, 150f), 0.1f);
        Check(onLine > 0f && offLine == 0f, "bot reads: the Duelist's lunge line is danger, a step off it isn't (" + onLine + " / " + offLine + ")");
        du.Duel.Dash = DuelDash.None;
        du.Duel.Turn = DuelTurn.Guard; du.Duel.StaggerT = 0f; du.Duel.TransT = 0f;
        bot.Pos = center; du.Facing = (bot.Pos - du.Pos).Angle;
        bool front = g.BossReadHoldsFire(bot, du);
        du.Facing += MathX.Pi;
        bool back = g.BossReadHoldsFire(bot, du);
        Check(front && !back, "bot reads: it holds fire into the Duelist's raised guard, not into its back");

        // The Lich: a bone prison about to fire is danger inside it, not outside.
        var li = boss(EnemyType.Lich, center + new V2(0f, -250f));
        li.Lich.Prisons.Add(new BonePrison { Center = center, Gap = 0f, T = Game.PrisonRise - 0.2f });
        float inPrison = g.BossReadDangerAt(bot, center, 0.1f), outPrison = g.BossReadDangerAt(bot, center + new V2(Game.PrisonR + 60f, 0f), 0.1f);
        Check(inPrison > 0f && outPrison == 0f, "bot reads: a Lich's bone prison about to fire is danger inside, not out of it");
        li.Lich.Prisons.Clear();

        // The Colossus's plates: hurt, the bot would rather stand behind one than in the open (BotTerrain.cs).
        var co = boss(EnemyType.Colossus, center + new V2(-400f, 0f));
        co.Colossus.Slabs.Clear(); co.Colossus.Pillars.Clear();
        co.Colossus.Slabs.Add(new ColSlab { Pos = center + new V2(-200f, 0f), W = 30f, H = 120f, Hp = 10 });
        bot.Hp = bot.MaxHp * 0.3f;
        float behind = g.BotCoverPlace(bot, co, center), open = g.BotCoverPlace(bot, co, center + new V2(0f, 250f));
        bot.Hp = bot.MaxHp;
        float healthy = g.BotCoverPlace(bot, co, center + new V2(0f, 250f));
        Check(behind == 0f && open > 0f && healthy == 0f, "bot terrain: hurt, it takes cover behind the Colossus's plate; at full health it doesn't care");
        co.Colossus.Slabs.Clear();

        // The Dual Reaper's chase: the bot it chases heads past a hole, so it runs over it.
        var dr = boss(EnemyType.DualReaper, center + new V2(-300f, 0f));
        Run(s, dt, 0.1f);
        var R = g.Reapers;
        bool haveFight = R != null;
        if (haveFight)
        {
            R.Turn = ReaperTurn.Chase; R.Trapped = false; R.Leap = 0f;
            R.Holes.Clear(); R.Holes.Add(center + new V2(-100f, 0f));
            dr.TargetId = bot.Id;
            bot.Pos = center + new V2(0f, 200f);
            V2 a;
            bool lead = g.BossReadAnchorFor(bot, out a);
            V2 hole = R.Holes[0];
            Check(lead && a.X > hole.X && a.DistanceTo(dr.Pos) > hole.DistanceTo(dr.Pos), "bot reads: chased by the Dual Reaper, it leads it over a pillar's hole");
        }
        else
            Check(false, "bot reads: the Dual Reaper's fight starts in the test");
        foreach (var x in s) x.Leave("");
        BotStanceRulesTest(dt);
        BotUltTimingTest(dt);
    }

    /// When the bot spends its ultimate (Core/BotUltimates.cs, Docs/BotAi.md step 4).
    static void BotUltTimingTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        V2 center = new V2(Game.Width / 2f, Game.Height / 2f);
        var (s, g, bot) = BotWeaponSetup(dt, BotSkill.Good, Role.Dps, 0);
        foreach (var o in g.Enemies.Values) o.Hp = 0f;
        Run(s, dt, 0.1f);
        bot.Pos = center;
        // No boss: free to use, but not on top of a teammate's.
        bool free = g.BotUltMoment(bot, null, false);
        g.BotAllyUltNow();
        bool stacked = g.BotUltMoment(bot, null, false);
        bool trouble = g.BotUltMoment(bot, null, true);
        Run(s, dt, 3.2f);
        bool later = g.BotUltMoment(bot, null, false);
        Check(free && !stacked && trouble && later, "bot ult: used freely, but not within 3 s of a teammate's (unless in trouble)");
        // A boss: kept for it, not its adds; never into a phase change; at once into a window.
        var lich = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Lich, center + new V2(0f, -300f), 0f, -7, false });
        lich.SpawnT = 0f;
        Run(s, dt, 0.05f);
        var add = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, center + new V2(100f, 0f), 0f, -7, false });
        add.SpawnT = 0f;
        lich.Phase = Game.LichNormal; lich.Lich.TransT = 0f; lich.Lich.Window = 0f;
        bool onAdd = g.BotUltMoment(bot, add, false), onBoss = g.BotUltMoment(bot, lich, false);
        lich.Lich.TransT = 1f;
        bool inShift = g.BotUltMoment(bot, lich, false);
        lich.Lich.TransT = 0f; lich.Lich.Window = 5f;
        g.BotAllyUltNow();
        bool window = g.BotUltMoment(bot, lich, false);
        Check(!onAdd && onBoss && !inShift && window, "bot ult: kept for the boss, not into a phase change, at once into the Lich's window");
        // Styles (BotPersonality.cs): an Aggressive bot doesn't wait on a teammate's ultimate; a Balanced one does.
        lich.Lich.Window = 0f;
        g.BotAllyUltNow();
        bool balancedWaits = !g.BotUltMoment(bot, lich, false);
        g.BotStyle = BotStyle.Aggressive;
        bool aggressiveGoes = g.BotUltMoment(bot, lich, false);
        g.BotStyle = BotStyle.Balanced;
        Check(balancedWaits && aggressiveGoes, "bot styles: an Aggressive bot spends its ultimate without waiting on a teammate's");
        foreach (var x in s) x.Leave("");
    }

    /// The stance weapons' Alt rules (Docs/BotAi.md step 2), called straight: a hail of shots asks for the guard stance,
    /// quiet asks for the attacking one, and nothing is pressed when the stance is already right.
    static void BotStanceRulesTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var (s, g, bot) = BotWeaponSetup(dt, BotSkill.Good, Role.Tank, 0);
        bool firing = false;
        V2 aim = bot.Pos;
        Func<WeaponId, int, int, bool> press = (w, incoming, near) =>
        {
            g.Bot = false;  // (the rule is asked straight; the bot's own Alt and its Tap cooldown start clear each time)
            typeof(Game).GetField("botAltCd", flags).SetValue(g, 0f);
            typeof(Game).GetField("botAltWas", flags).SetValue(g, false);
            var v = new Game.AltView { Me = bot, Incoming = incoming, Near = near, ShootD = 200f };
            return Defs.WeaponOf(w).BotAlt(g, v, dt, false, ref firing, ref aim);
        };
        bot.NodStance = 0;
        bool hail = press(WeaponId.Nodachi, 5, 3);
        bot.NodStance = 1;
        bool quiet = press(WeaponId.Nodachi, 0, 0);
        bool stay = press(WeaponId.Nodachi, 5, 0);
        Check(hail && quiet && !stay, "bot Alt: the Nodachi takes Mamori under a hail, Arashi when it stops, and leaves a right stance alone");
        bot.VgStance = 0;
        bool vIn = press(WeaponId.Vowguard, 3, 0);
        bot.VgStance = 1;
        bool vOut = press(WeaponId.Vowguard, 0, 0);
        Check(vIn && vOut, "bot Alt: the Vowguard raises Sanctuary while shots come in and goes back to Valor after");
        foreach (var x in s) x.Leave("");
    }
}
