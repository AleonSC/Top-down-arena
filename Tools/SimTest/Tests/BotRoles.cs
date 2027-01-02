using System;
using System.Linq;
using Arena;

// The smart bot's team roles (Core/BotRoles.cs, Docs/BotAi.md steps 5-6): focus fire, a Tank in front, one reviver.
static partial class Program
{
    static void BotRolesTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        V2 center = new V2(Game.Width / 2f, Game.Height / 2f);
        var (s, g, bot) = BotWeaponSetup(dt, BotSkill.Good, Role.Tank, 0);
        var ally = g.Players[2];
        foreach (var o in g.Enemies.Values) o.Hp = 0f;
        Run(s, dt, 0.1f);
        bot.Pos = center;
        Func<V2, Enemy> grunt = at =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, at, 0f, -7, false });
            e.SpawnT = 0f; e.MaxHp = e.Hp = 1000f;
            return e;
        };
        var a = grunt(center + new V2(200f, 0f));
        var b = grunt(center + new V2(-200f, 0f));

        // Focus: the same distance, but the one a teammate is aiming at, or the hurt one, rates better (lower).
        ally.AimAt = b.Pos;
        float sa = g.BotFocusScore(bot, a), sb = g.BotFocusScore(bot, b);
        ally.AimAt = center + new V2(0f, 500f);
        b.Hp = 200f;
        float hurt = g.BotFocusScore(bot, b), whole = g.BotFocusScore(bot, a);
        Check(sb < sa && hurt < whole, "bot roles: it focuses the enemy a teammate is aiming at, and the hurt one (" + sa + "/" + sb + ", " + whole + "/" + hurt + ")");

        // The Tank stands on the team's side of a heavy (or a boss), not behind it; round a plain enemy it doesn't care.
        ally.Pos = center + new V2(-400f, 0f);
        var heavy = (Enemy)spawn.Invoke(g, new object[] { FirstEnemy(d => d.Heavy && !d.IsBoss), center + new V2(300f, 200f), 0f, -7, false });
        heavy.SpawnT = 0f;
        float teamSide = g.BotRolePlace(bot, heavy, heavy.Pos + new V2(-150f, 0f)), farSide = g.BotRolePlace(bot, heavy, heavy.Pos + new V2(150f, 0f));
        float plain = g.BotRolePlace(bot, a, a.Pos + new V2(150f, 0f));
        Check(teamSide < farSide && plain == 0f, "bot roles: a Tank stands between a heavy and its team, and doesn't hold a line round a plain enemy (" + teamSide + " < " + farSide + ")");
        heavy.Hp = 0f;

        // One reviver: a bot leaves a downed ally to a nearer bot, but not to a nearer person.
        var downed = new Player { Id = 99, Pos = center + new V2(0f, 300f), Downed = true };
        ally.Pos = downed.Pos + new V2(30f, 0f);
        ally.IsBot = true;
        bool leaves = !g.BotRevives(bot, downed);
        ally.IsBot = false;
        bool goes = g.BotRevives(bot, downed);
        Check(leaves && goes, "bot roles: a bot leaves a downed ally to a nearer bot, not to a nearer person");

        // Around people: out of their line of fire; a healing orb a more hurt person is nearer to is theirs.
        ally.IsBot = false;
        ally.Pos = center; ally.AimAt = center + new V2(400f, 0f); ally.Firing = true;
        float inLine = g.BotHumanPlace(bot, center + new V2(200f, 0f)), aside = g.BotHumanPlace(bot, center + new V2(200f, 120f));
        ally.Firing = false;
        float idle = g.BotHumanPlace(bot, center + new V2(200f, 0f));
        Check(inLine > 0f && aside == 0f && idle == 0f, "bot humans: it steps out of the line of fire of a person who's shooting");
        bot.Pos = center + new V2(0f, 200f); bot.Hp = bot.MaxHp * 0.6f; ally.Hp = ally.MaxHp * 0.3f;
        bool leaves2 = g.BotLeavesOrb(bot, center + new V2(20f, 0f));
        ally.Hp = ally.MaxHp;
        bool takes = !g.BotLeavesOrb(bot, center + new V2(20f, 0f));
        Check(leaves2 && takes, "bot humans: it leaves a healing orb to a more hurt person nearer to it");

        // Gadgets (BotGadgets.cs): a hurt bot taps its Medkit; one with a Grenade lobs it into a crowd.
        g.Bot = true;
        Action<GadgetId> hold = k => { bot.Gadget = k; bot.GadgetLeft = Game.GadgetTime(k); bot.GadgetUses = Game.GadgetUses(k); bot.GadgetOn = false; bot.GadgetCd = 0f; };
        foreach (var o in g.Enemies.Values) o.Hp = 0f;
        Run(s, dt, 0.2f);
        g.DevSetGod(1, false);
        hold(GadgetId.Medkit);
        bot.Hp = bot.MaxHp * 0.3f;
        int uses0 = g.BotGadgetUses;
        Run(s, dt, 1.5f);
        bool medkit = g.BotGadgetUses > uses0 && bot.Hp > bot.MaxHp * 0.3f + 1f;
        g.DevSetGod(1, true);
        hold(GadgetId.Grenade);
        bot.Pos = center;
        for (int k = 0; k < 4; k++) grunt(center + new V2(220f + k * 12f, k * 14f));
        int uses1 = g.BotGadgetUses;
        Run(s, dt, 2f);
        Check(medkit && g.BotGadgetUses > uses1, "bot gadgets: a hurt bot uses its Medkit, and lobs a Grenade into a crowd");

        // Pits (BotTerrain.cs): a step into one is danger; with a shoving weapon (this Tank's Scattergun) the bot lines
        // up on the far side of an enemy from a pit, to drive it in.
        {
            V2 pitAt = a.Pos + new V2(150f, 0f);
            var pits = new[] { new Solid { Pos = pitAt, HW = 40f, HH = 40f } };
            float inPit = Game.BotPitDanger(pits, pitAt, 12f), beside = Game.BotPitDanger(pits, pitAt + new V2(0f, 120f), 12f);
            float behind = Game.BotShovePlace(pits, bot, a, a.Pos - new V2(120f, 0f)), wrong = Game.BotShovePlace(pits, bot, a, a.Pos + new V2(0f, 120f));
            Check(inPit > 0f && beside == 0f && behind < wrong, "bot terrain: a pit is danger, and a shoving bot lines up to drive its target into one");
        }

        // Callouts (BotCallouts.cs): a lobby bot says it's down, once, in the run chat; the others say nothing.
        foreach (var o in g.Enemies.Values) o.Hp = 0f;
        ally.Pos = center + new V2(600f, 0f);
        Run(s, dt, 0.2f);
        int before = s[0].Chat.Count;
        bot.Downed = true;
        Run(s, dt, 0.1f);
        bool quiet = s[0].Chat.Count == before;
        bot.Downed = false; bot.Hp = bot.MaxHp;
        Run(s, dt, 0.1f);
        g.BotCallouts = true;
        bot.Downed = true;
        Run(s, dt, 0.1f);
        bool said = s[0].Chat.Count == before + 1 && s[0].Chat[s[0].Chat.Count - 1].Text == "I'm down!";
        Run(s, dt, 1f);
        bool once = s[0].Chat.Count == before + 1;
        bot.Downed = false; bot.Hp = bot.MaxHp;
        Check(quiet && said && once, "bot callouts: a lobby bot says \"I'm down!\" once in the run chat; other bots don't talk");
        foreach (var x in s) x.Leave("");
        BotChalkTest(dt);
    }

    /// The Spirit Chalk bot (SpiritChalk.cs SpiritChalkBotAlt): it draws the whole chain at a bunched group, and sends the whale up under it.
    static void BotChalkTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        V2 center = new V2(Game.Width / 2f, Game.Height / 2f);
        var (s, g, bot) = BotWeaponSetup(dt, BotSkill.Good, Role.Healer, 2, Kit.Summoner);
        foreach (var o in g.Enemies.Values) o.Hp = 0f;
        Run(s, dt, 0.2f);
        bot.Pos = center;
        var group = new System.Collections.Generic.List<Enemy>();
        for (int k = 0; k < 4; k++)
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, center + new V2(220f + (k % 2) * 30f, (k / 2) * 30f - 15f), 0f, -7, false });
            e.SpawnT = 0f; e.MaxHp = e.Hp = 5000f;
            group.Add(e);
        }
        var spots = group.Select(e => e.Pos).ToList();
        var drew = new System.Collections.Generic.HashSet<ChalkMove>();
        for (float t = 0f; t < 10f && drew.Count < 4; t += dt)
        {
            for (int k = 0; k < group.Count; k++) { group[k].Hp = Math.Max(group[k].Hp, 1000f); group[k].Pos = spots[k]; }
            bot.Pos = center;
            Run(s, dt, dt);
            foreach (var e in g.Effects)
                if (e.Kind == FxKind.ChalkStep) drew.Add((ChalkMove)((int)e.Radius & 15));
        }
        Console.WriteLine("  chalk bot drew: {0}", string.Join(", ", drew.Select(m => m.ToString()).ToArray()));
        Check(drew.Count == 4, "bot chalk: a Spirit Chalk bot draws the crane, the fox and the tiger at a bunched group, and the whale");
        foreach (var x in s) x.Leave("");
    }
}
