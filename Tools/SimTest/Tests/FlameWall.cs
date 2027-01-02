using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Flame Wall (FlameWall.cs): one press and the floor tears open ahead of you, 0.46 s on a wall of fire stands along it. Until it tears it goes with you and your
// aim. It burns up every enemy shot that comes in, not ones fired from inside it; an enemy that touches it is hit once and burns; it goes out from its ends in.
// Inferno, mastered, and none of it past the arena's edge. Burning ground (BurningGround.cs) is apart from it: shots fly over that.
static partial class Program
{
    static void FlameWallTest(float dt)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var shoot = typeof(Game).GetMethod("SpawnBullet", flags);
        var cast = typeof(Game).GetMethod("CastFlameWall", flags);
        int port = nextPort++;
        var host = new Session { AutoStart = 2, StartWave = 3 };
        host.Host(port, "Wall", Role.Tank, 0, 0, Kit.Elementalist);
        var client = new Session();
        client.Join("127.0.0.1", port, "Guest", Role.Dps, 0, 0, Kit.Elementalist);
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        int cid = cg.MyId;
        var me = g.Players[1];
        g.DevSetGod(1, true); g.DevSetGod(cid, true);
        g.AimPicksOn = true;
        g.Layout = LayoutId.Open; g.Props.Clear();

        V2 home = new V2(500f, 450f), away = new V2(300f, 800f);
        var keep = new List<Enemy>();
        var hin = new PlayerInput { AimAt = home + new V2(300f, 0f) };
        Action tick = () =>
        {
            foreach (var id in g.Enemies.Keys.ToList()) if (!keep.Contains(g.Enemies[id])) g.Enemies.Remove(id);
            foreach (var e in keep) e.FireT = 99f;
            me.Pos = home; if (cg.Players.ContainsKey(cid)) cg.Players[cid].Pos = away;
            host.Poll(); client.Poll();
            g.FixedStep(dt, hin); cg.FixedStep(dt, new PlayerInput { AimAt = away });
            Nap(1);
        };
        Action<float, Action> run = (s, each) => { for (int f = (int)Math.Round(s / dt); f > 0; f--) { if (each != null) each(); tick(); } };
        Func<V2, Enemy> body = at =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, at, 0f, 0, false });
            e.SpawnT = 0f; e.Spawning = false; e.Hp = e.MaxHp = 1e5f; e.Pos = e.Disp = at; e.Speed = 0f; keep.Add(e);
            return e;
        };
        Func<byte, V2, V2, int, Bullet> fire = (def, from, vel, owner) => (Bullet)shoot.Invoke(g, new object[] { def, from, vel, 0f, 5f, 8f, owner, false, 0f });
        Func<Game, Zone> wall = x => x.Zones.Values.FirstOrDefault(z => z.Kind == ZoneKind.FlameWall);
        Action clear = () => { keep.Clear(); g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); run(0.1f, null); };
        Func<bool, Zone> raise = mastered => { clear(); me.Aim = 0f; cast.Invoke(g, new object[] { me, mastered }); return wall(g); };
        float un;

        // --- The cast: no ghost, and it goes with you until it tears ---
        Check(Game.AimSpecOf(AbilityId.FlameWall).Shape == Game.AimShape.None, "it has no ghost: it stands in front of you");
        clear();
        me.Slots[0].Id = AbilityId.FlameWall; me.Slots[0].Charges = 1; me.Slots[0].Timer = 0f;
        hin.Ability = true; tick(); hin.Ability = false;
        var w = wall(g);
        Check(w != null && me.Slots[0].Charges == 0, "one press casts it");
        V2 was = home;
        home += new V2(20f, 0f); hin.AimAt = home + new V2(0f, 300f);
        run(0.08f, null);
        Check(w.Pos.DistanceTo(home) < 1f && Math.Abs(w.Aim - MathX.Pi / 2f) < 0.05f, "where it will stand goes with you and your aim");
        run(0.15f, null);
        V2 stood = Game.FlameAt(w, 0.5f);
        home = was; hin.AimAt = home + new V2(300f, 0f);
        run(0.1f, null);
        Check(Game.FlameAt(w, 0.5f).DistanceTo(stood) < 0.01f && Math.Abs(stood.DistanceTo(w.Pos) - Game.FlameOff) < 0.5f, "...until the floor tears; then it stays, 150 px ahead");
        run(0.5f, null);
        var theirs = wall(cg);
        Check(theirs != null && Game.FlameAt(theirs, 0f).DistanceTo(Game.FlameAt(w, 0f)) < 2f && Math.Abs(Game.FlameAge(theirs) - Game.FlameAge(w)) < 0.4f, "the guest sees the same wall");

        // --- Shots ---
        w = raise(false);
        run(0.3f, null);
        V2 mid = Game.FlameAt(w, 0.5f);
        var early = fire(Defs.BigShot, mid + new V2(40f, 0f), new V2(-900f, 0f), 0);
        run(0.1f, null);
        Check(g.Bullets.ContainsKey(early.Id) && early.Pos.X < mid.X - 20f, "nothing stands till it has risen: a shot flies over the tear");
        run(0.5f, null);
        g.Bullets.Clear();
        var shots = new[] { 0.5f, 0.06f, 0.94f, 0.3f }.Select((u, i) => fire(i == 3 ? Defs.StunShot : Defs.BigShot, Game.FlameAt(w, u) + Game.FlameAway(w, u) * 90f, Game.FlameAway(w, u) * -260f, 0)).ToList();
        shots.Add(fire(Defs.BigShot, Game.FlameAt(w, 0.7f) - Game.FlameAway(w, 0.7f) * 70f, Game.FlameAway(w, 0.7f) * 260f, 0));  // (from your side too)
        var fast = fire(Defs.BigShot, Game.FlameAt(w, 0.4f) + Game.FlameAway(w, 0.4f) * 150f, Game.FlameAway(w, 0.4f) * -1100f, 0);
        bool flared = false, slipped = false;
        run(0.6f, () =>
        {
            flared |= cg.Effects.Exists(e => e.Kind == FxKind.FlameWallHit && e.Pos2.Y == 0f);
            slipped |= g.Bullets.ContainsKey(fast.Id) && Game.FlameGap(w, fast.Pos, out un) < -30f;
        });
        Check(shots.All(b => !g.Bullets.ContainsKey(b.Id)) && !slipped && flared, "every enemy shot that comes in burns up, end to end and both sides, aimed ones too, and the guest sees it flare");
        var ours = fire(Defs.DpsShot, mid - new V2(60f, 0f), new V2(300f, 0f), 1);
        float past = -99f;
        run(0.4f, () => { if (g.Bullets.ContainsKey(ours.Id)) past = Math.Max(past, Game.FlameGap(w, ours.Pos, out un)); });
        Check(past > 20f, "the team shoots through it");
        var wide = fire(Defs.BigShot, Game.FlameAt(w, 1f) + (Game.FlameAt(w, 1f) - Game.FlameAt(w, 0.9f)).Normalized() * 30f + new V2(60f, 0f), new V2(-260f, 0f), 0);
        run(0.4f, null);
        Check(g.Bullets.ContainsKey(wide.Id), "a shot past its end flies by");
        g.Bullets.Clear();
        var inside = Enumerable.Range(0, 8).Select(i => fire(Defs.BigShot, mid, V2.FromAngle(i * MathX.Tau / 8f) * 200f, 0)).ToList();
        run(0.3f, null);
        Check(inside.Count(b => g.Bullets.ContainsKey(b.Id)) >= 6, "shots fired from inside it get out");

        // --- Enemies ---
        w = raise(false);
        run(0.3f, null);
        var foe = body(Game.FlameAt(w, 0.5f) + new V2(120f, 0f));
        run(0.5f, null);
        Check(foe.Hp == foe.MaxHp && foe.BurnT <= 0f, "one standing off it is left alone");
        float hp = foe.Hp, hit = 0f;
        for (float x = 60f; x > -60f; x -= 4f) { foe.Pos = Game.FlameAt(w, 0.5f) + new V2(x, 0f); float h = foe.Hp; tick(); hit = Math.Max(hit, h - foe.Hp); }
        Console.WriteLine("  flame wall: crossing hit for {0:0.0}, burning {1:0.0} a second for {2:0.00} s more", hit, foe.BurnDps, foe.BurnT);
        Check(hit > Game.FlameHit * 0.9f && hit < Game.FlameHit * 1.6f && foe.Pos.X < Game.FlameAt(w, 0.5f).X - 40f, "an enemy walks through it, and is hit as it touches it");
        Check(foe.BurnT > 2f && Math.Abs(foe.BurnDps - Game.FlameWallBurn) < 0.1f && foe.BurnBy == me.Id && foe.SlowT <= 0f, "...and burns for 3 s; it isn't slowed");
        foe.BurnT = 0f; foe.Pos = Game.FlameAt(w, 0.5f) + new V2(200f, 0f); run(1.6f, null);
        int hits = 0;
        run(1.8f, () => { foe.Pos = Game.FlameAt(w, 0.25f); if (foe.Hp < hp - 30f) hits++; hp = foe.Hp; });
        hits--;  // (the first look back at it counts what came before)
        Check(hits == 2, "one that stays in it is hit again 1.5 s on (" + hits + " hits in 1.8 s)");

        // --- Its end: from its ends in ---
        run(Game.FlameEnd(w) + 0.25f - Game.FlameAge(w), () => foe.Pos = new V2(1400f, 800f));
        Func<float, bool> stops = u => { var b = fire(Defs.BigShot, Game.FlameAt(w, u) + Game.FlameAway(w, u) * 30f, Game.FlameAway(w, u) * -500f, 0); run(0.08f, null); bool gone = !g.Bullets.ContainsKey(b.Id); g.Bullets.Clear(); return gone; };
        Check(stops(0.5f) && !stops(0.03f) && !stops(0.97f), "5 s on it goes out from its ends: the middle still stands a moment");
        run(0.35f, null);
        Check(!stops(0.5f), "...then stops nothing more");
        run(Game.FlameOut, null);
        Check(wall(g) == null, "...and is gone");

        // --- Inferno, mastered ---
        float plain = raise(false).Duration;
        var card = Upgrades.All.First(c => c.Name == "Inferno");
        card.Apply(me.Stats);
        w = raise(false);
        Check(Math.Abs(w.Duration - plain - 2f) < 0.01f, "Inferno: 2 s longer");
        run(0.8f, null);
        foe = body(Game.FlameAt(w, 0.5f)); hp = foe.Hp;
        run(0.05f, null);
        Check(hp - foe.Hp > Game.FlameHit * 1.4f && Math.Abs(foe.BurnDps - Game.FlameWallBurn * 1.5f) < 0.1f, "...and burns 50% hotter");
        w = raise(true);
        run(0.8f, null);
        foe = body(Game.FlameAt(w, 0.5f));
        var near = body(w.Pos + new V2(60f, 0f));
        run(0.1f, null);
        Check(foe.SlowT > 2.5f && Math.Abs(foe.SlowMult - 0.6f) < 0.01f, "mastered: who it sets on fire is slowed 40%");
        Check(near.SlowT <= 0f && near.Hp == near.MaxHp, "...and nobody else, not even one beside you");
        clear();
        typeof(Game).GetMethod("CastBloodWall", flags).Invoke(g, new object[] { me, true });
        near = body(home - new V2(70f, 0f));
        run(1f, null);
        Check(near.SlowT <= 0f, "a mastered Blood Wall slows nobody it hasn't caught either");

        // --- Not past the arena's edge ---
        clear();
        home = new V2(500f, g.ArenaMin.Y + 60f); hin.AimAt = home + new V2(300f, 0f);
        w = raise(false);
        run(0.8f, null);
        int open = Enumerable.Range(0, 30).Count(i => g.FlameOpenAt(w, (i + 0.5f) / 30f));
        bool same = Enumerable.Range(0, 30).All(i => g.FlameOpenAt(w, (i + 0.5f) / 30f) == g.BlizzardOpen(Game.FlameAt(w, (i + 0.5f) / 30f)));
        Check(open > 12 && open < 28 && same && !g.FlameOpenAt(w, 0.02f) && g.FlameOpenAt(w, 0.98f), "the part of it past the arena's edge doesn't stand (" + open + " of 30 parts do)");

        // --- Burning ground is not a wall ---
        clear();
        home = new V2(500f, 450f);
        V2 lit = new V2(900f, 450f);
        g.AddZone(ZoneKind.BurningGround, me, lit, 90f, 5f);
        foe = body(lit);
        var over = fire(Defs.BigShot, lit + new V2(130f, 20f), new V2(-400f, 0f), 0);
        run(0.55f, null);
        Check(g.Bullets.ContainsKey(over.Id) && over.Pos.X < lit.X - 60f && foe.Hp < foe.MaxHp && foe.BurnT > 0f, "burning ground burns what stands in it, and shots fly over it");
        host.Leave(""); client.Leave("");
    }
}
