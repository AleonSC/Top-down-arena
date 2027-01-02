using System;
using System.Linq;
using Arena;

// The Fireball, Waterball and Earthball as charge weapons (Core/BallCharge.cs), and their Lob (Core/BallLob.cs).
static partial class Program
{
    /// A tap throws a small ball, a full charge a big one (and a teammate's game draws it the same size); clicking fast
    /// spams taps BallRecover apart; a full Fireball bursts where it ends; Alt held reaches out
    /// from 90 to 380 px and, let go, lobs a ball to the cursor (a client sees it fly, and lobs its own) that bursts there: burning
    /// (fire), shoving and soaking (water), stunning (earth); nothing under its path is hit, you don't shoot while aiming; the cooldown holds.
    static void BallChargeTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var volley = typeof(Game).GetMethod("FireVolley", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var dash = typeof(Game).GetMethod("HostWeaponDash", flags);
        foreach (var id in new[] { WeaponId.Fireball, WeaponId.Waterball, WeaponId.Earthball })
            Check(Defs.WeaponOf(id).Charge && Defs.WeaponOf(id).BotAlt != null && Defs.WeaponOf(id).Desc.Contains("Alternative Fire"), id + " charges, has an Alt and a bot rule for it");

        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2 }, port, false, "Solo", Role.Dps, 0, 0, Kit.Elementalist);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 0, Kit.Soldier);
        var g = host.Game;
        WaitForGame(host, client, dt);
        g.Bot = client.Game.Bot = false;
        Run(new[] { host, client }, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        g.DevSetGod(1, true);
        foreach (var q in g.Players.Values) q.DevGod = true;
        Check(me.Weapon.Id == WeaponId.Fireball, "picking 0 plays the Fireball");
        V2 from = new V2(500f, 450f);
        Func<EnemyType, V2, Enemy> dummy = (type, at) => { var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false }); e.Hp = e.MaxHp = 1e5f; e.SpawnT = 0f; e.Speed = 0f; e.FireT = 99f; return e; };
        Action<float, Func<int, PlayerInput>> run = (secs, input) =>
        {
            for (int f = 0; f < secs * 60; f++)
            {
                me.Pos = from;
                foreach (var e in g.Enemies.Values) e.FireT = 99f;
                host.Poll(); g.FixedStep(dt, input(f));
                client.Poll(); client.Game.FixedStep(dt, new PlayerInput());
            }
        };
        Func<int, PlayerInput> idle = f => new PlayerInput { AimAt = from + new V2(600f, 0f) };

        // A tap and a full charge (the host fires them as the shooter's release says).
        g.Enemies.Clear(); g.Bullets.Clear();
        me.BowShotDraw = Game.BowMinDraw;
        volley.Invoke(g, new object[] { me, 0f, 0 });
        var tap = g.Bullets.Values.First(b => b.Owner == 1);
        me.BowShotDraw = 5f;
        volley.Invoke(g, new object[] { me, 0f, 0 });
        var full = g.Bullets.Values.First(b => b.Owner == 1 && b != tap);
        Console.WriteLine("  tap: radius {0:0.0}, {1:0} dmg, {2:0} px/s; full: radius {3:0.0}, {4:0} dmg, {5:0} px/s, burn {6:0.0} vs {7:0.0}/s",
            tap.Radius, tap.Dmg, tap.Vel.Length, full.Radius, full.Dmg, full.Vel.Length, full.Ignite, tap.Ignite);
        Check(tap.Charge == 0f && full.Charge == 1f && full.Radius > tap.Radius * 3f, "a full ball is over three times the size of a tap");
        Check(Math.Abs(full.Dmg / tap.Dmg - Game.BallFullDmg) < 0.01f && full.Vel.Length < tap.Vel.Length && full.Ignite > tap.Ignite * 3f,
            "and hits 7.5 times as hard, flies slower and burns hotter");
        run(0.1f, idle);
        Bullet ct, cf;
        client.Game.Bullets.TryGetValue(tap.Id, out ct);
        client.Game.Bullets.TryGetValue(full.Id, out cf);
        Check(ct != null && cf != null && Math.Abs(ct.Radius - tap.Radius) < 0.1f && Math.Abs(cf.Radius - full.Radius) < 0.1f && cf.Charge > 0.99f,
            "a teammate's game draws each ball its own size (" + (cf == null ? -1f : cf.Radius) + ")");

        // Rolling through five who overlap, a full Waterball hits each of them once.
        g.Enemies.Clear(); g.Bullets.Clear();
        var five = new[] { new V2(0f, 0f), new V2(38f, 24f), new V2(36f, -26f), new V2(-8f, 44f), new V2(-6f, -46f) }.Select(at => dummy(EnemyType.Brute, from + new V2(200f, 0f) + at)).ToArray();
        var bare = me.Weapon;
        me.Weapon = Defs.WeaponOf(WeaponId.Waterball);  // (no burn or burst among them)
        me.BowShotDraw = 5f;
        volley.Invoke(g, new object[] { me, 0f, 0 });
        float ballDmg = g.Bullets.Values.First(b => b.Owner == 1).Dmg;
        run(0.9f, f => { for (int i = 0; i < five.Length; i++) five[i].DazeT = 1f; return idle(f); });
        me.Weapon = bare;
        Console.WriteLine("  through five at once: {0} (a hit is {1:0})", string.Join(" ", five.Select(e => (e.MaxHp - e.Hp).ToString("0")).ToArray()), ballDmg);
        Check(five.All(e => e.MaxHp - e.Hp > ballDmg * 0.5f && e.MaxHp - e.Hp < ballDmg * 1.6f), "a full ball through five who overlap hits each of them once");
        g.Enemies.Clear(); g.Bullets.Clear();

        // Clicking fast spams taps, BallRecover apart; holding past full and letting go throws one full ball.
        g.Bullets.Clear();
        int before = 0, shots = 0;
        var seen = new System.Collections.Generic.HashSet<int>();
        run(1.2f, f =>
        {
            foreach (var b in g.Bullets.Values) if (b.Owner == 1 && seen.Add(b.Id)) { shots++; if (b.Charge > 0f) before++; }
            return new PlayerInput { AimAt = from + new V2(600f, 0f), Fire = f % 6 < 3 };  // 10 clicks a second
        });
        Console.WriteLine("  10 clicks a second for 1.2 s: {0} balls ({1} charged)", shots, before);
        Check(shots >= 5 && shots <= 7 && before == 0, "clicking fast throws a tap every 0.2 s, no faster, all small");
        g.Bullets.Clear(); seen.Clear();
        run(0.3f, idle);
        run(1.6f, f => new PlayerInput { AimAt = from + new V2(600f, 0f), Fire = true });
        Check(me.DrawT > 1.4f && g.Bullets.Values.All(b => b.Owner != 1), "holding grows the ball in your hand, nothing thrown yet");
        run(0.1f, idle);
        var held = g.Bullets.Values.Where(b => b.Owner == 1).ToList();
        Check(held.Count == 1 && held[0].Charge > 0.99f, "letting go throws one full ball");

        // A full Fireball bursts where it burns out: an enemy beside the end of its path is hit and burning.
        g.Enemies.Clear(); g.Bullets.Clear();
        me.BowShotDraw = 5f;
        volley.Invoke(g, new object[] { me, 0f, 0 });
        var fb = g.Bullets.Values.First(b => b.Owner == 1);
        V2 end = fb.Pos + fb.Vel * fb.Life;
        var nearEnd = dummy(EnemyType.Grunt, end + new V2(0f, 65f));
        run(fb.Life + 0.2f, f => { nearEnd.Pos = end + new V2(0f, 65f); return idle(f); });
        Console.WriteLine("  burst at the end: {0:0} dmg, burning {1}", nearEnd.MaxHp - nearEnd.Hp, nearEnd.BurnT > 0f);
        Check(nearEnd.Hp < nearEnd.MaxHp && nearEnd.BurnT > 0f, "a full Fireball bursts where it ends, hurting and burning what's beside it");
        Check(g.Effects.Any(e => e.Kind == FxKind.BallBurst) || client.Game.Effects.Any(e => e.Kind == FxKind.BallBurst), "the burst is shown");

        // The Lob: held, the spot runs out toward the cursor; let go, the ball flies over what's between and bursts on it.
        Check(Game.BallLobReach(0f) == Game.BallLobMin && Game.BallLobReach(Game.BallLobDraw) == Game.BallLobMax && Game.BallLobReach(0.2f) > 200f, "the reach grows from 90 to 380 px while Alt is held");
        run(0.3f, idle);
        g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Effects.Clear(); client.Game.Effects.Clear();
        V2 spot = from + new V2(300f, 0f);
        var under = dummy(EnemyType.Grunt, from + new V2(150f, 0f));
        var hit = dummy(EnemyType.Grunt, spot + new V2(30f, 0f));
        var far = dummy(EnemyType.Grunt, spot + new V2(0f, 130f));
        Action pin = () => { under.Pos = from + new V2(150f, 0f); hit.Pos = spot + new V2(30f, 0f); far.Pos = spot + new V2(0f, 130f); };
        Func<bool, PlayerInput> lob = alt => new PlayerInput { AimAt = spot, WeaponAction = alt, Fire = alt };
        run(0.1f, f => { pin(); return lob(true); });
        float early = g.BallLobSpot.DistanceTo(from);
        run(0.7f, f => { pin(); return lob(true); });
        Console.WriteLine("  aiming: {0:0} px out after 0.1 s, {1:0} after 0.8 s (cursor at 300)", early, g.BallLobSpot.DistanceTo(from));
        Check(early > 90f && early < 290f && g.BallLobSpot.CloserThan(spot, 1f), "the spot runs out to the cursor and stays on it");
        Check(g.Bullets.Values.All(b => b.Owner != 1) && me.DrawT == 0f, "you don't shoot or charge while aiming");
        run(0.1f, f => { pin(); return lob(false); });
        var z = g.Zones.Values.FirstOrDefault(q => q.Kind == ZoneKind.BallLob);
        Zone cz = null;
        if (z != null) client.Game.Zones.TryGetValue(z.Id, out cz);
        Check(z != null && z.Pos.CloserThan(spot, 1f) && hit.Hp == hit.MaxHp, "letting go lobs the ball there; it's still in the air");
        Check(cz != null && cz.Kind == ZoneKind.BallLob && cz.Side == Defs.FireballShot && cz.Origin.CloserThan(from, 1f) && cz.Pos.CloserThan(spot, 1f), "a teammate's game sees it fly from you to the spot");
        run(Game.BallLobFlight, f => { pin(); return lob(false); });
        Console.WriteLine("  fire: {0:0} dmg, burning {1}; under its path {2:0}, 130 px off {3:0}", hit.MaxHp - hit.Hp, hit.BurnT > 0f, under.MaxHp - under.Hp, far.MaxHp - far.Hp);
        Check(hit.MaxHp - hit.Hp >= Game.FireLobDmg - 0.5f && hit.BurnT > 0f, "it bursts where it lands, hurting and burning what's there");
        Check(under.Hp == under.MaxHp && far.Hp == far.MaxHp, "what it flew over, and what's outside the burst, isn't hit");
        Check(g.Zones.Values.All(q => q.Kind != ZoneKind.BallLob) && client.Game.Effects.Any(e => e.Kind == FxKind.BallLobBurst), "the burst is shown to everyone");
        dash.Invoke(g, new object[] { 1, (int)WeaponAlt.BallLob, spot });
        Check(g.Zones.Values.All(q => q.Kind != ZoneKind.BallLob), "the Lob is on cooldown");
        me.BallLobReadyAt = 0f;
        dash.Invoke(g, new object[] { 1, (int)WeaponAlt.BallLob, from + new V2(0f, -2000f) });
        z = g.Zones.Values.FirstOrDefault(q => q.Kind == ZoneKind.BallLob);
        Check(z != null && z.Pos.DistanceTo(from) <= Game.BallLobMax + 1f, "it never goes past 380 px, whatever a client asks for");

        // The Waterball's shoves and soaks; the Earthball's stuns, a heavy for half as long.
        var heavyType = HeavyFoe(moving: true);
        foreach (var id in new[] { WeaponId.Waterball, WeaponId.Earthball })
        {
            me.Weapon = Defs.WeaponOf(id);
            me.BallLobReadyAt = 0f;
            g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear();
            V2 at = spot + new V2(30f, 0f);
            var e = dummy(EnemyType.Grunt, at);
            var big = dummy(heavyType, spot + new V2(-30f, 0f));
            dash.Invoke(g, new object[] { 1, (int)WeaponAlt.BallLob, spot });
            float stun = 0f, bigStun = 0f, moved = 0f;
            run(Game.BallLobFlight + 0.4f, f =>
            {
                stun = Math.Max(stun, e.StunT); bigStun = Math.Max(bigStun, big.StunT);
                if (e.Hp == e.MaxHp) e.Pos = at;
                big.Pos = spot + new V2(-30f, 0f);
                moved = e.Pos.DistanceTo(at);
                return idle(f);
            });
            Console.WriteLine("  {0}: {1:0} dmg, moved {2:0} px, stun {3:0.00} s ({4} {5:0.00}), wet {6:0.0} s", id, e.MaxHp - e.Hp, moved, stun, heavyType, bigStun, e.WetT);
            if (id == WeaponId.Waterball)
                Check(moved > 40f && e.WetT > 2f && e.BurnT <= 0f, "the Waterball's shoves enemies out and soaks them");
            else
                Check(stun > 0.5f && bigStun > 0.2f && bigStun < 0.4f && e.Hp < e.MaxHp, "the Earthball's stuns, a heavy for half as long");
        }

        // A client's own Lob reaches the host.
        var pal = g.Players[2];
        var cp = client.Game.Players[2];
        pal.Weapon = cp.Weapon = Defs.WeaponOf(WeaponId.Earthball);
        g.Enemies.Clear(); g.Zones.Clear();
        bool flew = false;
        for (int f = 0; f < 60; f++)
        {
            pal.Weapon = cp.Weapon = Defs.WeaponOf(WeaponId.Earthball);
            host.Poll(); g.FixedStep(dt, idle(f));
            client.Poll(); client.Game.FixedStep(dt, new PlayerInput { AimAt = cp.Pos + new V2(200f, 0f), WeaponAction = f < 30 });
            flew |= g.Zones.Values.Any(q => q.Kind == ZoneKind.BallLob && q.Owner == 2 && q.Side == Defs.EarthballShot);
        }
        Check(flew, "a client's Lob is thrown on the host");

        client.Leave("");
        host.Leave("");
    }
}
