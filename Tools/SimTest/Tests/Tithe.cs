using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// Vein Tithe (VeinTithe.cs): the arteries to every enemy on screen, held enemies that can't move from when theirs strikes, the per-enemy health drain, 40%
// less damage dealt, the slow, dead enemies dropping out, the burst at 15 s, at the blood floor and on a second press, going down, and the mastered length.
static partial class Program
{
    static void TitheTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var hostAbility = typeof(Game).GetMethod("HostAbility", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var hurt = typeof(Game).GetMethod("HurtEnemy", flags);
        var masteredField = typeof(Game).GetField("castMastered", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Blood", Role.Tank, 0, 0, Kit.Hemomancer);
        var client = JoinAs(port, false, "Friend", Role.Healer, 0, 0, Kit.Knight);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1]; var ally = g.Players[2];
        g.DevSetGod(2, true);
        me.Slots[Upgrades.UltSlot].Id = AbilityId.VeinTithe;
        var def = Upgrades.Ability(AbilityId.VeinTithe);
        Check(def.Name == "Vein Tithe" && def.Cooldown == 75f && Upgrades.Ultimate(Role.Tank, Kit.Hemomancer) == AbilityId.VeinTithe, "the tank Hemomancer's ultimate is Vein Tithe, 75 s");

        V2 mePos = new V2(300f, 450f);
        var mine = new HashSet<int>();
        Func<V2, Enemy> make = at =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, at, 0f, 0, false });
            e.Hp = e.MaxHp = 1e6f; e.SpawnT = 0f; mine.Add(e.Id); return e;
        };
        Action<float> step = secs => { for (int f = 0; f < secs / dt; f++) { foreach (var id in g.Enemies.Keys.Where(k => !mine.Contains(k)).ToList()) g.Enemies.Remove(id); g.Bullets.Clear(); me.Pos = mePos; ally.Pos = new V2(200f, 300f); host.Poll(); client.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(900f, 450f) }); } };
        Action reset = () => { mine.Clear(); g.Enemies.Clear(); g.Bullets.Clear(); g.Effects.Clear(); me.Hp = me.MaxHp; me.Downed = false; me.UltT = 0f; me.TitheClock = 0f; me.Tithed.Clear(); me.Slots[Upgrades.UltSlot].Charges = 1; me.Pos = mePos; masteredField.SetValue(g, false); };
        Func<float, float> dealt = amount => { var t = make(new V2(1400f, 800f)); float h = t.Hp; hurt.Invoke(g, new object[] { t, amount, 1 }); float d = h - t.Hp; g.Enemies.Remove(t.Id); return d; };

        // Casting: every enemy on screen is held, except one still spawning.
        reset();
        var foes = new List<Enemy>();
        for (int i = 0; i < 5; i++) foes.Add(make(new V2(450f + i * 40f, 350f + (i % 2) * 200f)));
        var spawning = make(new V2(500f, 600f)); spawning.Pos = new V2(500f, 600f); spawning.SpawnT = 5f;
        float normal = dealt(100f);
        float walk = me.Speed;
        hostAbility.Invoke(g, new object[] { 1, Upgrades.UltSlot, mePos, false });
        Check(me.UltT == Game.TitheLen && Game.TitheActive(me) && me.Tithed.Count == 5 && !me.Tithed.Contains(spawning.Id), "casting goes for every enemy on screen (not one still spawning), for 15 s");
        Check(foes.All(e => e.GraspT <= 0f), "nobody is held before the heart is out");
        var far = make(new V2(300f + Game.TitheRadius + 100f, 450f)); var edge = make(new V2(300f + Game.TitheRadius + 100f, 450f));
        step(0.1f);
        Check(!me.Tithed.Contains(far.Id), "an enemy outside the radius isn't tethered");
        edge.Pos = new V2(300f + Game.TitheRadius - 20f, 450f); step(0.1f);
        Check(me.Tithed.Contains(edge.Id) && !me.Tithed.Contains(far.Id), "an enemy that enters the radius while it's active becomes tethered");
        g.Enemies.Remove(far.Id); g.Enemies.Remove(edge.Id); mine.Remove(far.Id); mine.Remove(edge.Id); me.Tithed.Remove(edge.Id);
        Check(me.Tithed.Select(id => g.Enemies[id].Pos.DistanceTo(mePos)).SequenceEqual(me.Tithed.Select(id => g.Enemies[id].Pos.DistanceTo(mePos)).OrderBy(d => d)), "the tendrils reach the nearest first");
        float cut = dealt(100f);
        Console.WriteLine("  tithe: damage {0:0.0} -> {1:0.0}", normal, cut);
        Check(Math.Abs(cut / normal - Game.TitheOutputMult) < 0.01f, "you deal 40% less damage while it lasts");
        Check(Math.Abs(me.Speed / walk - Game.TitheSlow) < 0.01f, "you move at 65% speed while it lasts");

        spawning.SpawnT = 1e6f;  // keep it spawning for the rest of the test
        // Held enemies don't move or shoot.
        step(1.1f);
        var before = foes.Select(e => e.Pos).ToList();
        step(1.9f);
        Check(foes.Select((e, i) => e.Pos.DistanceTo(before[i])).Max() < 1f && foes.All(e => e.GraspT > 0f), "held enemies stay where they are");
        Check(client.Game.Players[1].Tithed.Count == 5 && client.Game.Players[1].TitheClock > 1f, "other screens see the arteries");

        // The drain: 0.25% of max health a second per enemy, after the tendrils have reached.
        float regen = g.PassiveRegen + me.Stats.Regen;
        float h0 = me.Hp = me.MaxHp * 0.9f;
        step(4f);
        float lost = h0 - me.Hp;
        float want = me.MaxHp * Game.TitheCost * 5f * 4f - regen * 4f;
        Console.WriteLine("  tithe: lost {0:0.0} in 4 s (expect about {1:0.0}); max {2:0}", lost, want, me.MaxHp);
        Check(Math.Abs(lost - want) < me.MaxHp * 0.01f + 1f, "five enemies cost 2% of max health a second");
        Check(me.InvulnT <= 0.01f, "the drain gives no hit grace");

        // A dead enemy drops out of the hold and the bill.
        foes[0].Hp = 0f;
        step(0.2f);
        Check(!me.Tithed.Contains(foes[0].Id) && me.Tithed.Count <= 4, "a dead enemy is let go and stops costing");

        // At 15 s the heart is crushed: 120 to everyone held, thrown up and out and stunned; for the last moment it costs nothing.
        g.Effects.Clear();
        var left = foes.Skip(1).ToList(); var hp = left.Select(e => e.Hp).ToList(); var was = left.Select(e => e.Pos.DistanceTo(mePos)).ToList();
        step(me.UltT - 0.3f);
        Check(Game.TitheEnding(me) && left.All(e => e.GraspT > 0f) && left.Select((e, i) => e.Hp - hp[i]).All(d => d == 0f), "the heart is pulled down first, everyone still held and unhurt");
        float whole = dealt(100f) / Game.TitheOutputMult;  // (your damage now, Blood Price and all, without the cut)
        h0 = me.Hp; step(0.2f);
        Check(me.Hp >= h0, "the ending costs nothing");
        step(0.6f);
        Console.WriteLine("  tithe: the burst deals {0}", string.Join(" ", left.Select((e, i) => (hp[i] - e.Hp).ToString("0.0"))));
        Check(left.Select((e, i) => hp[i] - e.Hp).All(d => Math.Abs(d - whole * Game.TitheBurstDmg / 100f) < 2f), "everyone held takes 120 as it's crushed, not cut by the 40%");
        Check(left.Select((e, i) => e.Pos.DistanceTo(mePos) - was[i]).Min() > 30f && left.All(e => e.StunT > 0f), "they are thrown away from you and stunned");
        Check(!Game.TitheActive(me) && me.Tithed.Count == 0 && me.UltT <= 0f, "it ends when the 15 s are up");
        Check(g.Effects.Count(e => e.Kind == FxKind.TitheBurst) == 4 && g.Effects.Count(e => e.Kind == FxKind.TitheCrush) == 1, "one burst for each enemy held, one for the heart");
        me.Hp = me.MaxHp;
        float after = dealt(100f);
        Check(Math.Abs(after - normal) < 0.01f, "damage is back to normal");

        // The drain ends it at the blood floor (20%) instead of downing you, and the enemies are freed.
        reset();
        make(new V2(500f, 450f));
        hostAbility.Invoke(g, new object[] { 1, Upgrades.UltSlot, mePos, false });
        step(Game.TitheReach + 0.1f);
        me.Hp = me.MaxHp * Game.HemoFloor + 0.05f;
        step(1f);
        Check(g.Effects.Any(e => e.Kind == FxKind.TitheBurst), "...with its burst");
        Check(!me.Downed && !Game.TitheActive(me) && me.Tithed.Count == 0 && Math.Abs(me.Hp - me.MaxHp * Game.HemoFloor) < 0.5f, "the drain ends it at the blood floor, never downing you");
        reset();

        // The key again ends it early with the same burst, once the arteries have hold of them; no cooldown spent, and a double tap does nothing.
        var one1 = make(new V2(500f, 450f)); var storm = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Thunderhead, new V2(300f, 620f), 0f, 0, false });
        storm.Hp = storm.MaxHp = 1e6f; storm.SpawnT = 0f; mine.Add(storm.Id);
        hostAbility.Invoke(g, new object[] { 1, Upgrades.UltSlot, mePos, false });
        int charges = me.Slots[Upgrades.UltSlot].Charges;
        step(0.3f);
        hostAbility.Invoke(g, new object[] { 1, Upgrades.UltSlot, mePos, false });
        step(1.5f);
        Check(Game.TitheActive(me) && !Game.TitheEnding(me) && g.TithePress(me, Upgrades.UltSlot), "a double tap doesn't end it");
        float h1 = one1.Hp, b0 = storm.Hp; V2 bp = storm.Pos;
        hostAbility.Invoke(g, new object[] { 1, Upgrades.UltSlot, mePos, false });
        Check(Game.TitheEnding(me) && me.Slots[Upgrades.UltSlot].Charges == charges, "pressing again crushes the heart, no charge spent");
        step(Game.TitheCrush + 0.28f);
        Check(!Game.TitheActive(me) && h1 - one1.Hp > 100f && b0 - storm.Hp > 50f, "...with the same burst");
        Check(Game.Airborne(one1) && !Game.Airborne(storm) && storm.Pos.DistanceTo(bp) < 20f, "a Heavy is hit but hardly moved");

        // Going down only lets them go.
        reset();
        var spared = make(new V2(500f, 450f));
        hostAbility.Invoke(g, new object[] { 1, Upgrades.UltSlot, mePos, false });
        step(2f);
        g.Effects.Clear(); h1 = spared.Hp; me.Downed = true;
        step(0.5f);
        Check(!Game.TitheActive(me) && spared.Hp == h1 && g.Effects.Any(e => e.Kind == FxKind.TitheSnap) && g.Effects.All(e => e.Kind != FxKind.TitheBurst), "going down lets them go without the burst");
        reset();

        // Bosses cost four times as much; mastered costs 25% less and lasts 20 s.
        make(new V2(520f, 450f));
        hostAbility.Invoke(g, new object[] { 1, Upgrades.UltSlot, mePos, false });
        float one = g.TitheRate(me);
        Check(Math.Abs(one - Game.TitheCost) < 1e-6f, "one enemy costs 0.4% of max health a second");
        reset();
        make(new V2(520f, 450f));
        me.MasteryXp[AbilityId.VeinTithe] = 1e6f;
        hostAbility.Invoke(g, new object[] { 1, Upgrades.UltSlot, mePos, false });
        Check(me.UltT == Game.TitheLenMastered && Math.Abs(g.TitheRate(me) - Game.TitheCost * Game.TitheMasteredCost) < 1e-6f, "mastered it lasts 20 s and costs 25% less");
        me.MasteryXp.Remove(AbilityId.VeinTithe);
        reset();
        Check(Game.TitheBossMult == 4f && Game.TitheMasteredCost == 0.75f, "a boss costs four times as much and mastered costs 25% less");
        Check(Game.TitheGrown(0f, 0) == 0f && Game.TitheGrown(Game.TitheReach, 5) >= 0.99f, "every tendril has fully grown by 1.2 s (the view from above)");
        Check(Game.TitheStrikeAt(0f, Game.TitheRadius) < Game.TitheReach, "every artery strikes before you start paying");
        Check(def.Capstone.Contains("20 s"), "the mastery text says what it does");
    }
}
