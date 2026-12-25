using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The Safe Room (Engineer.cs, FieldHospital.cs): the Healer Engineer's ultimate, placed and timed like the Field Hospital. In a Grid run
// the pick's free door opens one cell as a RoomKind.SafeRoom room on every game, for a minute (HospLife) through the wave's end; inside
// it heals and cuts damage taken by 30% (45% mastered), with 3 Medkit gadgets on its floor; no gate (enemies can walk in); its cooldown
// waits while it is up; at the end everyone inside is put out at its door, the Medkits left on the floor go and the room comes off the
// map; outside a Grid run it is a tent at the cursor.
static partial class Program
{
    static void SafeRoomTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var hostAbility = typeof(Game).GetMethod("HostAbility", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);

        var def = Upgrades.Ability(AbilityId.SafeRoom);
        Check(def.Kit == Kit.Engineer && def.Role == Role.Healer && def.Choice == AbilityDef.Ult && def.Capstone != null, "the Safe Room is the Healer Engineer's ultimate");

        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 9, StartWave = 6 }, port, false, "Medic", Role.Healer, 0, 0, Kit.Engineer);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        WaitForLobby(host, client);
        host.StartMatch();
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        Action noPicks = () => { foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; } };
        Run(s, dt, 20f, () => g.State == MatchState.Fighting, noPicks);
        var me = g.Players[1];
        Check(me.Slots[Upgrades.UltSlot].Id == AbilityId.SafeRoom, "in the match the host's ultimate is the Safe Room");

        foreach (var gg in new[] { g, cg }) { gg.Diff.Set(DiffKnob.ArenaExpanding, 1f); gg.Expanded.Clear(); gg.Nodes.Clear(); gg.MysteryDoors.Clear(); gg.ExpandOpen = true; }
        Run(s, dt, 0.6f, () => cg.Expanded.Count == CoreBoxes, noPicks);
        Check(g.HospOnGrid, "a Grid run: the Safe Room opens a cell");
        var ally = g.Players[client.MyId];
        var mine = new HashSet<int>();
        Action clear = () => { foreach (var id in g.Enemies.Keys.Where(k => !mine.Contains(k)).ToList()) g.Enemies.Remove(id); };
        Action<float, V2, V2> step = (secs, at, allyAt) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                clear();
                g.State = MatchState.Fighting;
                me.Pos = at; me.InvulnT = 1f; ally.Pos = allyAt;
                host.Poll(); client.Poll();
                g.FixedStep(dt, new PlayerInput { AimAt = at + new V2(0f, 200f) });
            }
        };

        // --- The cast: the hospital's pick and cell ----------------------------------------------------------------------
        V2 stand = new V2(350f, Expansion.CoreMin.Y + 20f);  // (under the core's top-left cell)
        me.Pos = stand;
        var top = g.HospSpots(me).FirstOrDefault(q => q.Door.X == 350f && q.Door.Y == Expansion.CoreMin.Y);
        Check(top.Free, "the hospital's pick lists the door above as free");
        Action ready = () => { me.Slots[Upgrades.UltSlot].Charges = 1; me.Slots[Upgrades.UltSlot].Timer = 0f; };
        ready();
        int rooms0 = g.Expanded.Count, kits0 = g.Gadgets.Count;
        hostAbility.Invoke(g, new object[] { 1, Upgrades.UltSlot, top.Door, false });
        var z = g.Zones.Values.FirstOrDefault(q => q.Kind == ZoneKind.SafeRoom);
        Check(z != null && g.Expanded.Count == rooms0 + 1 && g.Expanded.Last().Kind == RoomKind.SafeRoom && g.Expanded.Last().X == top.X && g.Expanded.Last().Y == top.Y && Expansion.IsHospital(g.Expanded.Last()),
            "the cast opens the cell behind the door as a Safe Room room");
        Check(z != null && Math.Abs(z.T - Game.HospLife) < 0.01f && Game.HospIsRoom(z) && z.DamageCut == Game.SafeRoomCut, "for a minute, cutting damage by 30%");
        var kits = g.Gadgets.Values.Where(q => q.Kind == GadgetId.Medkit).ToList();
        Check(g.Gadgets.Count == kits0 + Game.SafeRoomKits && kits.Count == Game.SafeRoomKits && kits.All(k => Game.InHospital(z, k.Pos) && k.Owner == 0), "3 Medkits lie inside, anyone's");
        Check(!g.Orbs.Values.Any(o => o.Hosp == z.Id), "no hospital orbs");
        Run(s, dt, 0.5f, () => cg.Expanded.Any(r => r.Kind == RoomKind.SafeRoom), noPicks);
        Check(cg.Expanded.Any(r => r.Kind == RoomKind.SafeRoom) && cg.Zones.Values.Any(q => q.Kind == ZoneKind.SafeRoom && Game.HospIsRoom(q)), "the other screen gets the room and the zone");

        // --- Inside: it heals, it cuts, no gate ---------------------------------------------------------------------------
        V2 inside = z.Pos + new V2(-150f, 150f), outside = top.Door + new V2(0f, 80f);
        ally.Hp = ally.MaxHp * 0.3f;
        float h0 = ally.Hp;
        step(1f, inside, outside);
        Check(Math.Abs(ally.Hp - h0) < 0.5f, "outside the walls: no heal");
        step(1f, inside, z.Pos + new V2(150f, -150f));
        Check(ally.Hp > h0 + 10f, "inside: healed (" + (ally.Hp - h0).ToString("0") + " hp/s)");
        Check((bool)typeof(Game).GetMethod("CutsAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { z, z.Pos + new V2(z.Radius - 10f, z.Radius - 10f) })
            && !(bool)typeof(Game).GetMethod("CutsAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { z, z.Pos + new V2(z.Radius + 30f, 0f) }),
            "the cut covers the whole cell (corners too), not past its walls");
        var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, z.Pos + new V2(0f, 100f), 0f, 0, false });
        e.Hp = e.MaxHp = 1e6f; e.SpawnT = 0f; e.FrozenT = 999f; e.Pos = z.Pos + new V2(0f, 100f); mine.Add(e.Id);
        step(0.2f, inside, outside);
        Check(Game.InHospital(z, e.Pos), "no gate: an enemy inside stays");
        g.Enemies.Remove(e.Id);

        // A Medkit picked up is kept; the cooldown waits.
        var taken = kits[0];
        ally.Gadget = GadgetId.None;
        step(0.2f, inside, taken.Pos);
        typeof(Game).GetMethod("HostFloorGadget", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(g, new object[] { ally, taken.Id, false });  // (the Interact key, Core/Scrap.cs)
        step(0.2f, inside, taken.Pos);
        Check(!g.Gadgets.ContainsKey(taken.Id), "a Medkit can be picked up");
        float fullCd = g.Cooldown(me, Upgrades.UltSlot);
        Check(me.Slots[Upgrades.UltSlot].Charges == 0 && Math.Abs(me.Slots[Upgrades.UltSlot].Timer - fullCd) < 0.01f, "its cooldown waits while it is up");
        g.State = MatchState.Intermission;
        g.FixedStep(dt, new PlayerInput { AimAt = inside });
        Check(z.T > Game.HospEject, "the wave ending doesn't cut it short");

        // --- The end: eject, the Medkits left go, the room comes off ------------------------------------------------------
        z.T = 0.01f;
        me.Pos = inside;
        g.FixedStep(dt, new PlayerInput { AimAt = inside });
        Check(!g.Zones.ContainsKey(z.Id) && !g.Expanded.Any(r => r.Kind == RoomKind.SafeRoom), "time up: the zone and the room are gone");
        Check(!Game.InHospital(z, me.Pos) && me.Pos.DistanceTo(top.Door) < 200f, "you are put out at its door (" + me.Pos + ")");
        Check(!kits.Skip(1).Any(k => g.Gadgets.ContainsKey(k.Id)), "the Medkits left on its floor go with it");
        g.FixedStep(dt, new PlayerInput { AimAt = inside });
        Check(me.Slots[Upgrades.UltSlot].Timer < fullCd - dt * 0.5f, "the cooldown starts once it comes down");
        Run(s, dt, 0.5f, () => !cg.Expanded.Any(r => r.Kind == RoomKind.SafeRoom), noPicks);
        Check(!cg.Expanded.Any(r => r.Kind == RoomKind.SafeRoom), "the other screen loses the room too");

        // Mastered: a deeper cut.
        ready();
        me.Pos = stand;
        g.State = MatchState.Fighting;
        typeof(Game).GetMethod("CastHospital", flags).Invoke(g, new object[] { me, top.Door, true, ZoneKind.SafeRoom });  // (the capstone: cap)
        var mz = g.Zones.Values.FirstOrDefault(q => q.Kind == ZoneKind.SafeRoom);
        Check(mz != null && mz.DamageCut == Game.SafeRoomCutMastered, "mastered: it cuts 45%");
        g.Expanded.RemoveAll(r => r.Kind == RoomKind.SafeRoom);
        step(0.1f, stand, outside);
        Check(mz != null && !g.Zones.ContainsKey(mz.Id), "its room gone (a map reset): it ends at once");

        // --- Outside a Grid run: a tent at the cursor --------------------------------------------------------------------
        g.Diff.Set(DiffKnob.ArenaExpanding, 0f);
        Check(!g.HospOnGrid, "no Grid run: no door spots");
        me.Pos = new V2(800f, 450f);
        ready();
        hostAbility.Invoke(g, new object[] { 1, Upgrades.UltSlot, new V2(800f, 300f), false });
        var tz = g.Zones.Values.FirstOrDefault(q => q.Kind == ZoneKind.SafeRoom);
        Check(tz != null && !Game.HospIsRoom(tz) && tz.Pos.DistanceTo(new V2(800f, 300f)) < 1f && tz.Radius == Game.HospTentRadius && Math.Abs(tz.T - Game.HospLife) < 0.01f,
            "a tent goes up at the cursor, for a minute");
        host.Leave(""); client.Leave("");
    }
}
