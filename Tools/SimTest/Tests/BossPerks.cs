using System;
using System.Linq;
using System.Reflection;
using Arena;

// Every boss's first perk (BossPerks.cs, Perks.cs): one per boss, unlocked by its Boss Hunt, and each effect.
static partial class Program
{
    static void BossPerksTest(float dt)
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var stat = BindingFlags.NonPublic | BindingFlags.Static;

        // One perk per boss (at least), each unlocked by winning that boss's hunt; names nothing else in the game uses.
        Check(Game.BossCycle.All(b => Perks.All.Any(d => d.Boss == b && d.Built)), "every boss has a perk you can play");
        int unlockBad = 0;
        foreach (var d in Perks.All.Where(d => d.Boss != EnemyType.Warden && !d.Second))
        {
            var p = new Profile();
            if (Perks.Unlocked(p, d.Id)) unlockBad++;
            p.BossBeaten(d.Boss, 5);
            p.HuntEnded(d.Boss, true, 300f);
            if (!Perks.Unlocked(p, d.Id) || Perks.All.Count(o => Perks.Unlocked(p, o.Id)) != 1) unlockBad++;
            if (!d.UnlockText.StartsWith("Win the ") || !d.UnlockText.EndsWith(" Hunt") || Hunts.All.All(h => !d.UnlockText.EndsWith(h.Name))) unlockBad++;
        }
        Check(unlockBad == 0, "each new perk is locked until its boss's hunt is won, and says so (" + unlockBad + " bad)");
        var cardNames = Upgrades.All.Select(u => u.Name).ToList();
        Check(Perks.All.Select(d => d.Name).Distinct().Count() == Perks.All.Length && Perks.All.All(d => !cardNames.Contains(d.Name)),
            "perk names are all different, and no upgrade card shares one");

        // The effects that are plain rules.
        Func<string, MethodInfo> st = n => typeof(Game).GetMethod(n, stat);
        var bare = new Player();
        var sweet = new Player { Perks = new[] { PerkId.SweetTooth } };
        Check(Math.Abs((float)st("OrbHealFor").Invoke(null, new object[] { sweet, 15f }) - 19.5f) < 0.01f && (float)st("OrbHealFor").Invoke(null, new object[] { bare, 15f }) == 15f
            && Math.Abs((float)st("OrbRangeFor").Invoke(null, new object[] { sweet, 110f }) - 165f) < 0.01f, "Sweet Tooth: orbs heal 30% more and drift from 1.5x as far");
        var stone = new Player { Perks = new[] { PerkId.Stoneset } };
        Check(Math.Abs((float)st("PushTaken").Invoke(null, new object[] { stone }) - 0.6f) < 0.001f && (float)st("PushTaken").Invoke(null, new object[] { bare }) == 1f, "Stoneset: pushes move you 40% less");
        var tail = new Player { Perks = new[] { PerkId.Tailwind } };
        Check(Math.Abs((float)st("TailwindFor").Invoke(null, new object[] { tail, false }) - 1.1f) < 0.001f && (float)st("TailwindFor").Invoke(null, new object[] { tail, true }) == 1f,
            "Tailwind: 10% faster, only while not firing");

        // The rest in a real co-op game: the host brings Death's Door, Point of Honour and First Light, the friend Soul Jar,
        // Hearty Appetite and Time Dilation.
        int port = nextPort++;
        var host = new Session { StartWave = 3 };
        var prof = host.Game.ProfileOverride = new Profile { DevAllUnlocked = true };
        Perks.Equip(prof, PerkId.DeathsDoor); Perks.Equip(prof, PerkId.PointOfHonour); Perks.Equip(prof, PerkId.FirstLight);
        host.Host(port, "Host", Role.Tank, 0);
        var client = new Session();
        var cprof = client.Game.ProfileOverride = new Profile { DevAllUnlocked = true };
        Perks.Equip(cprof, PerkId.SoulJar); Perks.Equip(cprof, PerkId.HeartyAppetite); Perks.Equip(cprof, PerkId.TimeDilation);
        client.Join("127.0.0.1", port, "Friend", Role.Dps, 0);
        var s = new[] { host, client };
        WaitForLobby(host, client);
        PollBoth(host, client, 50);
        client.RequestReady(true); host.RequestReady(true);
        PollBoth(host, client, 50);
        host.StartMatch();
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        var ally = g.Players[2];
        Check(me.Perks.Length == 3 && ally.Perks.Length == 3 && client.Game.Players[1].Perks.Length == 3, "three perks each reach the run, on every game");
        Check(ally.ReviveToken && !me.ReviveToken && client.Game.Players[2].ReviveToken, "Soul Jar: the friend starts the run with a revive token (and everyone sees it)");

        // Death's Door: the first lethal hit leaves you at 1 HP and untouchable; the next one puts you down.
        var damage = typeof(Game).GetMethod("Damage", flags);
        foreach (var e in g.Enemies.Values) e.Hp = 0f;
        g.Bullets.Clear();
        me.Hp = me.MaxHp; me.InvulnT = 0f; me.DevGod = false;
        damage.Invoke(g, new object[] { me, me.MaxHp * 5f, "test" });
        Check(!me.Downed && me.Hp == 1f && me.InvulnT >= Perks.DeathsDoorInvuln - 0.01f && me.DeathsDoorUsed, "Death's Door: a lethal hit leaves you at 1 health, untouchable for 1.5 s");
        me.InvulnT = 0f; me.ShieldT = 0f;
        damage.Invoke(g, new object[] { me, me.MaxHp * 5f, "test" });
        Check(me.Downed, "and only once a run: the next lethal hit puts you down");
        typeof(Game).GetMethod("RevivePlayer", flags).Invoke(g, new object[] { me, 1f, null });

        // Point of Honour: a longer perfect parry window, and +25% damage after a perfect parry.
        var perfect = typeof(Game).GetMethod("PerfectNow", flags);
        me.ParryPerfect = ally.ParryPerfect = true;
        me.ParryHeld = ally.ParryHeld = Game.PerfectParry * 1.15f;
        Check((bool)perfect.Invoke(g, new object[] { me }) && !(bool)perfect.Invoke(g, new object[] { ally }), "Point of Honour: the perfect parry window is 25% longer");
        me.HonourT = 0f;
        var honour = typeof(Game).GetMethod("HonourMult", flags);
        float off = (float)honour.Invoke(g, new object[] { me.Id });
        typeof(Game).GetMethod("HonourParried", flags).Invoke(g, new object[] { me });
        Check(off == 1f && Math.Abs((float)honour.Invoke(g, new object[] { me.Id }) - 1.25f) < 0.001f && me.HonourT == Perks.HonourTime, "and a perfect parry gives 25% more damage for 2 s");
        me.ParryPerfect = ally.ParryPerfect = false;

        // Hearty Appetite: one more card in a level-up offer.
        var ctx = g.OfferFor(ally);
        int with = Upgrades.OfferSize(ctx);
        ctx.HeartyAppetite = false;
        Check(ctx.FieldTraining || with == Upgrades.OfferSize(ctx) + 1, "Hearty Appetite: one more card in each level-up offer (" + with + ")");
        Check(Upgrades.RollOffer(new Random(3), g.OfferFor(ally), 5).Length == with, "and the offer rolled has that many");

        // First Light: the run's first level-up offer is rare or better; the next is a normal one.
        var next = typeof(Game).GetMethod("NextOffer", flags);
        me.FirstLightUsed = false; me.PendingPicks = 1; me.LegendaryQueue.Clear(); me.PendingMods = me.PendingCards = me.PrizePicks = me.PendingMilestones = 0;
        next.Invoke(g, new object[] { me });
        bool allRare = me.Offer != null && me.Offer.All(u => Upgrades.All[u].Rarity >= Rarity.Rare);
        Check(allRare && me.FirstLightUsed, "First Light: the first level-up offer is all rare or better");
        int rareOnly = 0;
        for (int i = 0; i < 20; i++) { next.Invoke(g, new object[] { me }); if (me.Offer != null && me.Offer.All(u => Upgrades.All[u].Rarity >= Rarity.Rare)) rareOnly++; }
        Check(rareOnly < 20, "and only the first");

        // Time Dilation: enemy shots near the friend move 30% slower; far ones and players' shots don't.
        typeof(Game).GetMethod("GatherDilators", flags).Invoke(g, null);
        var dil = typeof(Game).GetMethod("DilationSpeed", flags);
        var nearShot = new Bullet { Kind = 10, Pos = ally.Pos + new V2(40f, 0f) };
        var farShot = new Bullet { Kind = 10, Pos = ally.Pos + new V2(200f, 0f) };
        var ownShot = new Bullet { Kind = 0, Pos = ally.Pos + new V2(20f, 0f) };
        Check(Defs.IsEnemyShot(10) && Math.Abs((float)dil.Invoke(g, new object[] { nearShot }) - 0.7f) < 0.001f && (float)dil.Invoke(g, new object[] { farShot }) == 1f
            && (float)dil.Invoke(g, new object[] { ownShot }) == 1f, "Time Dilation: enemy shots within 60 px move 30% slower");

        // A saved run keeps the once-a-run perks spent.
        var save = new RunSave();
        var seat = new SeatSave();
        seat.PerksSpent.Add("DeathsDoor");
        save.Seats.Add(seat);
        var back = RunSave.Parse(save.ToText());
        Check(back.Seats.Count == 1 && back.Seats[0].PerksSpent.SequenceEqual(new[] { "DeathsDoor" }), "a saved run keeps Death's Door spent");
        host.Leave(""); client.Leave("");
    }
}
