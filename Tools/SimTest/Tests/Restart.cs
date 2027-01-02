using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;
using Arena;

static partial class Program
{
    /// Game's lists that may keep something when a new run starts, and why. Everything else has to be emptied (RunReset.cs).
    /// A list that is cleared in the same method that fills it is working space and needs no line here (IsWorkingSpace).
    static readonly Dictionary<string, string> KeptBetweenRuns = new Dictionary<string, string>
    {
        { "hitNames", "a cache of names by enemy kind" },
        { "graphMemo", "a cache of steering graphs, looked up by their floor plan" },
        { "gatePlans", "a cache of floor plans, dropped when the map changes (ForgetGatePlans)" },
        { "propCells", "rebuilt from Props whenever they change (PropGrid.cs)" },
        { "UnlockToasts", "an unlock earned at the end of a run still shows in the lobby" },
        { "MapRefunds", "what a map reset gave back, set again by the next one" },
        { "dummyIds", "set up afresh by each preview (Showcase.cs)" },
        { "dummyRespawn", "set up afresh by each preview (Showcase.cs)" },
        { "buildSeqOf", "the Cell Editor starts it over itself (TickBuildSync)" },
        { "buildUndo", "the Cell Editor starts it over itself (TickBuildSync)" },
        { "buildRedo", "the Cell Editor starts it over itself (TickBuildSync)" },
        { "BuildCursorsNow", "the Cell Editor starts it over itself (TickBuildCursors)" },
        { "CellEdEntries", "the Cell Editor lays its catalog out afresh (CellEdRead)" },
        { "practiceSent", "the practice room starts it over itself (HangoutRead)" },
        { "hangoutBeams", "the practice room starts it over itself (HangoutRead)" },
        { "roomTrapList", "worked out from the map's rooms whenever they change (RoomTraps)" },
        // one tick's working space, emptied by the tick before it is filled (Combat.cs, BallCharge.cs, Relics.cs)
        { "ballEnds", "a tick's working space" }, { "bolts", "a tick's working space" }, { "bounced", "a tick's working space" },
        { "frags", "a tick's working space" }, { "hops", "a tick's working space" }, { "landed", "a tick's working space" },
        { "reflects", "a tick's working space" }, { "ricochets", "a tick's working space" }, { "scratchIds", "a tick's working space" },
        { "splashes", "a tick's working space" }, { "splits", "a tick's working space" },
        { "ResumeSeats", "set just before a saved run starts (Session.StartMatch)" },
        { "RetryAway", "set just before a retry starts (Session.RetryRun)" },
    };

    static void RestartTest(float dt)
    {
        const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var s = new Session();
        s.Game.ProfileOverride = new Profile();
        s.HostOffline(Role.Tank, Kit.Knight, 0, 0);
        var g = s.Game;
        var clear = typeof(Game).GetMethod("ClearForStart", inst);

        // Every list: something put in it is gone once a new run starts.
        string code = string.Join("\n", Directory.GetFiles(Path.Combine(ScriptsDir, "Core"), "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText)).Replace("\r", "");
        var lines = code.Split('\n');
        var kept = new List<string>();
        int looked = 0, emptied = 0;
        foreach (var f in typeof(Game).GetFields(inst).Where(f => f.FieldType.IsGenericType && typeof(IEnumerable).IsAssignableFrom(f.FieldType)))
        {
            object list = f.GetValue(g);
            if (list == null || !PutOne(list))
                continue;
            looked++;
            try { clear.Invoke(g, null); }
            catch (TargetInvocationException) { }  // (it stumbled on the made-up entry: it does go through this list)
            object after = f.GetValue(g);
            if (after == null || CountOf(after) == 0)
                emptied++;
            else
            {
                if (!KeptBetweenRuns.ContainsKey(f.Name) && !IsWorkingSpace(f.Name, lines))
                    kept.Add(f.Name);
                after.GetType().GetMethod("Clear").Invoke(after, null);
            }
        }
        Console.WriteLine("  restart: {0} lists looked at, {1} emptied", looked, emptied);
        Check(looked > 300 && emptied > 150, "Game's lists were found and filled");
        Check(kept.Count == 0, "a new run empties every list (clear it in RunReset.cs, or name it in KeptBetweenRuns): " + string.Join(", ", kept));
        var stale = KeptBetweenRuns.Keys.Where(n => typeof(Game).GetField(n, inst) == null).ToList();
        Check(stale.Count == 0, "every name in KeptBetweenRuns is still a list in Game: " + string.Join(", ", stale));

        // Your own cooldowns.
        var cds = typeof(Game).GetFields(inst).Where(f => f.FieldType == typeof(float) && f.Name.EndsWith("LocalCd")).ToList();
        foreach (var f in cds)
            f.SetValue(g, 9f);
        clear.Invoke(g, null);
        var waiting = cds.Where(f => (float)f.GetValue(g) > 0f).Select(f => f.Name).ToList();
        Check(cds.Count > 30 && waiting.Count == 0, "a new run starts with every cooldown ready (ResetLocalCooldowns): " + string.Join(", ", waiting));
        s.Leave("");

        // Back to the lobby with a gate still opening, then a new run: nothing steps out in its countdown.
        int port = nextPort++;
        var host = new Session { StartWave = 3 };
        var client = new Session();
        host.Game.ProfileOverride = new Profile(); client.Game.ProfileOverride = new Profile();
        host.Host(port, "Host", Role.Tank);
        client.Join("127.0.0.1", port, "Friend", Role.Healer);
        WaitForLobby(host, client);
        Action start = () =>
        {
            client.RequestReady(true); host.RequestReady(true);
            PollBoth(host, client);
            host.StartMatch();
            WaitForGame(host, client, dt);
        };
        start();
        host.Game.OpenSpawnGate(EnemyType.Rioter);
        Check(host.Game.SpawnGateCount == 1, "a gate is opening");
        host.ReturnToLobby();
        PollBoth(host, client);
        Check(host.Screen == AppScreen.Lobby && host.Game.SpawnGateCount == 0, "back in the lobby the gate is gone");
        start();
        int strays = 0;
        for (int i = 0; i < 150 && host.Game.State == MatchState.Intermission; i++)
        {
            Step(host, dt); Step(client, dt);
            strays = Math.Max(strays, host.Game.Enemies.Values.Count(e => e.Type != EnemyType.RoomTurret));
        }
        Check(strays == 0, "no enemy of the last run in the new one's countdown");

        // Twin Blades: the chain taken back while a step winds up (a new body) drops the step.
        var me = host.Game.Me;
        me.Weapon = Defs.WeaponOf(WeaponId.TwinBlades);
        var step = typeof(Game).GetMethod("LocalTwinStep", inst);
        Exception threw = null;
        try
        {
            foreach (int combo in new[] { 0, 9, 0, 0 })
            {
                me.Combo = combo;
                for (int i = 0; i < (combo == 0 ? 60 : 1); i++)
                    step.Invoke(host.Game, new object[] { me, dt });
            }
        }
        catch (TargetInvocationException e) { threw = e.InnerException; }
        Check(threw == null, "a Twin Blades step cut short by a new body does nothing" + (threw == null ? "" : ": " + threw.Message));
        client.Leave(""); host.Leave("");
    }

    /// Puts one made-up entry in a list, set or dictionary. False: this kind can't take one.
    static bool PutOne(object list)
    {
        var t = list.GetType();
        var args = t.GetGenericArguments().Select(Blank).ToArray();
        var add = t.GetMethod("Add", t.GetGenericArguments()) ?? t.GetMethod("Enqueue") ?? t.GetMethod("Push");
        if (add == null || args.Any(a => a == null))
            return false;
        t.GetMethod("Clear").Invoke(list, null);
        add.Invoke(list, args);
        return true;
    }

    static object Blank(Type t)
    {
        if (t == typeof(string)) return "x";
        if (t.IsArray) return Array.CreateInstance(t.GetElementType(), 0);
        if (t.IsAbstract || t.IsInterface) return null;
        var made = t.GetConstructor(Type.EmptyTypes);
        return t.IsValueType || made != null ? Activator.CreateInstance(t) : FormatterServices.GetUninitializedObject(t);
    }

    static int CountOf(object list) => (int)list.GetType().GetProperty("Count").GetValue(list, null);

    /// Working space: every method that adds to it also clears it (or nothing adds to it by name: a helper fills it).
    static bool IsWorkingSpace(string name, string[] lines)
    {
        var adds = new Regex(@"\b" + name + @"(\.(Add|AddRange|Insert|Enqueue|Push)\(|\[[^=]*\] = )");
        string wipe = name + ".Clear()";
        for (int i = 0; i < lines.Length; i++)
        {
            if (!lines[i].Contains(name) || !adds.IsMatch(lines[i]))
                continue;
            int a = i, b = i;
            while (a > 0 && !Regex.IsMatch(lines[a], @"^        [A-Za-z\[]")) a--;  // (the method's first line: members sit 8 spaces in)
            while (b < lines.Length - 1 && !lines[b].StartsWith("        }")) b++;
            bool cleared = false;
            for (int k = a; k <= b && !cleared; k++)
                cleared = lines[k].Contains(wipe);
            if (!cleared)
                return false;
        }
        return true;
    }
}
