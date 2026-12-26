using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Arena;

// Challenge rooms (Challenges.cs): a locked Data Gate once every five waves, unlocking with the wave cleared, the
// countdown, the pocket arena and late joins, the five challenges, the prize, and failing safely.
static partial class Program
{
    static void ChallengesTest(float dt)
    {
        Game.ChallengesByDefault = true;
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;

        // The schedule: exactly one gate in every stretch of five waves, locked as one of its first three regular waves
        // starts (never wave 1), each one turning up.
        {
            var maybe = typeof(Game).GetMethod("MaybeLockPortal", flags);
            var seen = new HashSet<int>();
            bool oncePerBlock = true, neverWave1 = true, regular = true;
            for (int seed = 0; seed < 40; seed++)
            {
                Game.SeedForTests(seed + 1000);
                var solo = new Session { StartWave = 1 };
                solo.HostOffline(Role.Tank, Kit.Soldier, 0, 0);
                var sg = solo.Game;
                var perBlock = new int[10];
                for (int w = 1; w < Game.MaxWave; w++)
                {
                    sg.Wave = w; sg.BossSlot = false;
                    sg.State = MatchState.Fighting;
                    maybe.Invoke(sg, null);
                    if (sg.ChallengePhase == RoomPhase.Locked)
                    {
                        perBlock[(w - 1) / 5]++;
                        seen.Add(w % 5);
                        neverWave1 &= w != 1;
                        regular &= w % 5 != 0 && w % 5 != 4;
                        sg.ChallengePhase = RoomPhase.None;
                    }
                }
                oncePerBlock &= perBlock.All(c => c == 1);
            }
            Check(oncePerBlock && neverWave1 && regular && seen.SetEquals(new[] { 1, 2, 3 }),
                "a locked gate appears exactly once in every five waves, as the 1st, 2nd or 3rd wave of the stretch starts (never wave 1, never before a boss)");
        }

        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 7 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        var cg = client.Game;
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Action noPicks = () => { foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = p.PendingMilestones = p.PrizePicks = 0; p.LegendaryQueue.Clear(); p.Offer = null; } };
        // Players stand where they're told (the client moves its own player).
        V2 hostAt = new V2(200f, 200f), friendAt = new V2(1400f, 200f);
        Action hold = () => { g.Players[1].Pos = hostAt; cg.Players[2].Pos = friendAt; };
        // Won: each walks onto their own cards under the altar and takes them (Interact).
        int onCard = 0;  // (ticks stood on the cards: the client's position reaches the host before it takes)
        Action takeCards = () =>
        {
            var a = g.MyLoot; if (a != null && Game.InPocket(a.Pos)) hostAt = a.Pos;
            var b = cg.MyLoot; if (b != null && Game.InPocket(b.Pos)) friendAt = b.Pos;
            if (g.InRoom) hold();
            if (++onCard % 10 == 0) { g.ResolveLoot(true); cg.ResolveLoot(true); }
        };
        Action quiet = () =>
        {
            ((System.Collections.IList)typeof(Game).GetField("spawnQueue", flags).GetValue(g)).Clear();
            ((System.Collections.IList)typeof(Game).GetField("squadQueue", flags).GetValue(g)).Clear();
        };
        V2 inPocketA = Challenges.Pocket(new V2(700f, 650f)), inPocketB = Challenges.Pocket(new V2(900f, 650f));
        // Into the room with everyone (both on the gate through its countdown).
        Func<ChallengeKind, bool> enter = kind =>
        {
            g.State = MatchState.Intermission;
            g.StateTimer = 5f;
            g.DevOpenPortal(kind);
            hostAt = friendAt = g.PortalPos;
            Run(s, dt, Challenges.GatherTime + 2f, () => g.InRoom, () => { noPicks(); hold(); });
            hostAt = inPocketA; friendAt = inPocketB;
            Run(s, dt, 0.3f, null, hold);
            return g.InRoom && cg.InRoom && cg.ChallengeNow == kind && g.RoomIn.Count == 2;
        };

        // A wave with a locked gate: it unlocks when the wave is cleared, and stays open (no timer).
        Run(s, dt, 3f, null, () => { noPicks(); hold(); });
        Run(s, dt, 3f, () => g.State == MatchState.Fighting, () => { noPicks(); hold(); });
        typeof(Game).GetMethod("PlacePortal", flags).Invoke(g, new object[] { ChallengeKind.HoldZones, RoomPhase.Locked });
        Run(s, dt, 0.3f, null, () => { noPicks(); hold(); });
        bool clientLocked = cg.ChallengePhase == RoomPhase.Locked && cg.PortalPos.DistanceTo(g.PortalPos) < 1f;
        hostAt = g.PortalPos;  // standing on a locked gate does nothing while the wave is on
        bool stillLocked = true;
        Run(s, dt, 60f, () => g.State == MatchState.Intermission, () =>
        {
            noPicks(); hold(); quiet(); foreach (var e in g.Enemies.Values) e.Hp = 0f;
            if (g.State == MatchState.Fighting) stillLocked &= g.ChallengePhase == RoomPhase.Locked;
        });
        hostAt = new V2(200f, 200f);
        Run(s, dt, 0.1f, null, () => { noPicks(); hold(); });
        bool unlocked = g.ChallengePhase == RoomPhase.Portal;
        Check(clientLocked && stillLocked && unlocked, "a Data Gate sits locked on the ground through its wave (seen on the client) and unlocks when the wave is cleared");
        hostAt = new V2(200f, 200f);
        g.StateTimer = 30f;
        Run(s, dt, 3f, null, () => { noPicks(); hold(); });
        float t0 = g.StateTimer;
        Run(s, dt, 20f, null, () => { noPicks(); hold(); g.StateTimer = t0; });
        Check(g.ChallengePhase == RoomPhase.Portal, "an open gate has no timer of its own: it waits through the break");

        // Cards still to pick: you can't go through yet.
        hostAt = g.PortalPos;
        Run(s, dt, 2f, null, () => { noPicks(); g.Players[1].PendingPicks = 1; hold(); });
        Check(g.ChallengePhase == RoomPhase.Portal, "a player with upgrade cards still to pick can't start the gate");

        // One player steps in: a 5 s countdown (the break's clock waits), then they go through alone.
        float timer0 = g.StateTimer;
        Run(s, dt, 1f, null, () => { noPicks(); hold(); });
        bool gathering = g.ChallengePhase == RoomPhase.Gathering && cg.ChallengePhase == RoomPhase.Gathering && g.RoomT < Challenges.GatherTime && g.RoomT > Challenges.GatherTime - 1.5f;
        Run(s, dt, Challenges.GatherTime + 1f, () => g.InRoom, () => { noPicks(); if (!g.InRoom) hold(); });
        bool soloIn = g.InRoom && g.RoomIn.SequenceEqual(new[] { 1 }) && Game.InPocket(g.Players[1].Pos) && !Game.InPocket(g.Players[2].Pos);
        Check(gathering && soloIn && g.StateTimer == timer0 && g.State == MatchState.Intermission,
            "stepping onto the gate starts a 5 s countdown (the break waits); then whoever's on it goes through to the pocket arena, the rest stay");
        hostAt = inPocketA;
        Run(s, dt, 3f, () => g.RoomActive, hold);
        bool zoneInPocket = g.RoomZones.All(z => Game.InPocket(z));
        // The friend steps on the gate mid-fight and drops in.
        friendAt = g.PortalPos;
        Run(s, dt, 1.5f, () => g.RoomIn.Count == 2, hold);
        friendAt = inPocketB;
        Run(s, dt, 0.5f, null, hold);
        bool joined = g.RoomIn.Count == 2 && cg.RoomIn.Count == 2 && g.RoomActive && Game.InPocket(g.Players[2].Pos);
        Check(zoneInPocket && joined, "after the countdown, anyone who steps onto the gate drops into the fight already on");
        Check(g.State == MatchState.Intermission && g.StateTimer == timer0, "the break's countdown waits while the challenge is on");

        // Hold the zones: standing in each fills it, three in turn.
        int z0 = g.ZoneIndex;
        Run(s, dt, 40f, () => g.ChallengePhase != RoomPhase.Active, () =>
        {
            if (g.ZoneIndex < Challenges.ZoneCount) hostAt = friendAt = g.RoomZones[g.ZoneIndex];
            hold();
            foreach (var e in g.Enemies.Values) e.Hp = 0f;
        });
        Run(s, dt, 0.3f, null, hold);  // the client hears about the win a moment after the host
        Check(z0 == 0 && g.ChallengePhase == RoomPhase.Won && g.ZoneIndex == Challenges.ZoneCount && cg.ChallengePhase == RoomPhase.Won, "Hold the Zones: standing in each zone fills it, and three won is the challenge");

        // The altar: a "?" card for each under it, only its owner's; nothing given until it's taken, and it can't be scrapped.
        var me = g.Players[1];
        var friend = g.Players[2];
        var cards = g.Loots.Values.Where(l => l.Kind == LootKind.Prize).ToList();
        bool cardEach = cards.Count == 2 && cards.Any(l => l.Owner == 1) && cards.Any(l => l.Owner == 2) && cards.All(l => Game.InPocket(l.Pos))
            && cg.Loots.Values.Any(l => l.Kind == LootKind.Prize && l.Owner == 2) && me.PrizePicks == 0 && !me.OfferPrize && !g.Loots.Values.Any(l => l.Kind == LootKind.Kit);
        hostAt = cards.First(l => l.Owner == 1).Pos;
        Run(s, dt, 0.2f, null, hold);
        int vecs = me.Vectors;
        g.ResolveLoot(false);  // (the Discard key)
        Run(s, dt, 3f, null, hold);
        bool noScrap = g.MyLoot != null && me.Vectors == vecs && g.ChallengePhase == RoomPhase.Won;
        Check(cardEach && noScrap, "a won room drops a \"?\" card for each who took part (no room kit outside the Expanding arena); it waits to be taken, can't be scrapped, and the room waits for it");
        // F pressed the moment the friend lands on their card, before the host has their new position: the host refuses,
        // and the card comes back on the client's screen (it used to vanish there for good).
        var fc = cg.Loots.Values.First(l => l.Kind == LootKind.Prize && l.Owner == 2);
        friendAt = fc.Pos;
        hold();
        cg.ResolveLoot(true);
        Run(s, dt, 0.3f, null, hold);
        bool hidden = cg.MyLoot == null && g.Loots.Values.Any(l => l.Owner == 2);
        Run(s, dt, Game.LootSentHide + 0.5f, () => cg.MyLoot != null, hold);
        Check(hidden && cg.MyLoot != null && friend.PrizePicks == 0, "a take the host refuses (the client's position not there yet) brings the card back on the client, to take again");
        V2 gateAt = g.PortalPos;
        Run(s, dt, 4f, () => !g.InRoom, () => { if (g.InRoom) takeCards(); });
        bool prize = me.OfferPrize && me.Offer != null && me.Offer.All(u => Upgrades.All[u].Rarity >= Rarity.Rare)
            || me.OfferLegendary && me.PrizePicks == 1;
        bool friendPrize = friend.OfferPrize || friend.OfferLegendary && friend.PrizePicks == 1;
        bool outAtGate = me.Pos.DistanceTo(gateAt) < 200f && !Game.InPocket(me.Pos);
        Check(!g.InRoom && g.ChallengePhase == RoomPhase.None && g.State == MatchState.Intermission && prize && friendPrize && outAtGate,
            "taking the \"?\" card opens a prize pick of rare or better cards; once all are taken everyone comes out at the gate, it closes and the break carries on");
        bool prizeOnly = true;
        var rng = new Random(5);
        foreach (Role r in new[] { Role.Tank, Role.Dps, Role.Healer })
            for (int i = 0; i < 30; i++)
                prizeOnly &= Upgrades.PrizeOffer(rng, new OfferCtx(r, AbilityId.None, new List<int>())).All(u => u >= 0 && Upgrades.All[u].Rarity >= Rarity.Rare && Upgrades.All[u].Rarity <= Rarity.VeryRare);
        Check(prizeOnly, "a prize offer only has rare and very rare cards");
        // Nobody picks for a while: the break waits for the prize, and the pick still works.
        noPicks();
        hostAt = new V2(200f, 200f); friendAt = new V2(1400f, 200f);
        foreach (var p in g.Players.Values) p.PrizePicks = 1;
        typeof(Game).GetMethod("NextOffer", flags).Invoke(g, new object[] { me });
        typeof(Game).GetMethod("NextOffer", flags).Invoke(g, new object[] { friend });
        g.StateTimer = 4f;
        Run(s, dt, 6f, null, hold);
        bool waited = g.State == MatchState.Intermission && !g.InRoom && me.Offer != null;
        int before = me.Taken.Count;
        for (int k = 0; k < 10 && me.Offer != null; k++) { g.PickUpgrade(0); Run(s, dt, 0.05f, null, hold); }
        Check(waited && me.Taken.Count > before && me.Offer == null, "the break waits while anyone still has a prize to pick, and the pick goes through");
        noPicks();
        Run(s, dt, 0.3f, null, hold);

        // Defend the crystal: enemies go for it; enough hits break it and the challenge is lost, safely.
        Check(enter(ChallengeKind.Defend), "Defend the Crystal: in the room (seen on the client)");
        var defendSeen = new Dictionary<int, EnemyType>();
        Action holdSee = () => { hold(); foreach (var e in g.Enemies.Values) defendSeen[e.Id] = e.Type; };
        Run(s, dt, 6f, null, holdSee);
        int forCrystal = g.Enemies.Values.Count(e => e.Id % 3 != 0);
        bool inPocket = g.Enemies.Values.All(e => Game.InPocket(e.Pos));
        float hp0 = g.CrystalMax;
        Run(s, dt, 15f, () => g.CrystalHp < hp0 - 1f, holdSee);
        int meleeSeen = defendSeen.Values.Count(ty => Defs.Get(ty).Melee);
        Console.WriteLine("  Defend the Crystal's enemies: {0} melee of {1} ({2})", meleeSeen, defendSeen.Count,
            string.Join(", ", defendSeen.Values.GroupBy(ty => ty).Select(gr => gr.Key + " " + gr.Count())));
        Check(defendSeen.Count >= 4 && meleeSeen >= defendSeen.Count * 0.7f, "Defend the Crystal's enemies are mostly melee (bodies to intercept, not guns)");
        Check(inPocket && forCrystal > 0 && g.CrystalHp < hp0 && cg.CrystalHp < hp0 + 0.01f, "the room's enemies come in the pocket arena, go for the crystal and wear it down (its health on the client too)");
        g.CrystalHp = 0.5f;
        Run(s, dt, 6f, () => !g.InRoom, hold);
        Check(!g.InRoom && g.State == MatchState.Intermission && g.Players.Values.All(p => !p.Downed), "a broken crystal loses the challenge: back to the break, no prize");
        noPicks();
        hostAt = new V2(200f, 200f); friendAt = new V2(1400f, 200f);

        // Kill rush, the host alone: the kills count, the goal wins it, and only the host gets a prize.
        g.State = MatchState.Intermission;
        g.StateTimer = 5f;
        g.DevOpenPortal(ChallengeKind.KillRush);
        hostAt = g.PortalPos;
        Run(s, dt, Challenges.GatherTime + 2f, () => g.InRoom, () => { noPicks(); hold(); });
        hostAt = inPocketA;
        Run(s, dt, 3f, () => g.RoomActive, hold);
        int goal = g.RoomGoal;
        bool friendLeftAlone = g.Enemies.Values.All(e => e.TargetId != 2);
        Run(s, dt, 40f, () => g.ChallengePhase != RoomPhase.Active, () => { hold(); foreach (var e in g.Enemies.Values) { if (e.TargetId == 2) friendLeftAlone = false; if (e.SpawnT <= 0f) e.Hp = 0f; } });
        Check(goal == Challenges.RushGoal(1) && g.RoomKills >= goal && g.ChallengePhase == RoomPhase.Won && cg.RoomKills >= goal - 2 && friendLeftAlone,
            "Kill Rush alone: " + goal + " kills wins it (" + g.RoomKills + "), and its enemies leave the player outside alone");
        Run(s, dt, Challenges.AltarWait + 4f, () => !g.InRoom, hold);  // nobody takes the card: it comes out to the gate with them
        var left = g.Loots.Values.FirstOrDefault(l => l.Kind == LootKind.Prize);
        bool carried = !g.InRoom && left != null && left.Owner == 1 && !Game.InPocket(left.Pos) && left.Pos.DistanceTo(g.PortalPos) < 200f
            && g.Loots.Count == 1 && me.PrizePicks == 0 && !me.OfferPrize;
        hostAt = left != null ? left.Pos : hostAt;
        Run(s, dt, 2f, () => g.Loots.Count == 0, () => { hold(); if (++onCard % 10 == 0) g.ResolveLoot(true); });
        Check(carried && g.Loots.Count == 0 && (me.PrizePicks > 0 || me.OfferPrize || me.OfferLegendary) && friend.PrizePicks == 0 && !friend.OfferPrize,
            "a \"?\" card nobody takes goes out round the gate when the room ends, still to take, and only for those who took part");
        noPicks();
        hostAt = new V2(200f, 200f);

        // An arriving room's sleepers wait on the map through the break: they don't fill the room's spawn cap, and stay when it ends.
        var spawnAt = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var sleepers = new List<int>();
        for (int i = 0; i < 40; i++)
        {
            var z = (Enemy)spawnAt.Invoke(g, new object[] { EnemyType.Grunt, new V2(300f + 20f * i, 900f), 0f, 0, false });
            z.Dormant = true;
            sleepers.Add(z.Id);
        }
        g.State = MatchState.Intermission;
        g.StateTimer = 5f;
        g.DevOpenPortal(ChallengeKind.KillRush);
        hostAt = g.PortalPos;
        Run(s, dt, Challenges.GatherTime + 2f, () => g.InRoom, () => { noPicks(); hold(); });
        hostAt = inPocketA;
        Run(s, dt, 3f, () => g.RoomActive, hold);
        Run(s, dt, 3f, null, hold);
        int inRoom = g.Enemies.Values.Count(e => Game.InPocket(e.Pos));
        Run(s, dt, 40f, () => g.ChallengePhase != RoomPhase.Active, () => { hold(); foreach (var e in g.Enemies.Values) if (!e.Dormant && e.SpawnT <= 0f) e.Hp = 0f; });
        bool sleptOn = sleepers.All(id => g.Enemies.ContainsKey(id) && g.Enemies[id].Dormant);
        Run(s, dt, 16f, () => !g.InRoom, () => { if (g.InRoom) takeCards(); });
        sleptOn &= sleepers.All(id => g.Enemies.ContainsKey(id));
        Check(inRoom > 0 && g.RoomsWon > 0 && sleptOn,
            "an arriving room's 40 sleepers on the map don't stop the room's enemies coming (" + inRoom + " in after 3 s), and are still there after it");
        foreach (int id in sleepers) g.Enemies.Remove(id);
        noPicks();
        hostAt = new V2(200f, 200f);

        // Kill Rush with a late join: the goal grows by the player's share, as if they'd gone in with the host.
        g.State = MatchState.Intermission;
        g.StateTimer = 30f;  // (time left for the break after the room)
        g.DevOpenPortal(ChallengeKind.KillRush);
        hostAt = g.PortalPos;
        Run(s, dt, Challenges.GatherTime + 2f, () => g.InRoom, () => { noPicks(); hold(); });
        hostAt = inPocketA;
        Run(s, dt, 3f, () => g.RoomActive, hold);
        int soloGoal = g.RoomGoal;
        friendAt = g.PortalPos;
        Run(s, dt, 1.5f, () => g.RoomIn.Count == 2, () => { noPicks(); hold(); });
        friendAt = inPocketB;
        Run(s, dt, 0.5f, null, hold);
        Check(soloGoal == Challenges.RushGoal(1) && g.RoomGoal == Challenges.RushGoal(2) && cg.RoomGoal == g.RoomGoal,
            "Kill Rush: a late join raises the goal from " + soloGoal + " to " + g.RoomGoal + " (seen on the client)");
        Run(s, dt, 40f, () => g.ChallengePhase != RoomPhase.Active, () => { hold(); foreach (var e in g.Enemies.Values) if (e.SpawnT <= 0f) e.Hp = 0f; });
        Run(s, dt, 16f, () => !g.InRoom, () => { if (g.InRoom) takeCards(); });
        noPicks();
        hostAt = new V2(200f, 200f); friendAt = new V2(1400f, 200f);

        // Defend the Crystal with a late join: the crystal gets the player's share of health, its damage kept.
        g.State = MatchState.Intermission;
        g.StateTimer = 30f;  // (time left for the break after the room)
        g.DevOpenPortal(ChallengeKind.Defend);
        hostAt = g.PortalPos;
        Run(s, dt, Challenges.GatherTime + 2f, () => g.InRoom, () => { noPicks(); hold(); });
        hostAt = inPocketA;
        Run(s, dt, 3f, () => g.RoomActive, hold);
        float soloMax = g.CrystalMax;
        g.CrystalHp = soloMax - 100f;
        friendAt = g.PortalPos;
        Run(s, dt, 1.5f, () => g.RoomIn.Count == 2, () => { noPicks(); hold(); });
        float share = Challenges.CrystalHpBase * Challenges.CrystalHpPerPlayer, lost = g.CrystalMax - g.CrystalHp;
        friendAt = inPocketB;
        Run(s, dt, 0.5f, null, hold);
        Check(soloMax == Challenges.CrystalHpBase && Math.Abs(g.CrystalMax - (soloMax + share)) < 0.01f && lost >= 100f && lost < 140f && Math.Abs(cg.CrystalMax - g.CrystalMax) < 0.01f,
            "Defend the Crystal: a late join raises the crystal's health from " + soloMax + " to " + g.CrystalMax + ", its damage kept (seen on the client)");
        g.CrystalHp = 0f;
        Run(s, dt, 6f, () => !g.InRoom, () => { if (g.InRoom) takeCards(); });
        noPicks();
        hostAt = new V2(200f, 200f); friendAt = new V2(1400f, 200f);

        // The Gatekeeper with a late join: sized for the host alone, it grows to a duo's, its damage kept in proportion.
        g.State = MatchState.Intermission;
        g.StateTimer = 30f;
        g.DevOpenPortal(ChallengeKind.MiniBoss);
        hostAt = g.PortalPos;
        Run(s, dt, Challenges.GatherTime + 2f, () => g.InRoom, () => { noPicks(); hold(); });
        hostAt = inPocketA;
        Run(s, dt, 3f, () => g.RoomActive, hold);
        var soloGk = g.Enemies.Values.FirstOrDefault(e => e.Type == EnemyType.Gatekeeper);
        float duoHp = g.SpawnHp(EnemyType.Gatekeeper, g.Wave), soloGkMax = soloGk != null ? soloGk.MaxHp : 0f;
        if (soloGk != null) soloGk.Hp = soloGk.MaxHp * 0.5f;
        friendAt = g.PortalPos;
        Run(s, dt, 1.5f, () => g.RoomIn.Count == 2, () => { noPicks(); hold(); if (soloGk != null) soloGk.Hp = Math.Max(soloGk.Hp, 1f); });
        friendAt = inPocketB;
        Run(s, dt, 0.3f, null, hold);
        bool gkSolo = soloGk != null && soloGkMax < duoHp * 0.99f, gkDuo = soloGk != null && Math.Abs(soloGk.MaxHp - duoHp) < duoHp * 0.01f && soloGk.Hp > soloGk.MaxHp * 0.4f && soloGk.Hp <= soloGk.MaxHp * 0.5f;
        Console.WriteLine("  Gatekeeper: alone {0:0} hp, a duo's {1:0}; after the late join {2:0} of {3:0}", soloGkMax, duoHp, soloGk?.Hp ?? 0f, soloGk?.MaxHp ?? 0f);
        Check(gkSolo && gkDuo, "The Gatekeeper: sized for those who went in, and a late join grows it to their party's size (half health stays half)");
        if (soloGk != null) soloGk.Hp = 0f;
        Run(s, dt, 2f, () => g.ChallengePhase == RoomPhase.Won, hold);
        Run(s, dt, 4f, () => !g.InRoom, () => { if (g.InRoom) takeCards(); });
        noPicks();
        hostAt = new V2(200f, 200f); friendAt = new V2(1400f, 200f);

        // The Gatekeeper: it fights (shots, and its charge), it can be beaten.
        Check(enter(ChallengeKind.MiniBoss), "The Gatekeeper: in the room");
        Run(s, dt, 2.5f, () => g.RoomActive, hold);
        bool shooting = false;  // (any shot of its in the 10 s: it fires in bursts)
        Run(s, dt, 10f, null, () => { hold(); shooting |= g.Bullets.Values.Any(b => b.Source == EnemyType.Gatekeeper); });
        var gate = g.Enemies.Values.FirstOrDefault(e => e.Type == EnemyType.Gatekeeper);
        bool tough = gate != null && gate.MaxHp > g.SpawnHp(EnemyType.Brute, g.Wave) * 5f;
        bool clientSees = cg.Enemies.Values.Any(e => e.Type == EnemyType.Gatekeeper);
        if (gate != null) gate.Hp = 0f;
        Run(s, dt, 2f, () => g.ChallengePhase == RoomPhase.Won, hold);
        Check(gate != null && shooting && tough && clientSees && g.ChallengePhase == RoomPhase.Won, "The Gatekeeper: a tough mini-boss that fights back, and beating it wins the challenge");
        Run(s, dt, 4f, () => !g.InRoom, () => { if (g.InRoom) takeCards(); });
        noPicks();
        hostAt = new V2(200f, 200f); friendAt = new V2(1400f, 200f);

        // Mirror Match with a late join: the host's shadow, then one more of the joiner's own, at a solo player's share.
        g.State = MatchState.Intermission;
        g.StateTimer = 30f;
        g.DevOpenPortal(ChallengeKind.Mirror);
        hostAt = g.PortalPos;
        Run(s, dt, Challenges.GatherTime + 2f, () => g.InRoom, () => { noPicks(); hold(); });
        hostAt = inPocketA;
        Run(s, dt, 3f, () => g.RoomActive, hold);
        var soloShadows = g.ShadowOf.Values.OrderBy(x => x).ToList();
        friendAt = g.PortalPos;
        Run(s, dt, 1.5f, () => g.RoomIn.Count == 2, () => { noPicks(); hold(); });
        friendAt = inPocketB;
        Run(s, dt, 0.5f, null, hold);
        var lateShadows = g.Enemies.Values.Where(e => e.Type == EnemyType.Shadow).ToList();
        float soloShare = g.BossEquivalentHp(g.Wave) * Challenges.ShadowShare;
        bool mirrorLate = soloShadows.SequenceEqual(new[] { 1 }) && lateShadows.Count == 2
            && lateShadows.Select(e => g.ShadowOf[e.Id]).OrderBy(x => x).SequenceEqual(new[] { 1, 2 })
            && lateShadows.All(e => e.MaxHp < soloShare * 0.9f && e.MaxHp > soloShare * 0.8f)
            && cg.ShadowOf.Count == 2 && lateShadows.First(e => g.ShadowOf[e.Id] == 2).TargetId == 2;
        Check(mirrorLate, "Mirror Match: a late join gets a shadow of their own at once, hunting them, at a solo player's share (seen on the client)");
        foreach (var e in g.Enemies.Values) e.Hp = 0f;
        Run(s, dt, 2f, () => g.ChallengePhase == RoomPhase.Won, hold);
        Run(s, dt, 4f, () => !g.InRoom, () => { if (g.InRoom) takeCards(); });
        noPicks();
        hostAt = new V2(200f, 200f); friendAt = new V2(1400f, 200f);

        // Mirror match: a shadow for each player, hunting its own player, firing; the client knows whose is whose.
        Check(enter(ChallengeKind.Mirror), "Mirror Match: in the room");
        Run(s, dt, 2.5f, () => g.RoomActive, hold);
        Run(s, dt, 4f, null, hold);
        var shadows = g.Enemies.Values.Where(e => e.Type == EnemyType.Shadow).ToList();
        bool ownPlayers = shadows.Count == 2 && shadows.Select(e => g.ShadowOf[e.Id]).OrderBy(x => x).SequenceEqual(new[] { 1, 2 });
        bool clientKnows = cg.ShadowOf.Count == 2 && shadows.All(e => cg.ShadowOf.ContainsKey(e.Id) && cg.ShadowOf[e.Id] == g.ShadowOf[e.Id]);
        bool fired = g.Bullets.Values.Any(b => b.Source == EnemyType.Shadow);
        bool hardy = shadows.All(e => e.MaxHp >= g.Players[g.ShadowOf[e.Id]].MaxHp * 2f);
        Check(ownPlayers && clientKnows && fired && hardy, "Mirror Match: a shadow of each player, fighting back, and every screen knows whose is whose");
        // One on one: a duo's shadows are sized for a solo player (Normal: 85%), not for the party.
        float party = g.BossEquivalentHp(g.Wave) * Challenges.ShadowShare;
        Check(shadows.All(e => e.MaxHp < party * 0.9f && e.MaxHp > party * 0.8f), $"Mirror Match: each shadow has a solo player's share ({shadows.FirstOrDefault()?.MaxHp:0} of {party:0})");

        // Everyone down in the room: the challenge is lost, not the run; the downed get back up.
        g.DevSetGod(1, false); g.DevSetGod(2, false);
        foreach (var p in g.Players.Values) { p.Hp = 0f; p.Downed = true; }
        Run(s, dt, 0.5f, null, hold);
        bool lostNotOver = g.ChallengePhase == RoomPhase.Lost && g.State != MatchState.GameOver;
        Run(s, dt, 5f, () => !g.InRoom, hold);
        Check(lostNotOver && !g.InRoom && g.State == MatchState.Intermission && g.Players.Values.All(p => !p.Downed && p.Hp > 0f && p.Hp <= p.MaxHp * 0.31f),
            "everyone going down in a room loses the challenge, not the run: back to the break, the downed up at low health");
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        hostAt = new V2(200f, 200f); friendAt = new V2(1400f, 200f);

        // A gate nobody enters goes when the next wave starts.
        noPicks();
        g.State = MatchState.Intermission;
        g.StateTimer = 3f;
        int wave = g.Wave;
        g.DevOpenPortal(ChallengeKind.KillRush);
        Run(s, dt, Game.AutoReadyCountdown + 4f, () => g.State == MatchState.Fighting, () => { noPicks(); hold(); });
        Check(g.ChallengePhase != RoomPhase.Portal && g.State == MatchState.Fighting && g.Wave == wave + 1, "a gate nobody went through goes when the next wave starts");

        // In the Expanding arena a won room also drops one room kit card (a Shop kit) for one of them: take it for the team or scrap it.
        {
            foreach (var gg in new[] { g, cg }) { gg.Diff.Set(DiffKnob.ArenaExpanding, 1f); gg.Expanded.Clear(); gg.Nodes.Clear(); }
            g.Loots.Clear(); g.RoomTokens.Clear();
            var hostLoot = typeof(Game).GetMethod("HostLoot", flags);
            int kitsTaken = 0, scrapped = 0;
            Expansion.RoomKitsOn = true;  // (retired: RoomKits.cs)
            bool shopKits = true, oneKit = true;
            for (int round = 0; round < 2; round++)
            {
                g.ChallengePhase = RoomPhase.Won; g.ChallengeNow = ChallengeKind.KillRush;
                g.RoomIn.Clear(); g.RoomIn.Add(1); g.RoomIn.Add(2);
                g.AltarPos = Challenges.PocketMid;
                typeof(Game).GetMethod("DropRoomPrizes", flags).Invoke(g, null);
                var kits = g.Loots.Values.Where(l => l.Kind == LootKind.Kit).ToList();
                oneKit &= kits.Count == 1 && g.Loots.Values.Count(l => l.Kind == LootKind.Prize) == 2;
                if (kits.Count != 1) break;
                var kit = kits[0];
                shopKits &= Game.KitOf(kit.Item).Kind == RoomKind.Shop;
                var owner = g.Players[kit.Owner];
                owner.Pos = kit.Pos;
                int v0 = owner.Vectors, tok0 = g.RoomTokens.Count;
                hostLoot.Invoke(g, new object[] { kit.Owner, kit.Id, round == 0 });  // round 0 takes it, round 1 scraps it
                if (round == 0 && g.RoomTokens.Count == tok0 + 1) kitsTaken++;
                if (round == 1 && g.RoomTokens.Count == tok0 && owner.Vectors > v0) scrapped++;
                g.Loots.Clear();
            }
            Expansion.RoomKitsOn = false;
            Check(oneKit && shopKits && kitsTaken == 1 && scrapped == 1, "Expanding arena: a won room also drops one Shop room kit card; taking it gives the team the kit, scrapping it gives vectors");
            foreach (var gg in new[] { g, cg }) gg.Diff.Set(DiffKnob.ArenaExpanding, 0f);
            g.ChallengePhase = RoomPhase.None; g.ChallengeNow = ChallengeKind.None; g.RoomIn.Clear(); g.RoomTokens.Clear();
        }

        // Records: each room played and won is kept in the profile, and survives saving.
        var prof = new Profile();
        prof.RoomEnded(ChallengeKind.Mirror, true);
        prof.RoomEnded(ChallengeKind.Mirror, false);
        prof.RoomEnded(ChallengeKind.Defend, false);
        var back = Profile.Parse(prof.ToText());
        Check(back.RoomPlayed(ChallengeKind.Mirror) == 2 && back.RoomWon(ChallengeKind.Mirror) == 1 && back.RoomPlayed(ChallengeKind.Defend) == 1 && back.RoomWon(ChallengeKind.Defend) == 0,
            "the Records keep each challenge room played and won, through saving");

        host.Leave(""); client.Leave("");
        Game.ChallengesByDefault = false;
    }
}

// Balance: a duo of Good bots plays a run with the challenge rooms on and reports how each room went
// (run.sh 1 1 rooms [last wave] [seed]).
static partial class Program
{
    static void RoomsReport(float dt, int lastWave, int seed)
    {
        Game.ChallengesByDefault = true;
        Session.QuickDefault = false;  // (a Campaign run: Quick Play has no Data Gates)
        Game.SeedForTests(seed);
        var host = new Session { AutoStart = 2, StartWave = 1 };
        host.Game.Bot = true; host.Game.BotLevel = BotSkill.Good; host.Game.BotRerolls = false;
        int port = nextPort++;
        host.Host(port, "A", Role.Tank, 0);
        var c = new Session(); c.Game.Bot = true; c.Game.BotLevel = BotSkill.Good; c.Game.BotRerolls = false;
        c.Join("127.0.0.1", port, "B", Role.Dps, 0);
        WaitForGame(host, c, dt);
        var g = host.Game;
        var last = RoomPhase.None;
        float clock = 0f, crystal = 0f;
        int kills = 0, zone = 0;
        ChallengeKind kind = ChallengeKind.None;
        float bossStart = -1f, bossHp = 0f, roomHp = 0f;
        for (int f = 0; f < 60 * 60 * 60 && g.State != MatchState.GameOver && g.Wave <= lastWave; f++)
        {
            Step(host, dt); Step(c, dt);
            var boss = g.Enemies.Values.FirstOrDefault(e => e.Def.IsBoss);
            if (boss != null && bossStart < 0f) { bossStart = g.RunTime; bossHp = boss.MaxHp; }
            if (boss == null && bossStart >= 0f && g.State == MatchState.Intermission && g.Wave % 5 == 0)
            {
                Console.WriteLine("  wave {0,2}: boss, {1:0} hp, {2:0} s", g.Wave, bossHp, g.RunTime - bossStart);
                bossStart = -1f;
            }
            foreach (var e in g.Enemies.Values)
                if (Challenges.Own(e.Type) && e.MaxHp > roomHp) roomHp = e.MaxHp;
            if (g.ChallengePhase == last)
            {
                if (g.RoomActive) { clock = g.RoomClock; crystal = g.CrystalHp / Math.Max(1f, g.CrystalMax); kills = g.RoomKills; zone = g.ZoneIndex; }
                continue;
            }
            if (g.ChallengePhase == RoomPhase.Intro) { kind = g.ChallengeNow; }
            if (last == RoomPhase.Portal && g.ChallengePhase == RoomPhase.None)
                Console.WriteLine("  wave {0,2}: the gate went unused", g.Wave);
            if (g.ChallengePhase == RoomPhase.Won || g.ChallengePhase == RoomPhase.Lost)
            {
                string detail = kind == ChallengeKind.Defend ? "crystal " + (crystal * 100f).ToString("0") + "% left"
                    : kind == ChallengeKind.KillRush ? kills + "/" + g.RoomGoal + " kills, " + clock.ToString("0") + " s left"
                    : kind == ChallengeKind.HoldZones ? zone + "/3 zones, " + clock.ToString("0") + " s left"
                    : clock.ToString("0") + " s, " + roomHp.ToString("0") + " hp each";
                roomHp = 0f;
                Console.WriteLine("  wave {0,2}: {1,-18} {2,-4} {3}; downs so far {4}", g.Wave, Challenges.Name(kind), g.ChallengePhase == RoomPhase.Won ? "WON" : "lost", detail,
                    string.Join("/", g.Players.Values.Select(p => p.Run.Downs)));
            }
            last = g.ChallengePhase;
        }
        Console.WriteLine("  ended: {0} at wave {1}; rooms won {2} of {3}", g.State, g.Wave, g.RoomsWon, g.RoomsPlayed);
        host.Leave(""); c.Leave("");
        Game.ChallengesByDefault = false;
    }
}
