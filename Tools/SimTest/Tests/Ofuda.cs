using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Healer Ninja's Ofuda (Core/Ofuda.cs, Core/ToriiGate.cs).
static partial class Program
{
    /// Fire: the Paper Serpent pours out after its wind-up, keeps to its reach, coils round an enemy and hurts it, heals the ally it winds round, stops small shots
    /// at a charm each and grows them back, lies the same on the other screen, and falls apart when Fire goes. Alt: the Torii Gate rises across the aim; enemy
    /// shots burn on it, our shots and the serpent come out harder, whoever walks through heals and is swift, once a gate; its cooldown.
    static void OfudaTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var shoot = typeof(Game).GetMethod("SpawnBullet", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Paper", Role.Healer, 2, 0, Kit.Ninja);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        g.DevSetLayout(LayoutId.Open);
        var me = g.Players[1];
        var mate = g.Players[2];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Check(me.Weapon.Id == WeaponId.Ofuda, "the Healer Ninja's third weapon is the Ofuda (" + me.Weapon.Id + ")");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        V2 from = new V2(500f, 450f), away = new V2(500f, 850f), mateAt = away;
        Enemy pinned = null;
        V2 pin = from;
        Func<V2, Enemy> Dummy = at =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        Func<V2, V2, Bullet> FoeShot = (at, vel) => (Bullet)shoot.Invoke(g, new object[] { Defs.SmallShot, at, vel, 0f, 5f, 10f, 0, false, 0f });
        Action Clear = () => { queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); pinned = null; };
        Action<float, V2, bool, bool> Step = (secs, aim, fire, alt) =>
        {
            for (int f = 0; f < secs / dt - 0.01f; f++)
            {
                me.Pos = from; mate.Pos = mateAt; client.Game.Players[2].Pos = mateAt; queue.Clear();
                if (pinned != null)
                    pinned.Pos = pin;
                foreach (var x in s)
                {
                    x.Poll();
                    var input = x == host ? new PlayerInput { AimAt = aim, Fire = fire, WeaponAction = alt && f < 3 } : new PlayerInput { AimAt = mateAt + new V2(300f, 0f) };
                    x.Game.FixedStep(dt, input);
                }
            }
        };
        Func<Enemy, float> Took = e => e.MaxHp - e.Hp;
        Clear();
        Step(0.5f, from + new V2(300f, 0f), false, false);

        // --- Paper Serpent
        V2 far = from + new V2(700f, 0f);
        Step(Game.SerpentWind * 0.6f, far, true, false);
        Check(me.Serpent.Charms == 0, "the serpent isn't out before its wind-up is done");
        Step(1.3f, far, true, false);
        float reach = me.Serpent.Head.DistanceTo(from);
        Check(me.Serpent.Charms == Game.SerpentCharms && reach > Game.SerpentReach - 30f && reach < Game.SerpentReach + 30f,
            "held, it flies out to its reach and stays there (" + me.Serpent.Charms + " charms, head " + reach.ToString("0") + " px off)");
        Check(client.Game.Players[1].Serpent.Charms == Game.SerpentCharms && client.Game.Players[1].Serpent.Head.DistanceTo(me.Serpent.Head) < 40f, "the other screen has its charms and its head");
        Step(dt * 2f, far, false, false);
        Check(me.Serpent.Charms == 0 && me.FireCd > 0f, "let go, it falls apart");
        Step(0.2f, far, false, false);
        Check(client.Game.Players[1].Serpent.Charms == 0, "on the other screen too");

        // round an enemy: its damage a tick, and nothing to one well away from it
        Clear();
        Step(0.5f, far, false, false);
        pin = from + new V2(220f, 0f);
        pinned = Dummy(pin);
        var aside = Dummy(from + new V2(220f, 200f));
        Step(1.2f, pin, true, false);
        float had = Took(pinned);
        Step(2f, pin, true, false);
        float tick = me.Weapon.Damage * me.Stats.DmgMult, plain = Took(pinned) - had, ticks = 2f / me.Weapon.FireInterval;
        Check(Math.Abs(plain - tick * ticks) < tick * 1.5f, "coiled round an enemy it hits every tick (" + plain.ToString("0") + " in 2 s, a tick is " + tick.ToString("0.0") + ")");
        Check(Took(aside) == 0f, "and nobody off the ribbon");
        float wound = me.Serpent.Body.Skip(me.Serpent.Body.Count - 12).Max(b => b.DistanceTo(pin));
        Check(wound < 60f, "its head is coiled round the enemy (" + wound.ToString("0") + " px at most)");

        // round an ally
        Clear();
        Step(0.5f, far, false, false);
        g.DevSetGod(2, false);
        mateAt = from + new V2(200f, 30f);
        Step(0.3f, far, false, false);
        Step(1f, mateAt, true, false);
        mate.Hp = mate.MaxHp * 0.3f;
        float hp = mate.Hp;
        Step(2f, mateAt, true, false);
        float healed = mate.Hp - hp;
        Check(Math.Abs(healed - Game.SerpentHeal * 2f * me.Stats.DmgMult) < Game.SerpentHeal * 0.6f, "an ally it's coiled round heals " + Game.SerpentHeal + " a second (" + healed.ToString("0.0") + " in 2 s)");
        g.DevSetGod(2, true);
        mateAt = away;

        // small enemy shots stop on it, a charm each; the charms come back
        Clear();
        Step(0.5f, far, false, false);
        Step(1.4f, far, true, false);
        int full = me.Serpent.Charms;
        var shots = new List<Bullet>();
        for (int i = 0; i < 6; i++)
            shots.Add(FoeShot(from + new V2(100f + i * 30f, -30f), new V2(0f, 300f)));
        Step(0.2f, far, true, false);
        int left = me.Serpent.Charms;
        Check(shots.All(b => !g.Bullets.ContainsKey(b.Id)), "small enemy shots stop on it");
        Check(left <= full - 4 && left >= full - 6, "each costs it a charm (" + full + " -> " + left + ")");
        Step(1.2f, far, true, false);
        Check(me.Serpent.Charms == full, "its charms come back");

        // --- Torii Gate
        Clear();
        Step(0.5f, far, false, false);
        V2 cursor = from + new V2(110f, 0f);
        Step(0.2f, cursor, false, true);
        var gate = g.Zones.Values.FirstOrDefault(z => z.Kind == ZoneKind.ToriiGate);
        Check(gate != null && gate.Pos.DistanceTo(cursor) < 2f && Math.Abs(gate.Aim) < 0.01f, "Alt calls up a Torii Gate at the cursor, across your aim");
        if (gate == null)
            return;
        var early = FoeShot(gate.Pos + new V2(20f, 0f), new V2(-400f, 0f));
        Step(0.1f, cursor, false, false);
        Check(g.Bullets.ContainsKey(early.Id), "a shot goes by before it stands");
        Step(0.35f, cursor, false, false);
        Check(client.Game.Zones.Values.Any(z => z.Kind == ZoneKind.ToriiGate), "the other screen has the gate");
        var through = FoeShot(gate.Pos + new V2(60f, 20f), new V2(-400f, 0f));
        var past = FoeShot(gate.Pos + new V2(60f, gate.Radius + 40f), new V2(-400f, 0f));
        Step(0.25f, cursor, false, false);
        Check(!g.Bullets.ContainsKey(through.Id) && g.Bullets.ContainsKey(past.Id), "an enemy shot that crosses it burns, one past its post doesn't");
        var ours = (Bullet)shoot.Invoke(g, new object[] { Defs.HealerShot, gate.Pos - new V2(40f, 0f), new V2(500f, 0f), 0f, 2f, 20f, 1, false, 0f });
        Step(0.2f, cursor, false, false);
        Check(ours.Gilt && Math.Abs(ours.Dmg - 20f * Game.ToriiBoost) < 0.01f, "your shot comes out of it harder (" + ours.Dmg.ToString("0.0") + " from 20)");

        // walked through: a heal and Swiftness, once
        g.DevSetGod(2, false);
        mateAt = gate.Pos + new V2(40f, 10f);
        Step(0.15f, cursor, false, false);
        mate.Hp = mate.MaxHp * 0.3f; mate.SwiftT = 0f;
        hp = mate.Hp;
        for (int i = 0; i < 10; i++) { mateAt -= new V2(8f, 0f); Step(dt, cursor, false, false); }
        Step(0.1f, cursor, false, false);
        healed = mate.Hp - hp;
        Check(healed >= Game.ToriiHeal && healed < Game.ToriiHeal + 4f && mate.SwiftT > Game.ToriiSwift - 0.6f, "a teammate who walks through heals and is swift (" + healed.ToString("0.0") + ", " + mate.SwiftT.ToString("0.0") + " s)");
        hp = mate.Hp;
        for (int i = 0; i < 10; i++) { mateAt += new V2(8f, 0f); Step(dt, cursor, false, false); }
        Check(mate.Hp - hp < 2f, "only once a gate");
        g.DevSetGod(2, true);
        mateAt = away;
        Step(0.1f, cursor + new V2(0f, 60f), false, true);
        Check(g.Zones.Values.Count(z => z.Kind == ZoneKind.ToriiGate) == 1 && g.Zones.ContainsKey(gate.Id), "Alt again during its cooldown does nothing");
        Step(Game.ToriiTime, cursor, false, false);
        Check(!g.Zones.Values.Any(z => z.Kind == ZoneKind.ToriiGate), "it's gone after its time");

        // the serpent through a gate
        Clear();
        Step(Game.ToriiCd, far, false, false);
        pin = from + new V2(220f, 0f);
        pinned = Dummy(pin);
        Step(0.1f, cursor, false, true);
        Step(1.1f, pin, true, false);
        had = Took(pinned);
        Step(2f, pin, true, false);
        float gold = Took(pinned) - had;
        Check(Math.Abs(gold - tick * ticks * Game.ToriiBoost) < tick * 2f, "threaded through a gate the serpent hits " + Game.ToriiBoost + " times as hard (" + plain.ToString("0") + " -> " + gold.ToString("0") + ")");
        Check(Defs.WeaponOf(WeaponId.Ofuda).Desc.Contains("Alternative Fire"), "the weapon's text names its Alt");
        host.Leave(""); client.Leave("");
    }
}
