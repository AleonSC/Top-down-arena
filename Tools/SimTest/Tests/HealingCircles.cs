using System;
using System.Reflection;
using Arena;

// Who the healing aura shows on (Core/HealingCircles.cs): allies a healing circle is really healing, the same on every screen.
static partial class Program
{
    static void HealingCirclesTest(float dt)
    {
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Tank", Role.Tank, 0, 0, Kit.Soldier);
        var client = JoinAs(port, false, "Healer", Role.Healer, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        var tank = g.Players[1];
        var healer = g.Players[2];
        V2 mid = new V2(800f, 450f), far = mid + new V2(400f, 0f);

        tank.Pos = mid; healer.Pos = mid + new V2(60f, 0f); tank.Hp = tank.MaxHp * 0.5f; tank.Wound = 0f;
        Check(Math.Abs(g.CircleHealing(tank) - Game.AuraHealAt(healer, tank.Pos)) < 0.01f, "a hurt ally in the Healer's aura is being healed at its rate");
        tank.Hp = tank.MaxHp;
        Check(g.CircleHealing(tank) == 0f, "not at full health");
        tank.Wound = 20f; tank.Hp = tank.HealCap;
        Check(g.CircleHealing(tank) > 0f, "a wound being mended counts");
        tank.Wound = 0f; tank.Hp = tank.MaxHp * 0.5f; tank.Downed = true;
        Check(g.CircleHealing(tank) == 0f, "not while downed");
        tank.Downed = false; healer.Hp = healer.MaxHp * 0.5f;
        Check(g.CircleHealing(healer) == 0f, "the Healer's own aura doesn't show on them");
        healer.Pos = far;
        Check(g.CircleHealing(tank) == 0f, "nothing outside the aura");

        // The zones, against what they really heal.
        var add = typeof(Game).GetMethod("AddZone", BindingFlags.NonPublic | BindingFlags.Instance);
        healer.Slots[Upgrades.UltSlot].Id = AbilityId.PilgrimsStandard;  // (a banner comes down if its owner doesn't have it)
        float plain = 0f;  // what 2 s bring back with no circle at all
        foreach (var kind in new[] { ZoneKind.DecoyDummy /* none */, ZoneKind.SanctumSigil, ZoneKind.HealingRain, ZoneKind.HallowedBlade, ZoneKind.Sanctum, ZoneKind.PilgrimsStandard, ZoneKind.HoneyPool })
        {
            g.Zones.Clear(); g.Enemies.Clear(); g.Bullets.Clear();
            tank.Pos = mid; healer.Pos = client.Game.Players[2].Pos = far;  // (its own game says where a player is)
            bool none = kind == ZoneKind.DecoyDummy;
            Run(s, dt, 0.5f);  // (the last zone gone from the other screen)
            tank.Hp = tank.MaxHp * 0.3f;
            if (!none)
                add.Invoke(g, new object[] { kind, healer, mid, 100f, 6f });
            float hp = tank.Hp, seen = 0f, seenThere = 0f;
            for (int i = 0; i < 120; i++)
            {
                tank.Pos = mid; healer.Pos = client.Game.Players[2].Pos = far;
                foreach (var z in g.Zones.Values)
                    if (z.Kind == kind)
                        z.Pos = mid;  // (the Sigil follows its caster)
                seen = Math.Max(seen, g.CircleHealing(tank));
                Run(s, dt, dt, null);
                Player there;
                if (client.Game.Players.TryGetValue(1, out there))
                    seenThere = Math.Max(seenThere, client.Game.CircleHealing(there));
            }
            if (none)
            {
                plain = tank.Hp - hp;
                Check(seen == 0f && seenThere == 0f, "nothing shows with no circle there (" + plain.ToString("0.0") + " HP back by itself)");
                continue;
            }
            Check(tank.Hp > hp + plain + 4f && seen > 0f, kind + " heals, and it shows (" + (tank.Hp - hp).ToString("0.0") + " HP, " + seen.ToString("0.0") + "/s)");
            Check(seenThere > 0f, kind + " shows on the other screen too");
        }
        g.Zones.Clear();
        s[0].Leave(""); s[1].Leave("");
    }
}
