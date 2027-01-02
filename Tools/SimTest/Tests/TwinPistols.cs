using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Soldier DPS's third weapon, the Twin Pistols (TwinPistols.cs, Downpour.cs).
static partial class Program
{
    /// Fire, Juggler: a turn is six rounds from one hand while the other gun is in the air, then one from each; the next turn the other gun goes up. In
    /// the air it shoots whoever is close by itself, and only them; letting go ends the hand's rounds, not the toss. Alt, Downpour: a 262 px leap toward the
    /// cursor, out of reach in the air, 24 rounds spread over whoever is under it, light ones thrown up, heavies not; an 8 s cooldown. The other screen sees it all.
    static void TwinPistolsTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Gunner", Role.Dps, 2, 0, Kit.Soldier);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        g.Layout = client.Game.Layout = LayoutId.Open;
        var me = g.Players[1];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Check(me.Weapon.Id == WeaponId.TwinPistols && Defs.Weapon(Role.Healer, Kit.Soldier, 3).Id == WeaponId.BurstSmg,
            "the Soldier DPS's third key is the Twin Pistols, and the Healer's fourth the Burst SMG (" + me.Weapon.Id + ")");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        V2 from = new V2(400f, 450f);
        Func<EnemyType, V2, Enemy> Dummy = (type, at) =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        var fresh = new List<Bullet>();
        bool stay = true;
        Action<float, V2, bool, bool> Step = (secs, aim, fire, alt) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                if (stay) me.Pos = from;
                queue.Clear();
                foreach (var id in g.Enemies.Values.Where(e => e.MaxHp < 1e5f).Select(e => e.Id).ToList()) g.Enemies.Remove(id);
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = aim, Fire = fire, WeaponAction = alt && f < 3 } : new PlayerInput()); }
                fresh.AddRange(g.Bullets.Values.Where(b => b.Owner == 1 && b.Kind == Defs.DpsShot && b.Life0 - b.Life < dt * 1.5f && !fresh.Contains(b)));
            }
        };
        Action Clear = () => { queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear(); g.Orbs.Clear(); g.Effects.Clear(); fresh.Clear(); };
        Func<Bullet, bool> Air = b => Game.TpFromAir(b);
        Clear();

        // Juggler at range: one turn, eight rounds from the hands, and none from the gun in the air
        var target = Dummy(EnemyType.Brute, from + new V2(260f, 0f));
        Step(0.05f, target.Pos, true, false);
        int up = me.TpSide;
        Check(me.TpToss > 0f && me.TpStep == 1, "the first round throws the other gun up");
        Step(0.1f, target.Pos, true, false);
        Check(client.Game.Players[1].TpToss > 0f && client.Game.Players[1].TpSide == up, "the other screen sees it go up");
        Step(Game.TpTurn - 0.21f, target.Pos, true, false);
        var sides = new string(fresh.Select(b => b.Pos.Y < from.Y ? 'L' : 'R').ToArray());
        string want = up == 1 ? "LLLLLLRL" : "RRRRRRLR";
        Check(sides == want, "six rounds from the hand, then one from each gun (" + sides + ")");
        Check(fresh.All(b => !Air(b) && Math.Abs(b.Dmg - 14f * me.Stats.DmgMult) < 0.01f), "14 a round, and nobody close enough for the one in the air");
        fresh.Clear();
        Step(0.2f, target.Pos, true, false);
        Check(me.TpSide != up && me.TpToss > 0f, "then the other gun goes up");
        fresh.Clear(); float hp = target.Hp;
        Step(4.6f, target.Pos, true, false);
        float dps = (hp - target.Hp) / 4.6f;
        Console.WriteLine("  juggler: {0:0} DPS on one at 260 px", dps);
        Check(dps > 105f * me.Stats.DmgMult && dps < 140f * me.Stats.DmgMult, "about 122 a second on one at range (" + dps.ToString("0") + ")");

        // up close: the one in the air shoots those round you, never those out of reach
        Clear(); Step(1.5f, target.Pos, false, false); Clear();
        Check(me.TpStep == 0 && me.TpToss == 0f, "after a rest the turn starts over");
        var ring = new[] { new V2(80f, 0f), new V2(-40f, 70f), new V2(-40f, -70f) }.Select(o => Dummy(EnemyType.Brute, from + o)).ToArray();
        var far = Dummy(EnemyType.Brute, from + new V2(-240f, 0f));
        Step(0.7f, ring[0].Pos, true, false);
        Check(fresh.Count(Air) == Game.TpTossRounds && fresh.Where(Air).All(b => Math.Abs(b.Dmg - 11.2f * me.Stats.DmgMult) < 0.01f), "ten rounds of 11.2 from the air (" + fresh.Count(Air) + ")");
        Check(client.Game.Bullets.Values.Where(b => b.Owner == 1).All(b => Air(b) == (b.Life0 < 0.35f)), "the other screen can tell them apart");
        Step(0.4f, ring[0].Pos, false, false);
        Check(ring[1].Hp < ring[1].MaxHp && ring[2].Hp < ring[2].MaxHp && far.Hp >= far.MaxHp, "those behind you are hit too, one out of reach isn't");

        // let go: the hand stops, the toss doesn't
        Clear(); Step(1.5f, target.Pos, false, false); Clear();
        var close = Dummy(EnemyType.Brute, from + new V2(80f, 0f));
        Step(dt, close.Pos, true, false);
        Step(0.7f, close.Pos, false, false);
        Check(fresh.Count(b => !Air(b)) == 1 && fresh.Count(Air) == Game.TpTossRounds, "a tap is one round and one toss (" + fresh.Count(b => !Air(b)) + ", " + fresh.Count(Air) + ")");
        Step(0.05f, close.Pos, true, false);
        Check(me.TpStep == 2 && me.TpToss == 0f, "the next tap goes on with the turn, no second toss");
        me.StunT = 0.3f; Step(dt * 2f, close.Pos, true, false);
        Check(me.TpStep == 0, "a stun ends it");
        me.StunT = 0f;

        // Downpour: over them, and down on the far side
        Clear(); Step(1.5f, target.Pos, false, false); Clear();
        stay = false;
        var pack = new[] { new V2(110f, -10f), new V2(140f, 25f), new V2(170f, -20f) }.Select(o => Dummy(EnemyType.Grunt, from + o)).ToArray();
        var heavy = Dummy(EnemyType.Thunderhead, from + new V2(140f, -45f));
        var beside = Dummy(EnemyType.Grunt, from + new V2(140f, 190f));
        V2 heavy0 = heavy.Pos, cursor = from + new V2(150f, 0f);
        me.Pos = from;
        Step(0.1f, cursor, false, true);
        Check(me.TpPour > 0f && me.TpCd > Game.PourCd - 0.3f && me.InvulnT <= 0f, "Alt crouches first, and starts the cooldown");
        Check(client.Game.Players[1].TpPour > 0f && client.Game.Players[1].TpCd > 0f, "the other screen sees it start");
        Step(0.25f, cursor, true, false);
        Check(me.InvulnT > 0.5f, "nothing can hit you in the air");
        bool thrown = false, heavyUp = false; fresh.Clear();
        for (int i = 0; i < 60; i++) { Step(dt, cursor, true, false); thrown |= pack.All(e => Game.Airborne(e) || e.Hp < e.MaxHp) && Game.Airborne(pack[1]); heavyUp |= Game.Airborne(heavy); }
        float along = me.Pos.X - from.X, all = pack.Concat(new[] { heavy }).Sum(e => e.MaxHp - e.Hp);
        Console.WriteLine("  downpour: {0:0} px, {1:0} damage: {2}", along, all, string.Join(", ", pack.Concat(new[] { heavy }).Select(e => (e.MaxHp - e.Hp).ToString("0"))));
        Check(Math.Abs(along - Game.PourFar) < 10f && Math.Abs(me.Pos.Y - from.Y) < 2f, "it's " + Game.PourFar + " px, whatever the cursor (" + along.ToString("0") + ")");
        Check(fresh.Count == 0, "no other rounds while you're up");
        Check(all > Game.PourDamage * me.Stats.DmgMult * (Game.PourRounds - 3) && all < Game.PourDamage * me.Stats.DmgMult * 1.2f * (Game.PourRounds + 1),  // (20% more on who is in the air)
            "about all 24 rounds land on someone under you (" + all.ToString("0") + ")");
        Check(pack.All(e => e.MaxHp - e.Hp > 20f) && beside.Hp >= beside.MaxHp, "spread over them all, nobody beside the leap");
        Check(thrown && !heavyUp && heavy.Pos.DistanceTo(heavy0) < 3f, "light ones are thrown up, a heavy stays put");
        Step(0.3f, cursor, true, false);
        Check(me.TpPour == 0f && g.DashT <= 0f && fresh.Count > 0, "down, and shooting again");

        // the cooldown, and a stun in the crouch
        stay = true;
        Step(0.3f, cursor, false, true);
        Check(me.TpPour == 0f, "Alt does nothing while it cools down");
        Step(me.TpCd + 0.1f, cursor, false, false);
        stay = false; me.Pos = from;
        Step(0.1f, cursor, false, true);
        Check(me.TpPour > 0f, "after 8 s it's ready");
        me.StunT = 0.4f;
        Step(0.4f, cursor, false, false);
        Check(me.TpPour == 0f && me.Pos.DistanceTo(from) < 30f, "a stun in the crouch calls it off (" + me.Pos.DistanceTo(from).ToString("0") + " px)");
        host.Leave(""); client.Leave("");
    }
}
