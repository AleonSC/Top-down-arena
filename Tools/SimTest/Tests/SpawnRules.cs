using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Fair spawns (Core/SpawnRules.cs): the safe distance, squad sizes, the squad warning, the alive cap's party share and the surges' fronts.
static partial class Program
{
    static void SpawnRulesTest(float dt)
    {
        // Squad sizes: +1 every 6 waves and per extra player, up to 1.6x; 2-3 grow to 4.
        Check(SpawnRules.SizeFor(5, 1, 1) == 5, "a 5-squad on wave 1 alone stays 5 (" + SpawnRules.SizeFor(5, 1, 1) + ")");
        Check(SpawnRules.SizeFor(3, 1, 1) == 4, "a 3-squad grows to 4 (" + SpawnRules.SizeFor(3, 1, 1) + ")");
        Check(SpawnRules.SizeFor(4, 13, 3) == 6, "a 4-squad on wave 13 with 3 players is 6, its 1.6x cap (" + SpawnRules.SizeFor(4, 13, 3) + ")");
        Check(SpawnRules.SizeFor(7, 40, 3) == SpawnRules.MaxSize, "a big squad late stops at " + SpawnRules.MaxSize + " (" + SpawnRules.SizeFor(7, 40, 3) + ")");

        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var s = StartScripted(dt, 13, 0);
        var g = s[0].Game;
        Run(s, dt, 30, () => g.State == MatchState.Fighting);
        var sized = typeof(Game).GetMethod("Sized", flags);
        var a = (SquadDef)sized.Invoke(g, new object[] { Game.Squads[1] });
        var b = (SquadDef)sized.Invoke(g, new object[] { Game.Squads[1] });
        int want = SpawnRules.SizeFor(Game.Squads[1].Members.Length, g.Wave, g.Players.Count);
        Console.WriteLine("  Firing line on wave {0} with {1} players: {2}", g.Wave, g.Players.Count, string.Join(", ", a.Members.Select(m => m.ToString()).ToArray()));
        Check(a == b && a.Members.Length == want, "a squad grows to its size for the wave and party, the same object each time (" + a.Members.Length + " of " + want + ")");
        Check(a.Members.Count(m => m == EnemyType.Grunt) == a.Members.Length - 1 && a.Members.Last() == EnemyType.Sniper, "it grows by its commonest member, next to its kin");
        var ring = new SquadDef { Name = "Ring of Honour", Form = SquadForm.Honour, Members = new[] { EnemyType.Grunt, EnemyType.Grunt, EnemyType.Grunt } };
        Check(((SquadDef)sized.Invoke(g, new object[] { ring })).Members.Length == ring.Members.Length, "a squad laid out by count (" + ring.Name + ") keeps its size");

        // The safe distance: a player hugging an edge, a downed one at another; no spawn spot lands on either.
        var spot = typeof(Game).GetMethod("SpawnSpot", flags);
        var ps = g.Players.Values.ToList();
        g.Enemies.Clear();
        ps[0].Pos = new V2(Game.ArenaMid.X, g.ArenaMin.Y + 60f);
        if (ps.Count > 1) { ps[1].Pos = new V2(g.ArenaMin.X + 60f, Game.ArenaMid.Y); ps[1].Downed = true; }
        int close = 0, n = 300;
        float nearest = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            var args = new object[] { 20f, true, -1 };
            var at = (V2)spot.Invoke(g, args);
            float d = ps.Min(p => p.Pos.DistanceTo(at));
            nearest = Math.Min(nearest, d);
            if (d < SpawnRules.SafeDist)
                close++;
        }
        Console.WriteLine("  {0} of {1} spawn spots inside {2} px (nearest {3:0})", close, n, SpawnRules.SafeDist, nearest);
        Check(close == 0, "no regular spawn spot lands within " + SpawnRules.SafeDist + " px of a player, downed ones too");
        if (ps.Count > 1) ps[1].Downed = false;

        // The alive cap's party share.
        var scale = (float)typeof(Game).GetProperty("PartyAliveScale", flags).GetValue(g, null);
        Check(Math.Abs(scale - (1f + SpawnRules.AlivePerPlayer * (g.Players.Count - 1))) < 1e-4f, "the alive cap grows " + SpawnRules.AlivePerPlayer * 100f + "% per extra player (x" + scale.ToString("0.00") + ")");

        // Fronts: in a surge, portals open on the surge's side of the party.
        var fronts = (List<V2>)typeof(Game).GetField("fronts", flags).GetValue(g);
        var portalSpot = typeof(Game).GetMethod("PortalSpot", flags);
        foreach (var p in ps) p.Pos = Game.ArenaMid;
        var dirs = new[] { new V2(1f, 0f), new V2(-1f, 0f), new V2(0f, 1f), new V2(0f, -1f) };
        float sum = 0f;
        int count = 0;
        foreach (var f in dirs)
            for (int i = 0; i < 20; i++)
            {
                fronts.Clear();
                fronts.Add(f);
                var at = (V2)portalSpot.Invoke(g, new object[] { 30f });
                sum += (at - Game.ArenaMid).Normalized().Dot(f);
                count++;
            }
        fronts.Clear();
        Console.WriteLine("  portals on a front: mean alignment {0:0.00}", sum / count);
        Check(sum / count > 0.7f, "a surge's portals open on its front's side");
        Check(TimedWaves.SurgeAt(TimedWaves.Surges[2]) == 2 && TimedWaves.SurgeAt(0.34f) == -1, "SurgeAt names the surge, -1 in a lull");

        // A squad's warning: a SquadWarn over it, as long as its spawn-in.
        g.Effects.Clear();
        typeof(Game).GetMethod("SpawnSquadAt", flags).Invoke(g, new object[] { a, (V2?)new V2(Game.ArenaMid.X, g.ArenaMin.Y + 80f) });
        var warn = g.Effects.FirstOrDefault(e => e.Kind == FxKind.SquadWarn);
        Check(warn != null && Math.Abs(warn.Dur - SpawnRules.SquadSpawnIn) < 1e-4f, "a squad comes in under its warning (" + (warn == null ? "none" : warn.Dur.ToString("0.0") + " s") + ")");
        Check(g.Enemies.Values.Where(e => e.SquadId > 0).All(e => Math.Abs(e.SpawnT - SpawnRules.SquadSpawnIn) < 0.05f), "its members spawn in for the warning's length");

        // On a portal wave a Line squad comes through its own portal: opens over the warning, lets every member out.
        var timedField = typeof(Game).GetField("timedWave", flags);
        timedField.SetValue(g, true);
        g.Enemies.Clear(); g.Effects.Clear();
        var squadAt = typeof(Game).GetMethod("SpawnSquadAt", flags);
        squadAt.Invoke(g, new object[] { a, null });
        var sp = g.Enemies.Values.FirstOrDefault(e => e.Type == EnemyType.SpawnPortal);
        Check(sp != null && sp.Phase == SpawnPortals.SquadOpening && g.PortalCargoCount() == a.Members.Length && g.Effects.Any(e => e.Kind == FxKind.SquadWarn),
            "a Line squad on a portal wave opens its own squad portal under its warning (" + g.PortalCargoCount() + " inside)");
        int sid = 0;
        for (int i = 0; i < 300 && sp != null && g.Enemies.ContainsKey(sp.Id); i++)
        {
            foreach (var p in ps) p.Pos = Game.ArenaMid;
            sp.Hp = sp.MaxHp;
            s[0].Poll(); g.FixedStep(dt, new PlayerInput()); g.Update(dt);
            var m = g.Enemies.Values.FirstOrDefault(e => e.SquadId > 0);
            if (m != null) sid = m.SquadId;
            foreach (var e in g.Enemies.Values) if (e.Type != EnemyType.SpawnPortal) e.Hp = e.MaxHp;
        }
        int outCount = g.Enemies.Values.Count(e => e.SquadId == sid && sid > 0);
        Console.WriteLine("  squad portal: {0} of {1} members out, squad {2}", outCount, a.Members.Length, sid);
        Check(outCount == a.Members.Length && g.PortalCargoCount() == 0, "the squad steps out of it, every member in its squad");
        g.Enemies.Clear();
        squadAt.Invoke(g, new object[] { a, null });
        sp = g.Enemies.Values.First(e => e.Type == EnemyType.SpawnPortal);
        int before = g.Score;
        typeof(Game).GetMethod("PortalSealed", flags).Invoke(g, new object[] { sp });
        g.Enemies.Remove(sp.Id);
        Check(g.PortalCargoCount() == 0 && g.Score == before + a.Members.Length * SpawnPortals.SealScore, "sealing a squad portal cancels the squad and pays for each member");
        // A Pincer squad splits between two squad portals across the party, members dealt out in turn.
        g.Enemies.Clear();
        var pincer = new SquadDef { Name = "Test pincer", Form = SquadForm.Pincer, Members = new[] { EnemyType.Mourner, EnemyType.Mourner, EnemyType.Acolyte, EnemyType.Acolyte, EnemyType.Acolyte, EnemyType.Acolyte } };
        foreach (var p in ps) p.Pos = Game.ArenaMid;
        squadAt.Invoke(g, new object[] { pincer, null });
        var pp = g.Enemies.Values.Where(e => e.Type == EnemyType.SpawnPortal).ToList();
        float across = pp.Count == 2 ? (pp[0].Pos - Game.ArenaMid).Normalized().Dot((pp[1].Pos - Game.ArenaMid).Normalized()) : 1f;
        Console.WriteLine("  pincer: {0} portals, {1} inside, sides dot {2:0.00}", pp.Count, g.PortalCargoCount(), across);
        Check(pp.Count == 2 && pp.All(e => e.Phase == SpawnPortals.SquadOpening) && g.PortalCargoCount() == pincer.Members.Length && across < -0.3f,
            "a Pincer squad opens two squad portals on opposite sides of the party");
        for (int i = 0; i < 300 && g.PortalCargoCount() > 0; i++)
        {
            foreach (var p in ps) p.Pos = Game.ArenaMid;
            foreach (var e in pp) e.Hp = e.MaxHp;
            s[0].Poll(); g.FixedStep(dt, new PlayerInput()); g.Update(dt);
            foreach (var e in g.Enemies.Values) if (e.Type != EnemyType.SpawnPortal) e.Hp = e.MaxHp;
        }
        var outP = g.Enemies.Values.Where(e => e.SquadId > 0 && e.Type != EnemyType.SpawnPortal).ToList();
        var mourners = outP.Where(e => e.Type == EnemyType.Mourner).ToList();
        bool split = mourners.Count == 2 && pp.Count == 2 && mourners.Select(m => pp.OrderBy(q => q.Pos.DistanceTo(m.Pos)).First().Id).Distinct().Count() == 2;
        Check(outP.Count == pincer.Members.Length && outP.Select(e => e.SquadId).Distinct().Count() == 1 && outP.Select(e => e.SquadSlot).Distinct().Count() == outP.Count && split,
            "both halves step out as one squad (slots " + string.Join(",", outP.Select(e => e.SquadSlot.ToString()).ToArray()) + "), a Mourner leading each side");
        var ring2 = new SquadDef { Name = "Riot", Form = SquadForm.RiotLine, Members = new[] { EnemyType.Grunt, EnemyType.Grunt } };
        g.Enemies.Clear();
        squadAt.Invoke(g, new object[] { ring2, null });
        Check(!g.Enemies.Values.Any(e => e.Type == EnemyType.SpawnPortal), "other forms keep their own way in (a Riot Line: no portal)");
        timedField.SetValue(g, false);
    }
}
