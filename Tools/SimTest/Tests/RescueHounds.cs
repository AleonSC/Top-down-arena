using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Rescue Hounds (RescueHounds.cs): the Healer Soldier's key 3 on the lobby's Ultimate row, in Hazard Foam's place. A whistle brings six robot
// dogs (mastered eight) for 12 s (15 s). One goes for each regular enemy, pins it and bites it; two hold a heavy one; a boss is only bitten.
// The nearest heals a teammate under 65% (two shots of 25), and another drags a downed one over and stands them up at half health. They howl and
// race off at the end. Every screen sees them and who's pinned.
static partial class Program
{
    static void RescueHoundsTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var hostAbility = typeof(Game).GetMethod("HostAbility", flags, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);

        var def = Upgrades.Ability(AbilityId.RescueHounds);
        Check(def.Name == "Rescue Hounds" && def.Cooldown == 100f && def.Choice == AbilityDef.Ult && def.UltKey == 3 && def.Role == Role.Healer && def.Kit == Kit.Soldier && def.Capstone != null,
            "Rescue Hounds is the Healer Soldier's ultimate on key 3, 100 s");
        Check(Upgrades.Ultimate(Role.Healer, Kit.Soldier, 1) == AbilityId.FieldHospital && Upgrades.Ultimate(Role.Healer, Kit.Soldier, 2) == AbilityId.SupplyDrop
            && Upgrades.Ultimate(Role.Healer, Kit.Soldier, 3) == AbilityId.RescueHounds && Upgrades.Ultimate(Role.Dps, Kit.Soldier, 3) != AbilityId.RescueHounds,
            "the Field Hospital and Supply Drop keep keys 1 and 2; key 3 is Rescue Hounds, only for the Healer Soldier");

        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 9, StartWave = 6 }, port, false, "Medic", Role.Healer, 0, 0, Kit.Soldier);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        WaitForLobby(host, client);
        Action settle = () => { for (int i = 0; i < 40; i++) { host.Poll(); client.Poll(); Nap(1); } };
        host.RequestUlt(3);
        settle();
        Check(host.Lobby[1].UltId == AbilityId.RescueHounds && client.Lobby[1].Ult == 3, "the pick reaches everyone");
        host.StartMatch();
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        Action noPicks = () => { foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; } };
        Run(s, dt, 20f, () => g.State == MatchState.Fighting, noPicks);
        var me = g.Players[1];
        var ally = g.Players[client.MyId];
        int U = Upgrades.UltSlot;
        Check(me.Slots[U].Id == AbilityId.RescueHounds, "in the match the host's ultimate is Rescue Hounds");

        var mine = new HashSet<int>();
        float allyHp = ally.MaxHp;  // (held there; 0: left alone)
        V2 meAt = new V2(700f, 450f);
        Action<float> step = secs =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                foreach (var id in g.Enemies.Keys.Where(k => !mine.Contains(k)).ToList()) g.Enemies.Remove(id);
                foreach (var id in g.Minions.Values.Where(m => m.Kind != MinionKind.RescueHound).Select(m => m.Id).ToList()) g.Minions.Remove(id);
                foreach (var e in g.Enemies.Values) e.FireT = 99f;
                g.Bullets.Clear(); g.Zones.Clear();
                g.State = MatchState.Fighting;
                me.Pos = meAt; me.InvulnT = ally.InvulnT = 1f;
                if (!me.Downed) me.Hp = me.MaxHp;
                if (allyHp > 0f) ally.Hp = allyHp;
                noPicks();
                host.Poll(); client.Poll();
                g.FixedStep(dt, new PlayerInput { AimAt = meAt + new V2(200f, 0f) }); cg.FixedStep(dt, new PlayerInput { AimAt = meAt });
            }
        };
        Func<List<Minion>> dogs = () => g.Minions.Values.Where(m => m.Kind == MinionKind.RescueHound).OrderBy(m => m.Seat).ToList();
        Func<EnemyType, float, float, float, Enemy> put = (type, x, y, health) =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { type, meAt + new V2(x, y), 0f, 0, false });
            e.Hp = e.MaxHp = health; e.SpawnT = 0f; e.Spawning = false; mine.Add(e.Id); return e;
        };
        Action<bool> call = cap =>
        {
            foreach (int id in g.Minions.Keys.ToList()) g.Minions.Remove(id);
            foreach (int id in g.Enemies.Keys.ToList()) g.Enemies.Remove(id);
            mine.Clear();
            if (cap) me.MasteryXp[AbilityId.RescueHounds] = 99999f; else me.MasteryXp.Remove(AbilityId.RescueHounds);
            me.Slots[U].Charges = 1; me.Slots[U].Timer = 0f; me.UltT = 0f; me.Aim = 0f;
            step(0.1f);
        };
        Action press = () => hostAbility.Invoke(g, new object[] { me.Id, U, meAt + new V2(200f, 0f), false });
        float unused;

        // --- The pack -----------------------------------------------------------------------------------------------------------
        call(false);
        var grunts = new[] { put(EnemyType.Grunt, 260f, -80f, 1e5f), put(EnemyType.Grunt, 280f, 70f, 1e5f), put(EnemyType.Grunt, -240f, 130f, 1e5f) };
        var brute = put(EnemyType.Brute, 330f, 0f, 1e5f);
        press();
        Check(dogs().Count == Game.RhPack && dogs().All(m => m.Stacks == Game.HoundWaits) && me.UltT > Game.RhTime, "the whistle calls six, and they're still on their way");
        step(0.3f);
        Check(dogs().All(m => m.Stacks == Game.HoundWaits) && grunts.All(e => e.Hp >= 1e5f), "nothing comes before it is blown");
        step(2.6f);
        Check(cg.Minions.Values.Count(m => m.Kind == MinionKind.RescueHound) == Game.RhPack, "the other screen sees the pack");
        Check(grunts.All(e => dogs().Count(m => m.Stacks == Game.HoundBites && m.LinkTo == e.Id) >= 1), "each grunt has a dog on it" + " (" + string.Join(" ", dogs().Select(m => m.Stacks + ">" + m.LinkTo)) + ")");
        Check(grunts.All(e => g.HoundsHold(e, out unused) && e.FrozenT > 0f && !e.Winding) && grunts.All(e => cg.Enemies.ContainsKey(e.Id) && cg.HoundsHold(cg.Enemies[e.Id], out unused)), "a grunt is pinned, on every screen");
        Check(dogs().Count(m => m.Stacks == Game.HoundBites && m.LinkTo == brute.Id) >= 2 && g.HoundsHold(brute, out unused), "two hold the brute");
        V2 lay = grunts[0].Pos;
        float hp = grunts[0].Hp;
        step(1f);
        Check(grunts[0].Pos.CloserThan(lay, 3f) && hp - grunts[0].Hp > 20f, "it lies where it is and is bitten" + " (" + (hp - grunts[0].Hp).ToString("0") + ")");
        g.Minions.Remove(dogs().First(m => m.LinkTo == brute.Id).Id);
        Check(!g.HoundsHold(brute, out unused), "one alone doesn't hold it");
        grunts[1].Hp = 5f;
        step(0.6f);
        Check(!g.Enemies.ContainsKey(grunts[1].Id), "a weak one dies of it");

        // --- A teammate ---------------------------------------------------------------------------------------------------------
        call(false);
        cg.Players[client.MyId].Pos = ally.Pos = meAt + new V2(0f, 200f);
        allyHp = ally.MaxHp * 0.3f;
        step(0.3f);
        allyHp = 0f;
        float was = ally.Hp;
        var foe = put(EnemyType.Grunt, 200f, 0f, 1e5f);
        press();
        step(2.5f);
        Check(Math.Abs(ally.Hp - was - 2f * Game.RhHeal) < 6f, "one dog gives a hurt teammate two shots" + " (" + (ally.Hp - was).ToString("0.0") + ")");
        Check(dogs().Count(m => m.Cd > 0f) == 1, "only one of them went");
        allyHp = ally.MaxHp;
        step(0.5f);
        allyHp = 0f;
        ally.Hp = 0f; ally.Downed = true;
        V2 lies = ally.Pos;
        step(0.5f);
        Check(dogs().Count(m => m.Stacks == Game.HoundHauls && m.LinkTo == ally.Id) == 1, "down: one dog comes for them");
        for (int i = 0; i < 300 && ally.Downed; i++) step(dt);
        Check(!ally.Downed && Math.Abs(ally.Hp - ally.MaxHp * Game.RhRaise) < ally.MaxHp * 0.1f, "and has them back up at half health" + " (" + ally.Hp.ToString("0") + ")");
        step(0.3f);
        Check(ally.Pos.DistanceTo(meAt) < lies.DistanceTo(meAt) - 12f && ally.Pos.CloserThan(cg.Me.Pos, 8f), "dragged toward you, on both games" + " (" + (lies.DistanceTo(meAt) - ally.Pos.DistanceTo(meAt)).ToString("0") + ")");

        // --- You go down; the end ---------------------------------------------------------------------------------------------
        allyHp = ally.MaxHp;
        step(0.2f);
        me.Hp = 0f; me.Downed = true;
        for (int i = 0; i < 400 && me.Downed; i++) step(dt);
        Check(!me.Downed, "they get you up too");
        call(false);
        allyHp = ally.MaxHp;
        press();
        step(Game.RhTime + 0.3f);
        Check(dogs().Count == Game.RhPack, "twelve seconds on, they're still there");
        step(Game.RhLeave - Game.RhHowlAt + 0.2f);
        Check(dogs().Count > 0 && dogs().All(m => m.Stacks == Game.HoundHowls && m.Pos.CloserThan(meAt, 130f)), "then round you, howling" + " (" + string.Join(" ", dogs().Select(m => m.Stacks + "@" + m.Pos.DistanceTo(meAt).ToString("0"))) + ")");
        step(Game.RhHowlAt);
        Check(dogs().Count == 0, "and gone");

        // --- A boss, and mastered ---------------------------------------------------------------------------------------------
        call(true);
        var boss = put(EnemyType.Warden, 300f, 0f, 1e6f);
        press();
        Check(dogs().Count == Game.RhPackMastered && dogs()[0].T > Game.RhTimeMastered, "mastered: eight, for 15 s");
        step(3f);
        Check(dogs().Count(m => m.Stacks == Game.HoundBites && m.LinkTo == boss.Id) >= 3 && boss.Hp < 1e6f && !g.HoundsHold(boss, out unused), "a boss is bitten, never held");
        host.Leave(""); client.Leave("");
    }
}
