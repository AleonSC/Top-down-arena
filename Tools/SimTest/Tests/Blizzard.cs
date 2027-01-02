using System;
using System.Linq;
using Arena;

// Blizzard (Blizzard.cs): the key casts it at once (no ghost); while the breath is drawn the lane goes with its caster, and nothing blows; then the
// front runs down it, from where the caster stood. What's in it is hurt and chilled, light enemies are carried down it, heavies only hurt, one beside
// it or behind its caster isn't touched; it melts away harmless. Mastered, Whiteout's reach, a guest's view of it, and no push through a wall's edge.
static partial class Program
{
    static void BlizzardTest(float dt)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var call = typeof(Game).GetMethod("CastBlizzard", flags);
        int port = nextPort++;
        var host = new Session { AutoStart = 2, StartWave = 3 };
        host.Host(port, "Gale", Role.Dps, 0, 0, Kit.Elementalist);
        var client = new Session();
        client.Join("127.0.0.1", port, "Guest", Role.Dps, 0, 0, Kit.Elementalist);
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        int cid = cg.MyId;
        var me = g.Players[1];
        g.DevSetGod(1, true); g.DevSetGod(cid, true);
        g.AimPicksOn = cg.AimPicksOn = true;

        V2 home = new V2(400f, 450f), away = new V2(300f, 800f);
        var hin = new PlayerInput { AimAt = home + new V2(300f, 0f) };
        var cin = new PlayerInput { AimAt = away + new V2(0f, 100f) };
        Action<int> frames = n =>
        {
            for (int f = 0; f < n; f++)
            {
                foreach (var e in g.Enemies.Values) { e.FireT = 99f; e.StunT = Math.Max(e.StunT, 0.1f); }
                me.Pos = home; if (cg.Players.ContainsKey(cid)) cg.Players[cid].Pos = away;
                host.Poll(); client.Poll();
                g.FixedStep(dt, hin); cg.FixedStep(dt, cin);
                Nap(1);
            }
        };
        Action<float> run = s => frames((int)Math.Round(s / dt));
        Func<EnemyType, V2, Enemy> make = (type, at) =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            e.SpawnT = 0f; e.Spawning = false; e.Hp = e.MaxHp = 100000f; e.Pos = e.Disp = at; e.Speed = 0f;
            return e;
        };
        Action clear = () =>
        {
            g.Enemies.Clear(); g.Zones.Clear(); g.Bullets.Clear();
            me.Slots[0].Id = AbilityId.Blizzard; me.Slots[0].Charges = 1; me.Slots[0].Timer = 0f;
            hin.Ability = false; frames(2);
        };
        Func<Zone> storm = () => g.Zones.Values.FirstOrDefault(z => z.Kind == ZoneKind.Blizzard);

        var def = Upgrades.Ability(AbilityId.Blizzard);
        Check(def.Cooldown == 14f && Game.AimSpecOf(AbilityId.Blizzard).Shape == Game.AimShape.None, "14 s, and no ghost: it goes down your aim");

        // --- The breath, the front ---
        clear();
        hin.AimAt = home + new V2(0f, -300f);
        hin.Ability = true; frames(1); hin.Ability = false;
        var m = storm();
        Check(m != null && me.Slots[0].Charges == 0 && Math.Abs(m.Radius - Game.BlizzardReach) < 0.5f, "the key casts it and spends the charge");
        hin.AimAt = home + new V2(300f, 0f);
        frames(3);
        var near = make(EnemyType.Grunt, home + new V2(150f, 0f));
        var far = make(EnemyType.Grunt, home + new V2(420f, 30f));
        var beside = make(EnemyType.Grunt, home + new V2(150f, 150f));
        var behind = make(EnemyType.Grunt, home + new V2(-60f, 0f));
        var heavy = make(EnemyType.Grunt, home + new V2(360f, -50f));
        heavy.Def = new EnemyDef { Name = "Heavy", Heavy = true, Radius = 30f, Speed = heavy.Def.Speed, Hp = heavy.Def.Hp };  // (one with no move of its own)
        V2 nearAt = near.Pos, heavyAt = heavy.Pos;
        run(Game.BlizzardGust - Game.BlizzardAge(m) - 0.05f);
        Check(Math.Abs(m.Aim) < 0.01f && m.Pos.DistanceTo(home) < 0.5f && near.Hp == near.MaxHp, "while the breath is drawn it turns with you, and nothing blows");
        run(0.2f);
        Check(near.Hp < near.MaxHp && far.Hp == far.MaxHp, "its front gets to the near one first");
        hin.AimAt = home + new V2(0f, 300f); run(Game.BlizzardRun);
        Check(far.Hp < far.MaxHp && Math.Abs(m.Aim) < 0.01f, "then to the far one, and it keeps blowing the way it was thrown");
        var seen = cg.Zones.Values.FirstOrDefault(z => z.Kind == ZoneKind.Blizzard);
        Check(seen != null && Math.Abs(seen.Aim - m.Aim) < 0.01f && seen.Pos.DistanceTo(m.Pos) < 0.5f && Math.Abs(seen.Radius - m.Radius) < 0.5f, "the other player sees the same lane");

        // --- The wind ---
        float h0 = near.Hp, x0 = near.Pos.X;
        run(0.5f);
        Check(Math.Abs(h0 - near.Hp - 25f * m.DmgMult * 0.5f) < 1.5f, "25 damage a second (" + ((h0 - near.Hp) * 2f).ToString("0.0") + ")");
        Check(Math.Abs(near.Pos.X - x0 - Game.BlizzardPush * 0.5f) < 2f && Math.Abs(near.Pos.Y - nearAt.Y) < 2f, "a light one is carried 45 px a second down it (" + ((near.Pos.X - x0) * 2f).ToString("0") + ", " + (near.Pos.Y - nearAt.Y).ToString("0.0") + " across)");
        run(1.2f);
        Check(near.FrozenT > 0f && far.FrozenT > 0f, "...and the third chill freezes it");
        x0 = near.Pos.X; run(0.5f);
        Check(Math.Abs(near.Pos.X - x0 - Game.BlizzardPushIced * 0.5f) < 2f, "a frozen one slides slower");
        Check(heavy.Hp < heavy.MaxHp && heavy.Pos.DistanceTo(heavyAt) < 8f, "a heavy is hurt and stays where it is (" + heavy.Pos.DistanceTo(heavyAt).ToString("0.0") + " px)");
        Check(beside.Hp == beside.MaxHp && behind.Hp == behind.MaxHp, "one beside it, or behind you, isn't touched");
        run(Game.BlizzardGust + Game.BlizzardBlow - Game.BlizzardAge(m) + 0.05f);
        h0 = near.Hp; x0 = near.Pos.X; run(0.4f);
        Check(storm() == m && near.Hp == h0 && Math.Abs(near.Pos.X - x0) < 1f, "4 s on the wind drops: the snow melts and does nothing");
        run(Game.BlizzardMelt);
        Check(storm() == null, "and it's gone");

        // --- Its shape ---
        var bz = new Zone { Kind = ZoneKind.Blizzard, Pos = V2.Zero, Radius = Game.BlizzardReach, Aim = 0f, Duration = 6f, T = 4f };
        Check(Game.InBlizzard(bz, new V2(490f, 0f), 0f) && !Game.InBlizzard(bz, new V2(510f, 0f), 0f) && Game.InBlizzard(bz, new V2(300f, 90f), 0f) && !Game.InBlizzard(bz, new V2(300f, 100f), 0f), "500 px long, 190 wide");
        Check(Game.InBlizzard(bz, new V2(10f, 20f), 0f) && !Game.InBlizzard(bz, new V2(10f, 40f), 0f), "and narrow at your hands");

        // --- At the arena's edge ---
        clear();
        V2 max = g.ArenaMax;
        home = new V2(max.X - 260f, 450f); hin.AimAt = home + new V2(200f, 0f); frames(2);
        var edge = make(EnemyType.Grunt, new V2(max.X - 40f, 450f));
        hin.Ability = true; frames(1); hin.Ability = false; run(4f);
        Check(edge.Hp < edge.MaxHp && edge.Pos.X <= max.X - edge.Radius + 0.5f, "nobody is blown out of the arena");
        home = new V2(400f, 450f); hin.AimAt = home + new V2(300f, 0f); frames(2);

        // --- Mastered, Whiteout ---
        clear();
        call.Invoke(g, new object[] { me, true });
        float all = Game.BlizzardGust + Game.BlizzardBlow + Game.BlizzardMelt;
        Check(Math.Abs(storm().Duration - all - 2f) < 0.01f, "mastered, it blows 2 s longer");
        clear();
        me.Stats.BlizzardRadiusMult = 1.4f; me.Stats.BlizzardBonusTime = 2f;
        call.Invoke(g, new object[] { me, false });
        m = storm();
        var wide = make(EnemyType.Grunt, home + new V2(640f, 118f));
        run(Game.BlizzardGust + Game.BlizzardRun + 0.2f);
        Check(Math.Abs(m.Duration - all - 2f) < 0.01f && Math.Abs(m.Radius - 700f) < 0.5f && wide.Hp < wide.MaxHp, "Whiteout: 700 px long, as much wider, 2 s longer");
        me.Stats.BlizzardRadiusMult = 1f; me.Stats.BlizzardBonusTime = 0f;
        host.Leave(""); client.Leave("");
    }
}
