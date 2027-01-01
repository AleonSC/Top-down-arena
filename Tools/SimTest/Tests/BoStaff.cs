using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Tank Ninja's Bo Staff (BoStaff.cs, BoStaffMotion.cs; Docs/BoStaffRework.md).
static partial class Program
{
    /// River's and Mountain's four steps land their damage and go round; there's no timer (a wait keeps the place); Alt switches stance with the
    /// Pole Kick or the Floodgate, each on its own cooldown (a plain switch in between), and both chains keep their place; what each throws up,
    /// stuns, pulls, carries along, bats back or stops; where the Floodgate takes you; what a switch or the parry cuts off never lands; the other
    /// screen sees and hears it, and a joined player's switch reaches the host; Iron Bo and the extra projectile.
    static void BoStaffTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var shoot = typeof(Game).GetMethod("SpawnBullet", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Staff", Role.Tank, 1, 0, Kit.Ninja);
        var client = JoinAs(port, false, "Friend", Role.Tank, 1, 0, Kit.Ninja);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Check(me.Weapon.Id == WeaponId.BoStaff && g.Players[2].Weapon.Id == WeaponId.BoStaff, "the Tank Ninja's second key is the Bo Staff (" + me.Weapon.Id + ")");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        V2 from = new V2(500f, 450f);
        var dummies = new HashSet<int>();  // the test's own enemies; anything else the wave brings in is cleared each step
        Func<V2, EnemyType, Enemy> Dummy = (at, type) =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            dummies.Add(d.Id);
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        var heard = new HashSet<Sfx>();  // what the other screen played
        bool stay = true;
        Action<float, bool, bool> Step = (secs, fire, alt) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                if (stay)
                    me.Pos = from;
                queue.Clear();
                foreach (var id in g.Enemies.Keys.Where(id => !dummies.Contains(id)).ToList()) g.Enemies.Remove(id);
                foreach (var e in g.Enemies.Values) e.FireT = 99f;
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = me.Pos + new V2(400f, 0f), Fire = fire && f < 2, WeaponAction = alt && f < 3 } : new PlayerInput()); }
                foreach (var c in client.Game.Sounds) heard.Add(c.Sfx);
            }
        };
        Action Clear = () => { queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear(); dummies.Clear(); };
        Action Fire = () => { me.FireCd = 0f; Step(dt * 2f, true, false); };
        float mult = me.Stats.DmgMult;

        // both chains: each step's damage on someone 90 px ahead (a big one, who isn't shoved off), then round again
        foreach (int stance in new[] { 0, 1 })
        {
            Clear();
            me.BoStance = (byte)stance; me.BoRiver = me.BoMountain = 0;
            var steps = stance == 0 ? BoMotion.River : BoMotion.Mountain;
            var want = stance == 0 ? new[] { 26f, 22f, 36f, 52f } : new[] { 22f, 30f, 52f, 70f };
            var d = Dummy(from + new V2(90f, 0f), EnemyType.Brute);
            var behind = Dummy(from + new V2(-90f, 0f), EnemyType.Brute);
            var round = stance == 0 ? new[] { false, true, false, true } : new[] { false, true, false, false };
            for (int k = 0; k < 4; k++)
            {
                d.Pos = from + new V2(90f, 0f); behind.Pos = from + new V2(-90f, 0f); d.KnockLeft = behind.KnockLeft = V2.Zero;
                float was = d.Hp, wasBehind = behind.Hp;
                Fire();
                Check(me.BoCode == stance * 8 + k && Game.BoAt(me, stance) == (k + 1) % 4, "press " + (k + 1) + " in " + (stance == 0 ? "River" : "Mountain") + " is " + steps[k].Name + " (code " + me.BoCode + ")");
                Check(g.Effects.Any(e => e.Kind == FxKind.BoStep && Math.Round(e.Radius) == 100 + stance * 8 + k), "sent as FxKind.BoStep");
                float stun = 0f, air = 0f;
                for (int f = 0; f < 30 * steps[k].Dur * 2f; f++) { Step(dt, false, false); stun = Math.Max(stun, d.StunT); air = Math.Max(air, d.AirT); }
                Check(Math.Abs(was - d.Hp - want[k] * mult) < 1f, steps[k].Name + " deals " + want[k] + " to an enemy 90 px ahead (" + (was - d.Hp).ToString("0.#") + ")");
                Check((wasBehind - behind.Hp > 0f) == round[k], steps[k].Name + (round[k] ? " goes all the way round" : " strikes only what's ahead") + " (" + (wasBehind - behind.Hp).ToString("0.#") + " behind you)");
                float stuns = steps[k].Hits.Max(h => h.Stun), throws = steps[k].Hits.Max(h => h.Launch);
                Check((stun > 0f) == (stuns > 0f) && (air > 0f) == (throws > 0f), steps[k].Name + (throws > 0f ? " throws them up" : stuns > 0f ? " stuns them" : " leaves them standing") + " (stun " + stun.ToString("0.00") + ", air " + air.ToString("0.00") + ")");
            }
        }

        // no timer
        Clear();
        me.BoStance = 0; me.BoRiver = 0; me.BoMountain = 3;
        Fire(); Step(0.6f, false, false); Fire(); Step(4f, false, false);
        Check(me.BoRiver == 2 && me.BoMountain == 3, "four seconds idle and both chains keep their place (" + me.BoRiver + ", " + me.BoMountain + ")");

        // Alt: the Pole Kick into Mountain, the Floodgate back, 5 s each; a plain switch in between
        var near = Dummy(from + new V2(90f, 0f), EnemyType.Grunt);
        float hp0 = near.Hp;
        byte count = me.BoCount;
        Step(dt * 4f, false, true);
        Check(me.BoStance == 1 && me.BoCode == 12 && me.BoCount != count && me.InvulnT > 0.5f, "Alt goes to Mountain with the Pole Kick, out of reach on the staff (code " + me.BoCode + ")");
        Step(1.1f, false, false);
        Check(Math.Abs(hp0 - near.Hp - 30f * mult) < 1f && near.Pos.X - from.X > 90f + 40f, "it deals 30 and throws them back (" + (hp0 - near.Hp).ToString("0.#") + ", " + (near.Pos.X - from.X - 90f).ToString("0") + " px)");
        Check(me.BoRiver == 2 && me.BoMountain == 3, "and both chains kept their place");
        Check(client.Game.Players[1].BoStance == 1 && client.Game.Players[1].BoRiver == 2 && client.Game.Players[1].BoMountain == 3 && client.Game.Players[1].BoCode == 12, "the other screen sees the stance, both places and the step");
        Clear();
        near = Dummy(from + new V2(60f, 20f), EnemyType.Grunt); hp0 = near.Hp;
        var heavy = Dummy(from + new V2(60f, -40f), EnemyType.Brute);
        bool big = (bool)typeof(Game).GetMethod("Heavy", System.Reflection.BindingFlags.Static | flags, null, new[] { typeof(Enemy) }, null).Invoke(null, new object[] { heavy });
        stay = false;
        Step(dt * 4f, false, true);
        Check(me.BoStance == 0 && me.BoCode == 4, "Alt goes back to River with the Floodgate (code " + me.BoCode + ")");
        Step(1.1f, false, false);
        Check(Math.Abs(me.Pos.X - from.X - 110f) < 8f && Math.Abs(me.Pos.Y - from.Y) < 3f, "which runs you 110 px along your aim (" + (me.Pos.X - from.X).ToString("0") + ")");
        Check(near.Pos.X > me.Pos.X + 40f && Math.Abs(hp0 - near.Hp - 26f * mult) < 1f, "with them in front of it, for 16 and 10 (" + (near.Pos.X - me.Pos.X).ToString("0") + " px ahead, " + (hp0 - near.Hp).ToString("0.#") + ")");
        Check(!big || heavy.Pos.X - from.X < 80f, "the heavy ones stay where they stood (" + (heavy.Pos.X - from.X).ToString("0") + ")");
        stay = true;
        Clear();
        near = Dummy(from + new V2(90f, 0f), EnemyType.Grunt); hp0 = near.Hp; count = me.BoCount;
        float left = me.BoKickCd, mine = (float)typeof(Game).GetField("boKickLocalCd", flags).GetValue(g);
        Step(dt * 4f, false, true); Step(0.5f, false, false);
        Check(left > 0f && me.BoStance == 1 && me.BoCount == count && near.Hp == hp0, "with the Pole Kick still cooling (" + left.ToString("0.0") + " s), Alt only changes stance");
        Check(Math.Abs(mine - left) < 0.1f, "your own screen counts the same cooldown (" + mine.ToString("0.00") + ", " + left.ToString("0.00") + ")");
        Step(dt * 4f, false, true); Step(Game.BoChangeCd, false, false);
        Check(me.BoStance == 0 && me.BoKickCd <= 0f && me.BoGateCd <= 0f, "both are ready again after " + Game.BoChangeCd + " s");

        // what a switch or the parry cuts off never lands
        me.BoStance = 1; me.BoMountain = 3; near.Pos = from + new V2(250f, 0f); hp0 = near.Hp;
        Fire(); Step(0.4f, false, false); Step(dt * 4f, false, true); Step(1.2f, false, false);
        Check(me.BoStance == 0 && near.Hp == hp0 && me.BoMountain == 0, "a Heaven Pillar broken off by the switch never falls");
        me.BoStance = 1; me.BoMountain = 3; me.BoRiver = 2;
        Fire(); Step(0.4f, false, false);
        typeof(Game).GetMethod("ResetAttackChains", flags).Invoke(g, new object[] { me });
        Step(1.2f, false, false);
        Check(near.Hp == hp0 && me.BoRiver == 0 && me.BoMountain == 0 && me.FireCd <= 0f, "nor does one the parry breaks off, and both chains are back at their first step");

        // the Whirlpool draws them in; the Water Wheel sends small shots back; the Floodgate stops them
        Clear();
        me.BoStance = 0; me.BoRiver = 3;
        near = Dummy(from + new V2(0f, 170f), EnemyType.Grunt);
        Fire(); Step(0.6f, false, false);
        float drawn = near.Pos.DistanceTo(from);
        Check(drawn < 74f + near.Radius + 12f, "the Whirlpool draws in who's 170 px off (" + drawn.ToString("0") + " px)");
        Step(0.8f, false, false);
        Clear();
        Dummy(from + new V2(-300f, 0f), EnemyType.Brute);
        me.BoRiver = 2; Fire(); Step(0.1f, false, false);
        var b = (Bullet)shoot.Invoke(g, new object[] { Defs.SmallShot, from + new V2(90f, 10f), new V2(-300f, 0f), 0f, 2f, 5f, 0, false, 0f });
        Step(dt * 4f, false, false);
        Check(!g.Bullets.ContainsKey(b.Id) && g.Bullets.Values.Any(x => x.Kind == Defs.HolyShot && x.Owner == 1 && x.Vel.X > 0f), "the Water Wheel sends a small shot back as yours");
        Step(0.8f, false, false);
        g.Bullets.Clear();
        me.BoStance = 1; me.BoGateCd = me.BoSwitchCd = 0f; typeof(Game).GetField("boSwitchLocalCd", flags).SetValue(g, 0f);
        Step(dt * 4f, false, true); Step(0.18f, false, false);
        b = (Bullet)shoot.Invoke(g, new object[] { Defs.SmallShot, from + new V2(75f, 40f), new V2(-300f, 0f), 0f, 2f, 5f, 0, false, 0f });
        Step(0.14f, false, false);
        Check(me.BoCode == 4 && !g.Bullets.ContainsKey(b.Id), "and the Floodgate stops one in front of it");
        Step(0.8f, false, false);

        foreach (var cue in new[] { Sfx.BoTap, Sfx.BoReap, Sfx.BoMill, Sfx.BoPool, Sfx.BoRam, Sfx.BoSweep, Sfx.BoFalls, Sfx.BoPillar, Sfx.BoKick, Sfx.BoGate, Sfx.BoHit, Sfx.BoToMountain })
            Check(heard.Contains(cue), "the other screen hears " + cue);

        // a joined player: their game sends the switch, the host lands the kick
        Clear();
        var far = g.Players[2];
        V2 there = new V2(1000f, 500f);
        g.Players[2].Pos = client.Game.Me.Pos = there; client.Game.Me.Weapon = far.Weapon;
        near = Dummy(there + new V2(80f, 0f), EnemyType.Grunt); hp0 = near.Hp;
        far.BoStance = 0;
        for (int f = 0; f < 1.2f / dt; f++)
        {
            queue.Clear();
            foreach (var id in g.Enemies.Keys.Where(id => !dummies.Contains(id)).ToList()) g.Enemies.Remove(id);
            foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == client ? new PlayerInput { AimAt = client.Game.Me.Pos + new V2(400f, 0f), WeaponAction = f > 6 && f < 10 } : new PlayerInput()); }
        }
        Check(far.BoStance == 1 && far.BoCode == 12 && hp0 - near.Hp > 20f, "a joined player's switch reaches the host, who lands their Pole Kick (" + (hp0 - near.Hp).ToString("0.#") + ")");

        // Iron Bo, and an extra projectile
        var pending = (List<Swing>)typeof(Game).GetField("pendingSwings", flags).GetValue(g);
        Func<int, int, float[]> Play = (code, extra) =>
        {
            pending.Clear();
            typeof(Game).GetMethod("PlayBo", flags).Invoke(g, new object[] { me, code, 0f, 1f, extra });
            var r = new[] { pending.Max(x => x.Dmg), pending.Max(x => x.Knock), pending.Max(x => x.Reach) };
            pending.Clear();
            return r;
        };
        float[] kick = Play(12, 0), pillar = Play(11, 0), ram = Play(8, 0), more = Play(8, 1);
        Check(Math.Abs(more[0] / ram[0] - 1f - Game.BoExtraDmg) < 0.001f && Math.Abs(more[2] - ram[2] - me.Weapon.Grow) < 0.01f, "an extra projectile: 15% more damage and 20 px more reach");
        var card = Upgrades.All.First(u => u.Name == "Iron Bo");
        card.Apply(me.Stats);
        Check(Math.Abs(Play(12, 0)[1] / kick[1] - 1.4f) < 0.001f && Math.Abs(Play(11, 0)[0] / pillar[0] - 1.3f) < 0.001f && Math.Abs(Play(8, 0)[0] - ram[0]) < 0.001f, "Iron Bo: the changes push 40% farther, the finishers hit 30% harder, and nothing else");
        host.Leave(""); client.Leave("");
    }
}
