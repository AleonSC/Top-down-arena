using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// Ice Armor (IceArmor.cs): what it soaks and for how long, chilling whoever strikes you up close (never a shooter), its ends
// (time, used up, down), the mastered burst, and the other screen seeing it.
static partial class Program
{
    static void IceArmorTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        Func<string, System.Reflection.MethodInfo> fn = n => typeof(Game).GetMethod(n, flags);
        var castIt = fn("CastIceArmor"); var spawn = fn("SpawnEnemyAt"); var damage = fn("Damage"); var enemyShot = fn("EnemyShot");
        var acting = typeof(Game).GetField("actingEnemy", flags);
        var def = Upgrades.Ability(AbilityId.IceArmor);
        Check(def.Name == "Ice Armor" && def.Cooldown == 12f && def.Role == Role.Tank && def.Kit == Kit.Elementalist && !def.Instant, "Ice Armor is the Tank Elementalist's, 12 s");

        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 9 }, port, false, "Tank", Role.Tank, 0, 0, Kit.Elementalist);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 0, Kit.Elementalist);
        WaitForLobby(host, client);
        host.StartMatch();
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        var ally = g.Players[client.MyId];
        g.DevSetGod(client.MyId, true);
        me.Slots[0].Id = AbilityId.IceArmor;  // (the lobby's 2nd choice)
        V2 mePos = new V2(500f, 450f);
        var mine = new HashSet<int>();
        Func<V2, Enemy> make = at =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, at, 0f, 0, false });
            e.Hp = e.MaxHp = 1e6f; e.SpawnT = 0f; e.FrozenT = 999f; mine.Add(e.Id); return e;
        };
        Action<float> step = secs =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                foreach (var id in g.Enemies.Keys.Where(k => !mine.Contains(k)).ToList()) g.Enemies.Remove(id);
                foreach (var id in g.Bullets.Values.Where(x => !mine.Contains(x.Shooter)).Select(x => x.Id).ToList()) g.Bullets.Remove(id);
                me.Pos = mePos; ally.Pos = new V2(200f, 200f);
                host.Poll(); client.Poll();
                g.FixedStep(dt, new PlayerInput { AimAt = new V2(900f, 450f) });
            }
        };
        Action reset = () =>
        {
            mine.Clear(); g.Enemies.Clear(); g.Bullets.Clear(); g.Effects.Clear();
            var sq = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
            while (sq.Count < 400) sq.Add(EnemyType.Grunt);
            me.Hp = me.MaxHp; me.Downed = false; me.InvulnT = me.IceT = me.IceHp = 0f; me.Pos = mePos; g.State = MatchState.Fighting;
        };
        Action<bool> cast = mastered => castIt.Invoke(g, new object[] { me, mastered, 1f });
        Action<float, Enemy> hit = (amount, by) =>  // (as in the enemy's own turn)
        {
            me.InvulnT = 0f; acting.SetValue(g, by); damage.Invoke(g, new object[] { me, amount, "test" }); acting.SetValue(g, null);
        };
        Func<FxKind, int> fx = k => g.Effects.Count(x => x.Kind == k);

        // What it soaks, and for how long.
        reset(); cast(false);
        Check(me.IceHp == 80f && me.IceMax == 80f && me.IceT == 6f, "80 damage for 6 s");
        step(0.3f);
        var seen = client.Game.Players[1];
        Check(seen.IceT > 0f && seen.IceHp == 80f && seen.IceMax == 80f, "the other screen sees it");
        float hp0 = me.Hp;
        hit(20f, null);
        Console.WriteLine("  ice: 20 damage -> ice 80 -> {0:0.0}, health {1:0.0} -> {2:0.0}", me.IceHp, hp0, me.Hp);
        Check(me.IceHp < 80f && me.IceHp > 0f && me.Hp == hp0, "the ice takes it before your health");
        step(5.9f);
        Check(me.IceT == 0f && me.IceHp == 0f && fx(FxKind.IceArmorBurst) == 1, "it ends after 6 s, once");
        Check(client.Game.Players[1].IceHp == 0f, "...on the other screen too");

        // Used up: what it can't take goes through, and it ends.
        reset(); cast(false);
        hp0 = me.Hp;
        hit(300f, null);
        Check(me.IceHp == 0f && me.Hp < hp0 || me.Downed, "a hit past what it has left goes through");
        reset(); cast(false); me.IceHp = 1f; hit(5f, null); step(0.1f);
        Check(me.IceT == 0f && fx(FxKind.IceArmorBurst) == 1, "used up, it ends early");

        // Who is chilled.
        reset(); cast(false);
        var close = make(mePos + new V2(50f, 0f));
        var far = make(mePos + new V2(400f, 0f));
        close.FrozenT = far.FrozenT = 0f;
        hit(5f, close);
        Check(close.FrostChill == 1 && close.Hp == close.MaxHp, "an enemy that hits you up close is chilled, not hurt");
        hit(5f, far);
        Check(far.FrostChill == 0, "one that hits you from afar isn't");
        reset(); cast(false);
        var gunner = make(mePos + new V2(90f, 0f));
        enemyShot.Invoke(g, new object[] { gunner, MathX.Pi, 420f, Defs.SmallShot, 0f });
        me.InvulnT = 0f;
        float ice0 = me.IceHp;
        step(0.4f);
        Check(me.IceHp < ice0 && gunner.FrostChill == 0 && fx(FxKind.IceArmorHit) >= 1, "a shot is soaked, its shooter isn't chilled, even near you");

        // For real: a Grunt that walks into you.
        reset(); cast(false);
        var biter = make(mePos + new V2(30f, 0f));
        biter.FrozenT = 0f; biter.TargetId = 1;
        bool chilled = false;
        for (int i = 0; i < 120 && !chilled; i++) { biter.Pos = mePos + new V2(8f, 0f); step(dt); chilled = biter.FrostChill > 0 || biter.FrozenT > 0f; }
        Check(chilled && me.Hp == me.MaxHp, "a Grunt that walks into you is chilled, you lose no health");

        // The end: only the mastered one hurts, near you, and not when you go down.
        Func<bool, bool, float[]> end = (mastered, down) =>
        {
            reset(); cast(mastered);
            var near = make(mePos + new V2(110f, 0f)); var away = make(mePos + new V2(260f, 0f));
            me.IceT = 0.01f; if (down) { me.Hp = 0f; me.Downed = true; }
            step(0.05f);
            me.Downed = false; me.Hp = me.MaxHp;
            return new[] { near.MaxHp - near.Hp, away.MaxHp - away.Hp, near.FrostChill, me.IceT };
        };
        var plain = end(false, false); var burst = end(true, false); var fell = end(true, true);
        Console.WriteLine("  ice: burst {0:0.0} near, {1:0.0} away", burst[0], burst[1]);
        Check(plain[0] == 0f && plain[2] == 0f, "its end hurts nobody at first");
        Check(burst[0] >= 30f && burst[1] == 0f, "mastered, the burst hurts who is within 150 px");
        Check(fell[0] == 0f && fell[3] == 0f, "going down ends it without a burst");
    }
}
