using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Healer Ninja's fourth weapon, the Twin Tessen (TwinTessen.cs).
static partial class Program
{
    /// Holding Fire runs the Paper Crane: the Great Unfurl cuts what's ahead three times and brushes an ally, the Silk Whirl draws enemies in,
    /// the Lotus throws them up, ten cranes come down on them, the Great Crane turns shots round, goes far and gives Tailwind; petals heal
    /// the hurt ally; hits fill Breeze (seen on the other screen); a pause or the parry starts it over. Alt, one tap: the Swallow Dance goes
    /// past four enemies and home, nothing hurts you, the fans shut on everyone round it, 6 s; a full Breeze: two more; Divine Wind is its card.
    static void TwinTessenTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var shoot = typeof(Game).GetMethod("SpawnBullet", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Crane", Role.Healer, 3, 0, Kit.Ninja);
        var client = JoinAs(port, false, "Friend", Role.Dps, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        var ally = g.Players[2];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Check(me.Weapon.Id == WeaponId.TwinTessen && Defs.WeaponCount(Role.Healer, Kit.Ninja) == 4, "the Healer Ninja's fourth key is the Twin Tessen (" + me.Weapon.Id + ")");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        V2 from = new V2(500f, 450f), right = from + new V2(400f, 0f), allyAt = from + new V2(70f, 40f);
        Func<EnemyType, V2, Enemy> Dummy = (type, at) =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        V2 allyPos = allyAt;
        Action<float, bool, bool> Step = (secs, fire, alt) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                me.Pos = from; ally.Pos = allyPos; client.Game.Players[2].Pos = allyPos; queue.Clear(); ClearSquads(g);
                foreach (var e in g.Enemies.Values) e.FireT = 99f;
                foreach (var x in s) { x.Poll(); ally.Pos = allyPos; x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = right, Fire = fire, WeaponAction = alt } : new PlayerInput()); }
            }
        };
        Func<Enemy, float> took = e => e.MaxHp - e.Hp;
        float unit = me.Weapon.Damage * me.Stats.DmgMult;
        queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear();

        // the Paper Crane, Fire held
        Func<int, float, bool> UntilStep = (step, secs) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                if (TessenMotion.StepOf(me.Combo) == step) return true;
                Step(dt, true, false);
            }
            return false;
        };
        var ahead = Dummy(EnemyType.Grunt, from + new V2(90f, -20f));
        var far = Dummy(EnemyType.Grunt, from + new V2(250f, 0f));
        var behind = Dummy(EnemyType.Brute, from + new V2(-120f, 0f));
        ally.Hp = ally.MaxHp * 0.3f;
        float allyHp0 = ally.Hp;
        Step(0.5f, true, false);
        Check(Math.Abs(took(ahead) - unit * 2.2f) < 0.6f, "the Great Unfurl cuts the enemy ahead three times, for 22 (" + took(ahead).ToString("0.#") + ")");
        Check(took(far) == 0f && took(behind) == 0f, "and not one far off or behind");
        Check(ally.Hp > allyHp0 + 9f, "it heals the ally it reaches 10 (" + (ally.Hp - allyHp0).ToString("0.#") + ")");
        Check(me.TtBreeze > 0, "the hits fill Breeze (" + me.TtBreeze + ")");
        Check(client.Game.Effects.Any(e => e.Kind == FxKind.TessenStep), "the other screen sees the steps (FxKind.TessenStep)");

        Check(UntilStep(2, 1f), "then the Silk Whirl");
        ahead.Pos = from + new V2(180f, 0f);
        float took0 = took(ahead);
        Step(0.85f, true, false);
        Check(ahead.Pos.DistanceTo(from) < 130f && took(ahead) > took0 + unit * 2f, "it draws an enemy 180 px off in close (" + ahead.Pos.DistanceTo(from).ToString("0") + " px) and cuts it over and over (" + (took(ahead) - took0).ToString("0.#") + ")");

        Check(UntilStep(3, 1f), "then the Lotus");
        ahead.Pos = from + new V2(100f, 0f);
        took0 = took(ahead);
        bool up = false, petals = false;
        ally.Hp = ally.MaxHp * 0.3f;
        allyPos = from + new V2(-200f, 0f);  // out of every step's reach: only petals can heal it
        for (int f = 0; f < 1f / dt; f++) { Step(dt, true, false); up |= ahead.AirT > 0f; petals |= client.Game.Effects.Any(e => e.Kind == FxKind.TessenPetals); }
        Check(up && Math.Abs(took(ahead) - took0 - unit * 2.6f) < 0.6f, "it throws up the enemy it opens under and closes on it, for 26 (" + (took(ahead) - took0).ToString("0.#") + ")");
        Step(0.35f, true, false);
        Check(petals && Math.Abs(ally.Hp - ally.MaxHp * 0.3f - 3f * Game.TtPetalHeal) < 0.6f, "its 3 petals heal the hurt ally 15 (" + (ally.Hp - ally.MaxHp * 0.3f).ToString("0.#") + ")");

        Check(UntilStep(4, 1f), "then the Thousand Cranes");
        foreach (var e in new[] { ahead, far, behind }) e.Hp = e.MaxHp;
        int cranes = 0;
        for (int f = 0; f < 0.9f / dt; f++) { Step(dt, true, false); cranes = Math.Max(cranes, client.Game.Effects.Count(e => e.Kind == FxKind.TessenCrane)); }
        float all = took(ahead) + took(far) + took(behind);
        Check(cranes == TessenMotion.Flock, "ten cranes fly on the other screen (" + cranes + ")");
        Check(Math.Abs(all - unit * 7f) < 1f && took(far) > unit * 3f && took(behind) == 0f, "and come down on those ahead, near and far, for 7 each (" + took(ahead).ToString("0.#") + ", " + took(far).ToString("0.#") + ")");

        Check(UntilStep(5, 1f), "then the Great Crane");
        foreach (var e in new[] { ahead, far, behind }) e.Hp = e.MaxHp;
        far.Pos = from + new V2(250f, 0f);
        allyPos = from + new V2(160f, 60f);
        ally.TtTailT = 0f; ally.Hp = ally.MaxHp * 0.3f;
        Step(0.5f, true, false);
        shoot.Invoke(g, new object[] { Defs.SmallShot, from + new V2(0f, -115f), new V2(0f, 60f), 0f, 4f, 5f, -1, false, 0f });
        int enemyShots0 = g.Bullets.Values.Count(b => b.Kind == Defs.SmallShot);
        Step(0.25f, true, false);
        Check(enemyShots0 == 1 && !g.Bullets.Values.Any(b => b.Kind == Defs.SmallShot) && g.Bullets.Values.Any(b => b.Kind == Defs.HolyShot && b.Owner == 1), "the beat of its wings turns an enemy shot round");
        float hurt = ally.Hp;
        Step(0.45f, true, false);
        Check(Math.Abs(took(far) - unit * TessenMotion.GcMult) < 0.6f, "it goes through the enemy 250 px off, for 44 (" + took(far).ToString("0.#") + ")");
        Check(ally.TtTailT > 0f && ally.Hp >= hurt + Game.TtCraneHeal - 0.5f, "the ally it passes is healed and gets Tailwind (" + (ally.Hp - hurt).ToString("0.#") + ", " + ally.TtTailT.ToString("0.0") + " s)");
        Step(0.6f, false, false);
        Check(ally.Hp >= hurt + Game.TtCraneHeal + 8f * Game.TtPetalHeal - 1f, "and its 8 petals heal it 40 (" + (ally.Hp - hurt).ToString("0.#") + ")");
        Check(client.Game.Players[1].TtBreeze == me.TtBreeze && me.TtBreeze > 0, "Breeze reaches the other screen (" + client.Game.Players[1].TtBreeze + ")");

        Step(1.5f, false, false);
        Check(TessenMotion.StepOf(me.Combo) == 0 || me.ComboT <= 0f, "a pause starts the chain over");
        Step(dt * 2f, true, false);
        Check(TessenMotion.StepOf(me.Combo) == 1, "with the Great Unfurl");
        foreach (var e in new[] { ahead, far, behind }) e.Hp = e.MaxHp;
        ahead.Pos = from + new V2(90f, 0f);
        typeof(Game).GetMethod("ResetAttackChains", flags).Invoke(g, new object[] { me });
        Step(0.6f, false, false);
        Check(took(ahead) == 0f && TessenMotion.StepOf(me.Combo) == 0, "raising the parry takes back a fan that hasn't opened");

        // the Swallow Dance: one tap
        g.Enemies.Clear(); g.Bullets.Clear();
        allyPos = from + new V2(-60f, 60f);
        Action<float, bool> Free = (secs, alt) =>  // (you aren't held in place)
        {
            for (int f = 0; f < secs / dt; f++)
            {
                ally.Pos = allyPos; client.Game.Players[2].Pos = allyPos; queue.Clear(); ClearSquads(g);
                foreach (var x in s) { x.Poll(); ally.Pos = allyPos; x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = right, Fire = true, WeaponAction = alt && f == 0 } : new PlayerInput()); }
            }
        };
        me.Pos = from; me.TtBreezeF = 0f; me.TtBreeze = 0;
        var ring = new List<Enemy>();
        for (int i = 0; i < 6; i++)
            ring.Add(Dummy(EnemyType.Grunt, from + V2.FromAngle(i * MathX.Tau / 6f) * 130f));
        ally.Hp = ally.MaxHp * 0.3f;
        g.DevSetGod(1, false);
        float myHp = me.Hp, went = 0f;
        int cds = 0;
        Free(dt * 2f, true);
        Check(me.TtDanceN == TessenMotion.DanceFoes && me.TtDanceCd > Game.TtDanceCd - 0.2f, "Alt is the Swallow Dance: past four of them, and 6 s until the next (" + me.TtDanceN + ", " + me.TtDanceCd.ToString("0.0") + ")");
        Check(me.InvulnT > 0.5f, "nothing can hurt you in it");
        int combo = me.Combo;
        for (int f = 0; f < (TessenMotion.DanceShut(4) - 0.05f) / dt; f++)
        {
            Free(dt, false);
            went = Math.Max(went, me.Pos.DistanceTo(from));
            if (client.Game.Players[1].TtDanceN == 4) cds++;
        }
        int cut = ring.Count(e => took(e) >= unit * Game.TtDanceMult - 0.5f);
        Check(cut >= 4 && went > 100f, "you go past them, and each is cut (" + cut + " of 6, " + went.ToString("0") + " px)");
        Check(cds > 10 && client.Game.Players[1].TtDance[1].DistanceTo(me.TtDance[1]) < 1.5f, "the other screen has the way you went");
        Check(me.Pos.DistanceTo(from) < 12f, "you're back where you began (" + me.Pos.DistanceTo(from).ToString("0.#") + " px off)");
        Check(me.Combo == combo, "the chain waits");
        hurt = ally.Hp;
        var before = ring.Select(took).ToArray();
        Free(0.15f, false);
        Check(ring.Select((e, i) => took(e) - before[i]).All(x => x >= unit * Game.TtShutMult - 0.6f) && ring.Any(e => e.AirT > 0f), "the fans shut: all six are cut for 18 and thrown up (" + ring.Select((e, i) => took(e) - before[i]).Min().ToString("0.#") + ")");
        Free(0.7f, false);
        Check(ally.Hp >= hurt + Game.TtDancePetals * Game.TtPetalHeal - 1f, "8 petals heal the hurt ally 40 (" + (ally.Hp - hurt).ToString("0.#") + ")");
        Check(me.TtDanceN == 0 && me.Hp >= myHp, "and it's over, unhurt");
        Free(0.3f, true);
        Check(me.TtDanceN == 0, "Alt does nothing while it cools down");

        // a full Breeze: two more; one enemy alone: the same one again
        g.Enemies.Clear();
        Free(Game.TtDanceCd, false);
        me.Pos = from;
        var lone = Dummy(EnemyType.Brute, from + new V2(120f, 0f));
        me.TtBreezeF = Game.TtBreezeMax; me.TtBreeze = (byte)Game.TtBreezeMax;
        Free(dt * 3f, true);
        Check(me.TtDanceN == TessenMotion.DanceFoes + 2, "with a full Breeze it goes past two more, one enemy over and over (" + me.TtDanceN + ")");
        Check(me.TtBreeze < 20, "and uses the bar up (" + me.TtBreeze + ")");
        Free(TessenMotion.DanceDur(6) + 0.1f, false);
        g.Enemies.Clear();
        Free(Game.TtDanceCd, false);
        Free(dt * 3f, true);
        Check(me.TtDanceN == 0 && me.TtDanceCd <= 0f, "nobody near: no dance, and no cooldown");

        // Divine Wind
        var card = Upgrades.All.First(u => u.Name == "Divine Wind");
        Check(card.Weapons != null && card.Weapons.Contains(WeaponId.TwinTessen), "Divine Wind is the Twin Tessen's card");
        int most = Game.TtDanceFoesOf(me);
        card.Apply(me.Stats);
        Check(Game.TtDanceFoesOf(me) == most + 2 && me.Stats.TtHealMult > 1.4f, "Divine Wind: the dance goes past two more, and petals heal more");
    }
}
