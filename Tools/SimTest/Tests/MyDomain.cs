using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// My Domain (MyDomain.cs): the Tank Arcanist's key 1 on the lobby's Ultimate row (the pick reaching the run), the circle round the caster,
// the client seeing it, enemies inside given no time (bosses 0.25), enemy shots inside stopped and not aging, hits on held enemies stored
// (and replicated) instead of landing, stored hits landing x1.25 when it ends or when the enemy is pushed out, frozen shots crumbling as it
// ends, nothing outside touched, mastered 8 s and x1.5.
static partial class Program
{
    static void MyDomainTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var cast = typeof(Game).GetMethod("CastAbility", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var masteredField = typeof(Game).GetField("castMastered", flags);
        var enemyTime = typeof(Game).GetMethod("DomainEnemyTime", flags);
        var hurt = typeof(Game).GetMethod("HurtEnemy", flags);
        var spawnBullet = typeof(Game).GetMethod("SpawnBullet", flags);
        var moveBullets = typeof(Game).GetMethod("MoveBullets", flags);

        // --- The lobby -----------------------------------------------------------------------------------------------------
        var def = Upgrades.Ability(AbilityId.MyDomain);
        Check(def.Name == "My Domain" && def.Cooldown == Game.MdCooldown && def.Choice == AbilityDef.Ult && def.UltKey == 1 && def.Kit == Kit.Arcanist && def.Role == Role.Tank && def.Capstone != null,
            "My Domain is the Tank Arcanist's ultimate on key 1");
        Check(Upgrades.Ultimate(Role.Tank, Kit.Arcanist) == AbilityId.GrandSigil && Upgrades.Ultimate(Role.Tank, Kit.Arcanist, 1) == AbilityId.MyDomain && Upgrades.ClampUlt(Role.Tank, Kit.Arcanist, 1) == 1,
            "Grand Sigil stays the default, My Domain is key 1");

        // --- Into a run -----------------------------------------------------------------------------------------------------
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 9, StartWave = 3 }, port, false, "Keeper", Role.Tank, 0, 0, Kit.Arcanist);
        var client = JoinAs(port, false, "Friend", Role.Dps, 0, 0, Kit.Arcanist);
        WaitForLobby(host, client);
        Action settle = () => { for (int i = 0; i < 40; i++) { host.Poll(); client.Poll(); Nap(1); } };
        host.RequestUlt(1);
        settle();
        Check(host.Lobby[1].Ult == 1 && client.Lobby[1].Ult == 1 && host.Lobby[1].UltId == AbilityId.MyDomain, "the pick reaches everyone");
        host.StartMatch();
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        var mate = g.Players[2];
        int U = Upgrades.UltSlot;
        Check(me.Slots[U].Id == AbilityId.MyDomain && client.Game.Players[1].Slots[U].Id == AbilityId.MyDomain, "in the match the host's ultimate is My Domain, on every game");
        g.DevSetGod(1, true); g.DevSetGod(2, true);

        V2 mid = new V2(600f, 450f);
        var keep = new HashSet<int>();
        Action<float> step = secs =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                foreach (var id in g.Enemies.Keys.ToList()) if (!keep.Contains(id)) g.Enemies.Remove(id);
                me.Pos = mid; mate.Pos = mid + new V2(0f, 900f);
                host.Poll(); client.Poll();
                g.FixedStep(dt, new PlayerInput { AimAt = mid + new V2(100f, 0f) });
            }
        };
        Func<Zone> domain = () => g.Zones.Values.FirstOrDefault(zz => zz.Kind == ZoneKind.MyDomain);
        Func<EnemyType, V2, Enemy> put = (t, at) =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { t, at, 0f, 0, false });
            e.SpawnT = 0f; e.Hp = e.MaxHp = 1000f; keep.Add(e.Id); return e;
        };
        Action reset = () =>
        {
            g.Enemies.Clear(); g.Bullets.Clear(); g.Effects.Clear(); keep.Clear();
            foreach (var id in g.Zones.Keys.ToList()) g.Zones.Remove(id);
            me.Pos = mid; me.Slots[U].Charges = 1; me.Slots[U].Timer = 0f;
            masteredField.SetValue(g, false);
            g.State = MatchState.Fighting;
        };

        // --- The cast -------------------------------------------------------------------------------------------------------
        reset();
        step(dt);
        cast.Invoke(g, new object[] { me, U, mid + new V2(400f, 0f) });
        var z = domain();
        Check(z != null && z.Pos.CloserThan(mid, 1f) && Math.Abs(z.Radius - Game.MdRadius) < 0.01f && Math.Abs(z.Duration - Game.MdTime) < 0.01f, "a 300 px circle round the caster, 6 s");
        step(Game.MdGrow + 0.1f);
        var cz = client.Game.Zones.Values.FirstOrDefault(q => q.Kind == ZoneKind.MyDomain);
        Check(cz != null && cz.Pos.CloserThan(z.Pos, 2f) && Math.Abs(Game.MdReach(cz) - z.Radius) < 1f, "the client sees the circle, opened");

        // --- Enemies and their shots ----------------------------------------------------------------------------------------
        var inside = put(EnemyType.Grunt, mid + new V2(150f, 0f));
        var outside = put(EnemyType.Grunt, mid + new V2(520f, 0f));
        var boss = put(FirstEnemy(d => d.IsBoss), mid + new V2(-120f, 0f));
        float tIn = (float)enemyTime.Invoke(g, new object[] { inside }), tOut = (float)enemyTime.Invoke(g, new object[] { outside }), tBoss = (float)enemyTime.Invoke(g, new object[] { boss });
        Check(tIn == 0f && tOut == 1f && tBoss == Game.MdBossTime, "enemies inside get no time, bosses 0.25, outside untouched");
        keep.Remove(boss.Id); g.Enemies.Remove(boss.Id);
        V2 inAt = inside.Pos, outAt = outside.Pos;
        step(1f);
        Console.WriteLine("  my domain: in 1 s the held grunt moved {0:0.0} px, the one outside {1:0.0}", inside.Pos.DistanceTo(inAt), outside.Pos.DistanceTo(outAt));
        Check(inside.Pos.DistanceTo(inAt) < 0.5f && outside.Pos.DistanceTo(outAt) > 5f, "a held enemy stands still while one outside walks");
        g.Bullets.Clear();
        V2 v = new V2(200f, 0f);
        var bIn = (Bullet)spawnBullet.Invoke(g, new object[] { (byte)10, mid + new V2(0f, -120f), v, 0f, 3f, 1f, 0, false, 0f });
        var bOut = (Bullet)spawnBullet.Invoke(g, new object[] { (byte)10, mid + new V2(0f, 600f), v, 0f, 3f, 1f, 0, false, 0f });
        V2 pIn = bIn.Pos, pOut = bOut.Pos;
        float lIn = bIn.Life;
        moveBullets.Invoke(g, new object[] { 0.1f });
        Check(bIn.Pos.DistanceTo(pIn) < 0.01f && Math.Abs(lIn - bIn.Life) < 0.0001f && Math.Abs(bOut.Pos.DistanceTo(pOut) - 20f) < 0.5f,
            "an enemy shot inside stops and doesn't age; one outside flies on");

        // --- Stored hits ---------------------------------------------------------------------------------------------------
        float hp0 = inside.Hp;
        hurt.Invoke(g, new object[] { inside, 40f, me.Id });
        hurt.Invoke(g, new object[] { inside, 40f, me.Id });
        float outHp = outside.Hp;
        hurt.Invoke(g, new object[] { outside, 40f, me.Id });
        Check(inside.Hp == hp0 && Math.Abs(inside.DomainStored - 80f) < 0.01f && outside.Hp < outHp, "hits on a held enemy are stored; outside they land");
        step(0.2f);
        var cIn = client.Game.Enemies.Values.FirstOrDefault(e => e.Id == inside.Id);
        Check(cIn != null && Math.Abs(cIn.DomainStored - 80f) < 1f, "the client sees the stored hits");
        Check(client.Game.Bullets.ContainsKey(bIn.Id), "the frozen shot is still there on the client");

        // --- The end ------------------------------------------------------------------------------------------------------
        step(z.T + 0.1f);
        Console.WriteLine("  my domain: as it ended the held grunt went {0:0} -> {1:0}", hp0, inside.Hp);
        Check(domain() == null && Math.Abs(hp0 - inside.Hp - 80f * Game.MdRelease) < 0.5f && inside.DomainStored == 0f, "as it ends the stored hits land x1.25");
        Check(!g.Bullets.ContainsKey(bIn.Id), "and the frozen shot crumbles");
        Check(g.Effects.Any(fx => fx.Kind == FxKind.DomainEnd) && g.Effects.Any(fx => fx.Kind == FxKind.DomainHit), "with its end and hit effects");
        step(0.2f);
        cIn = client.Game.Enemies.Values.FirstOrDefault(e => e.Id == inside.Id);
        Check(cIn != null && cIn.DomainStored == 0f && !client.Game.Bullets.ContainsKey(bIn.Id), "the client sees it end too");

        // --- Pushed out ----------------------------------------------------------------------------------------------------
        reset();
        step(dt);
        cast.Invoke(g, new object[] { me, U, mid });
        step(Game.MdGrow + 0.1f);
        var pushed = put(EnemyType.Grunt, mid + new V2(100f, 0f));
        float hp1 = pushed.Hp;
        hurt.Invoke(g, new object[] { pushed, 20f, me.Id });
        pushed.Pos = mid + new V2(500f, 0f);
        step(dt * 2f);
        Check(Math.Abs(hp1 - pushed.Hp - 20f * Game.MdRelease) < 0.5f && domain() != null, "an enemy pushed out takes its stored hits at once");

        // --- Mastered ------------------------------------------------------------------------------------------------------
        reset();
        step(dt);
        masteredField.SetValue(g, true);
        me.MasteryXp[AbilityId.MyDomain] = 99999f;
        cast.Invoke(g, new object[] { me, U, mid });
        z = domain();
        Check(z != null && Math.Abs(z.Duration - Game.MdTimeMastered) < 0.01f, "mastered it lasts 8 s");
        step(Game.MdGrow + 0.1f);
        var m = put(EnemyType.Grunt, mid + new V2(80f, 0f));
        float hp2 = m.Hp;
        hurt.Invoke(g, new object[] { m, 20f, me.Id });
        step(z.T + 0.1f);
        Check(Math.Abs(hp2 - m.Hp - 20f * Game.MdReleaseMastered) < 0.5f, "and stored hits land x1.5");

    }
}
