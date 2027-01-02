using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// Decoy Dummy (DecoyDummy.cs), the Healer Soldier's 4th choice: the table (three charges, 8 s), the pick reaching the match, put down in
// front of you wherever the cursor is, with a hop back; up once it has puffed up; regular enemies near it run to it and hold their fire (not
// heavy ones, mini-bosses or bosses), shots and blows wear it, a blow is answered by a bonk, enemies kept off it, a 4th deflating the oldest, the
// pop touching nobody, deflating when its time is up and when the wave ends, replicated, mastery and the Double-Ply card.
static partial class Program
{
    static void DecoyDummyTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var hostAbility = typeof(Game).GetMethod("HostAbility", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var shoot = typeof(Game).GetMethod("SpawnBullet", flags);
        var decoyTarget = typeof(Game).GetMethod("DecoyTarget", flags);

        var def = Upgrades.Ability(AbilityId.DecoyDummy);
        Check(def.Name == "Decoy Dummy" && def.Choice == AbilityDef.Fourth && def.Kit == Kit.Soldier && def.Role == Role.Healer && def.Cooldown == 8f && def.ExtraCharges == 2,
            "Decoy Dummy: an 8 s, three-charge Healer Soldier 1st ability on the 4th key");
        Check(Upgrades.AbilityLimit(Role.Healer, Kit.Soldier) == 4 && Upgrades.FirstAbility(Role.Healer, Kit.Soldier, 3) == AbilityId.DecoyDummy
            && Upgrades.FirstAbility(Role.Healer, Kit.Soldier, 2) == AbilityId.PillMortar, "the Healer Soldier's 4th key is Decoy Dummy; its first three are unchanged");

        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Medic", Role.Healer, 0, 3, Kit.Soldier);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 0, Kit.Knight);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        Check(me.Slots[0].Id == AbilityId.DecoyDummy && me.Slots[0].MaxCharges == 3 && client.Game.Players[1].Slots[0].Id == AbilityId.DecoyDummy,
            "the 4th choice reaches the run as the 1st ability, with three charges");
        g.DevSetGod(1, true); g.DevSetGod(2, true);

        V2 mePos = new V2(400f, 450f), aimAt = new V2(600f, 450f);
        var spots = new Dictionary<Enemy, V2>();
        Func<EnemyType, V2, bool, Enemy> make = (type, at, pinned) =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            e.Hp = e.MaxHp = 1e6f; e.SpawnT = 0f; e.FireT = 99f;
            if (pinned) spots[e] = at;
            return e;
        };
        bool loose = false;
        Action<float> step = secs =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                foreach (var kv in spots) { kv.Key.Pos = kv.Value; kv.Key.FireT = 99f; }
                foreach (var e in g.Enemies.Values) e.FireT = 99f;
                if (!loose) me.Pos = mePos;
                host.Poll(); client.Poll();
                g.FixedStep(dt, new PlayerInput { AimAt = aimAt });
            }
        };
        Action reset = () =>
        {
            g.Enemies.Clear(); spots.Clear(); g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear();
            me.Pos = mePos; me.Slots[0].Charges = 3; me.Slots[0].Timer = 0f;
            me.MasteryXp.Remove(AbilityId.DecoyDummy);
            make(EnemyType.Grunt, new V2(1500f, 900f), true);  // out of the way, so the wave goes on
        };
        Func<V2, Zone> cast = at =>
        {
            me.Slots[0].Charges = Math.Max(1, me.Slots[0].Charges);
            int top = g.Zones.Count == 0 ? -1 : g.Zones.Keys.Max();
            hostAbility.Invoke(g, new object[] { 1, 0, at, false });
            return g.Zones.Values.FirstOrDefault(z => z.Kind == ZoneKind.DecoyDummy && z.Id > top);
        };
        Func<List<Zone>> dummies = () => g.Zones.Values.Where(z => z.Kind == ZoneKind.DecoyDummy && z.T > 0f).OrderBy(z => z.Id).ToList();
        Action<V2, V2, int> volley = (from, vel, n) => { for (int i = 0; i < n; i++) shoot.Invoke(g, new object[] { Defs.SmallShot, from + new V2(i * 3f, 0f), vel, 0f, 6f, 10f, 0, false, 0f }); };
        Action<float> upFor = secs => step(Game.DecoyFly + Game.DecoyInflate + secs);

        // Put down in front of you, wherever the cursor is, with this wave's health; three charges.
        reset();
        me.Aim = 0f;
        var d0 = cast(mePos + new V2(0f, 900f));
        float hp = Game.DecoyHealth(g.Wave, false);
        Check(d0 != null && d0.Pos.DistanceTo(mePos + new V2(Game.DecoyAhead, 0f)) < 1f && d0.BlockHp == hp && Math.Abs(hp - (Game.DecoyHp + Game.DecoyHpPerWave * (g.Wave - 1))) < 0.01f,
            "the dummy goes down right in front of you with 40 health + 4 a wave");
        Check(me.Slots[0].Charges == 2, "it spends one of three charges");
        mePos = new V2(400f, 650f);  // (you, well out of the way)

        // Not up (no pull, no blocking) while it's being put down or puffing up.
        Check(!Game.DecoyUp(d0), "it isn't up the moment it's put down");
        var near = make(EnemyType.Grunt, d0.Pos + new V2(150f, 0f), true);
        V2 tp = (V2)decoyTarget.Invoke(g, new object[] { near, mePos });
        Check(tp.DistanceTo(mePos) < 1f, "and enemies ignore it until it's up");
        volley(d0.Pos + new V2(60f, 0f), new V2(-600f, 0f), 1);
        step(0.12f);
        Check(d0.BlockHp == hp, "shots fly through till it's up");
        g.Bullets.Clear();
        step(Game.DecoyFly + Game.DecoyInflate);
        Check(Game.DecoyUp(d0), "up once it has puffed up (0.46 s)");

        // The pull: regular enemies within 240 px go for it; farther ones, heavy ones and bosses don't.
        tp = (V2)decoyTarget.Invoke(g, new object[] { near, mePos });
        Check(tp.DistanceTo(d0.Pos) < 1f && near.Lured, "a regular enemy within 240 px goes for it");
        var away = make(EnemyType.Grunt, d0.Pos + new V2(0f, -300f), true);
        tp = (V2)decoyTarget.Invoke(g, new object[] { away, mePos });
        Check(tp.DistanceTo(mePos) < 1f && !away.Lured, "one farther than 240 px keeps to its own target");
        var heavy = make(EnemyType.Thunderhead, d0.Pos + new V2(0f, -100f), true);
        var boss = new Enemy { Type = EnemyType.Warden, Def = Defs.Get(EnemyType.Warden), Pos = d0.Pos + new V2(100f, 0f) };
        Check(((V2)decoyTarget.Invoke(g, new object[] { boss, mePos })).DistanceTo(mePos) < 1f && ((V2)decoyTarget.Invoke(g, new object[] { heavy, mePos })).DistanceTo(mePos) < 1f,
            "a boss and a heavy enemy aren't fooled");
        foreach (var e in new[] { near, away, heavy }) { g.Enemies.Remove(e.Id); spots.Remove(e); }

        // A shooter drawn to it runs right up to it instead of keeping its distance, and holds its fire.
        d0.BlockHp = d0.SoakMax = 1e5f;
        var walker = make(EnemyType.Grunt, d0.Pos + new V2(200f, -40f), false);
        float start = walker.Pos.DistanceTo(d0.Pos);
        bool shot = false;
        for (int f = 0; f < 60 * 3; f++)
        {
            me.Pos = mePos;
            walker.FireT = Math.Min(walker.FireT, 1f);
            host.Poll(); client.Poll();
            g.FixedStep(dt, new PlayerInput { AimAt = aimAt });
            shot |= g.Bullets.Values.Any(b => b.Owner == 0 && b.Pos.DistanceTo(walker.Pos) < 30f);
        }
        Console.WriteLine("  decoy: a Grunt {0:0} px off ends {1:0} px away; fired {2}", start, walker.Pos.DistanceTo(d0.Pos), shot);
        Check(walker.Pos.DistanceTo(d0.Pos) < Game.DecoyR + walker.Radius + 50f && !shot, "a shooter near it runs right up to it and holds its fire");
        g.Enemies.Remove(walker.Id);
        d0.BlockHp = d0.SoakMax = hp;

        // Enemy shots stop on it and wear it; your own pass.
        g.Bullets.Clear();
        float scale = g.EnemyDamageScale(Math.Max(1, g.Wave));
        volley(d0.Pos + new V2(0f, -120f), new V2(0f, 400f), 2);
        step(0.5f);
        Check(!g.Bullets.Values.Any(b => b.Owner == 0), "enemy shots that reach it stop there");
        Console.WriteLine("  decoy: 2 shots of 10, health {0:0.0} of {1:0} (scale {2:0.00})", d0.BlockHp, hp, scale);
        Check(Math.Abs(hp - d0.BlockHp - 20f * scale) < 0.5f, "each shot wears it by what it would have hit for");
        Check(g.Effects.Any(e => e.Kind == FxKind.DecoyHit), "each hit is sent as a look");
        var cd = client.Game.Zones.Values.FirstOrDefault(z => z.Kind == ZoneKind.DecoyDummy);
        Check(cd != null && Math.Abs(client.Game.DecoyFrac(cd) - d0.BlockHp / hp) < 0.01f && Math.Abs(cd.Aim - d0.Aim) < 0.01f,
            "other screens see the dummy and its health left");
        g.Bullets.Clear();
        float before = d0.BlockHp;
        shoot.Invoke(g, new object[] { Defs.TankShot, d0.Pos - new V2(40f, 0f), new V2(600f, 0f), 0f, 6f, 10f, 1, false, 0f });
        step(0.2f);
        Check(d0.BlockHp == before && g.Bullets.Values.Any(b => b.Owner == 1 && b.Pos.X > d0.Pos.X + 20f), "your team's shots pass through");
        g.Bullets.Clear();

        // A body against it beats it every half second, is kept outside it, and gets bonked: 15 damage, shoved, stunned.
        d0.BlockHp = d0.SoakMax = 1e5f;
        d0.TickT = 0f;
        var biter = make(EnemyType.Grunt, d0.Pos + new V2(0f, -4f), false);
        g.Effects.Clear();
        step(dt * 2f);
        Check(d0.BlockHp < 1e5f && biter.Pos.DistanceTo(d0.Pos) >= Game.DecoyR + biter.Radius - 1f, "a body against it beats it and can't stand inside it");
        Check(biter.Hp == biter.MaxHp && biter.StunT <= 0f, "it takes a moment to swing back");
        float off = biter.Pos.DistanceTo(d0.Pos);
        step(Game.DecoySwingBack);
        Check(g.Effects.Any(e => e.Kind == FxKind.DecoyBonk) && Math.Abs(biter.MaxHp - biter.Hp - Game.DecoyBonkDamage * me.Stats.DmgMult) < 0.5f && biter.StunT > 0.2f, "then it bonks whoever hit it: 15 damage and a stun");
        step(0.2f);
        Console.WriteLine("  decoy: the bonk shoved a grunt {0:0} px", biter.Pos.DistanceTo(d0.Pos) - off);
        Check(biter.Pos.DistanceTo(d0.Pos) > off + 20f, "and a shove");
        step(1.5f);
        Check(biter.MaxHp - biter.Hp > Game.DecoyBonkDamage * me.Stats.DmgMult * 1.5f, "it comes back for more, and gets more");
        g.Enemies.Remove(biter.Id);

        // Three at most: a fourth deflates the oldest.
        reset();
        var a1 = cast(new V2(600f, 300f)); var a2 = cast(new V2(600f, 450f)); var a3 = cast(new V2(600f, 600f));
        Check(dummies().Count == 3, "three can stand at once");
        cast(new V2(500f, 700f));
        Check(dummies().Count == 3 && !dummies().Any(z => z.Id == a1.Id) && g.Effects.Any(e => e.Kind == FxKind.DecoyFold), "a fourth deflates the oldest");

        // Worn out it pops, and touches nobody.
        reset();
        var p0 = cast(aimAt);
        upFor(0.05f);
        var grunt = make(EnemyType.Grunt, p0.Pos + new V2(60f, 0f), true);
        p0.BlockHp = 5f * scale;
        g.Effects.Clear();
        volley(p0.Pos + new V2(0f, -90f), new V2(0f, 600f), 1);
        step(0.25f);
        Check(!g.Zones.ContainsKey(p0.Id) && g.Effects.Any(e => e.Kind == FxKind.DecoyPop), "at 0 health it pops");
        Check(grunt.Hp == grunt.MaxHp && grunt.StunT <= 0f, "which does nothing to anyone");

        // Your own game: you hop back from it.
        reset();
        loose = true;
        for (int f = 0; f < 50; f++) { host.Poll(); client.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = me.Pos + new V2(200f, 0f), Ability = f == 2 }); }
        loose = false;
        Console.WriteLine("  decoy: the hop took you {0:0} px", mePos.X - me.Pos.X);
        Check(dummies().Count == 1 && mePos.X - me.Pos.X > 30f && mePos.X - me.Pos.X < 60f, "putting one down, you hop back from it");

        // Its time runs out: it deflates.
        reset();
        var t0 = cast(aimAt);
        t0.BlockHp = t0.SoakMax = 1e6f;  // (the wave's own enemies come for it meanwhile)
        step(Game.DecoyFly + Game.DecoyInflate + Game.DecoyLife + 0.1f);
        Check(!g.Zones.ContainsKey(t0.Id) && g.Effects.Any(e => e.Kind == FxKind.DecoyFold), "after 12 s up it deflates");

        // Mastered: 50% more health, and it hits back twice as hard.
        reset();
        me.MasteryXp[AbilityId.DecoyDummy] = 1e9f;
        var m0 = cast(aimAt);
        Check(m0 != null && Math.Abs(m0.BlockHp - hp * Game.DecoyHpMastered) < 0.01f && m0.Bonk == Game.DecoyBonkMastered, "mastered: 50% more health, and it bonks for 30");
        me.MasteryXp.Remove(AbilityId.DecoyDummy);

        // Double-Ply (Rare, two stacks): 50% more health each.
        var card = Upgrades.All.FirstOrDefault(u => u.Name == "Double-Ply");
        Check(card != null && card.Rarity == Rarity.Rare && card.RequiresAbility == AbilityId.DecoyDummy && card.MaxStacks == 2, "Double-Ply: a Rare card for Decoy Dummy, two stacks");
        reset();
        var st = new Stats();
        card.Apply(st); card.Apply(st);
        me.Stats.DecoyHpMult = st.DecoyHpMult;
        var c0 = cast(aimAt);
        Check(Math.Abs(c0.BlockHp - hp * 2f) < 0.5f, "two stacks double its health");
        me.Stats.DecoyHpMult = 1f;

        // The fight ends: they deflate.
        cast(new V2(600f, 300f));
        step(0.5f);
        int standing = dummies().Count;
        Check(standing == 2, "(dummies standing before the wave ends)");
        g.Effects.Clear();
        typeof(Game).GetMethod("WaveCleared", flags).Invoke(g, null);
        Check(dummies().Count == 0 && g.Effects.Count(e => e.Kind == FxKind.DecoyFold) == standing, "they deflate when the wave is cleared");

        host.Leave(""); client.Leave("");
    }
}
