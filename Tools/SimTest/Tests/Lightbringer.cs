using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The Lightbringer (Lightbringer.cs): Dawn, Mercy, Halo, Noon, their shafts, ring and column, the light gauge, a Radiant Noon and Searing Dawn.
static partial class Program
{
    static void LightbringerTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var volley = typeof(Game).GetMethod("FireVolley", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2 }, port, false, "Healer", Role.Healer, 1, 0, Kit.Knight);
        var client = JoinAs(port, false, "Tank", Role.Tank, 0);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        var ally = g.Players[2];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        g.Bot = client.Game.Bot = false;
        Check(me.Weapon.Id == WeaponId.Lightbringer, "the Healer Knight's second weapon is the Lightbringer");
        V2 from = new V2(400f, 450f), allyAt = new V2(400f, 330f), east = from + new V2(300f, 0f);
        var keep = new List<Enemy>();
        var pins = new Dictionary<Enemy, V2>();
        var heard = new HashSet<Sfx>();
        var marks = new HashSet<int>();  // LightMark kinds seen on the client (1 heal burst, 2 ward snap, 3 a shot on the ward)
        var strikes = new HashSet<int>();  // LightShaft kinds seen on the client (Game.LightShaftStrike ...)
        bool burstSeen = false;
        Func<EnemyType, V2, Enemy> foe = (type, at) => { var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false }); e.Hp = e.MaxHp = 1e5f; e.SpawnT = 0f; e.FireT = 99f; keep.Add(e); pins[e] = at; return e; };
        Func<V2, Enemy> dummy = at => foe(EnemyType.Brute, at);
        Action<float, PlayerInput> play = (secs, input) =>
        {
            for (int f = 0; f < secs * 60; f++)
            {
                foreach (var e in g.Enemies.Values) if (!keep.Contains(e)) e.Hp = 0f;
                foreach (var e in keep) { if (pins.ContainsKey(e)) e.Pos = pins[e]; e.FireT = 99f; }
                me.Pos = from;
                ally.Pos = client.Game.Me.Pos = allyAt;
                g.Orbs.Clear();  // (a killed dummy may drop a health orb, which would heal the ally on top of the light)
                host.Poll(); g.FixedStep(dt, input);
                foreach (var c in g.Sounds) heard.Add(c.Sfx);
                g.Update(dt);
                client.Poll(); client.Game.FixedStep(dt, new PlayerInput()); client.Game.Update(dt);
                foreach (var e in client.Game.Effects)
                {
                    if (e.Kind == FxKind.LightMark) marks.Add((int)Math.Round(e.Pos2.X));
                    if (e.Kind == FxKind.LightShaft) strikes.Add((int)Math.Round(e.Pos2.Y) % 10);
                    burstSeen |= e.Kind == FxKind.SearingDawn;
                }
            }
        };
        Action reset = () => { foreach (var e in keep) e.Hp = 0f; keep.Clear(); pins.Clear(); g.Bullets.Clear(); me.Light = 0; me.Combo = 0; me.ComboT = 0f; ally.ShieldHp = 0f; ally.ShieldT = 0f; ally.MercyT = 0f; };
        play(0.3f, new PlayerInput());
        typeof(Game).GetField("spawnTimer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(g, 1e6f);  // (no wave arrivals mid-test: which enemies came changed the heals it measures)

        // The chain: held fire runs Dawn, Mercy, Halo, Noon and starts over; each enemy a cut hits adds a pip, the column two.
        dummy(from + new V2(75f, 0f));
        var steps = new List<int>();
        var fx = new HashSet<int>();
        for (int f = 0; f < 400 && steps.Count < 5; f++)
        {
            play(1f / 60f, new PlayerInput { Fire = true, AimAt = east });
            foreach (var e in g.Effects) if (e.Kind == FxKind.LightStep) fx.Add((int)Math.Round(e.Radius) % 10);
            int st = TwinBladesMotion.StepOf(me.Combo);
            if (st != 0 && (steps.Count == 0 || steps[steps.Count - 1] != st))
                steps.Add(st);
        }
        int gauge = me.Light;
        play(1.6f, new PlayerInput { AimAt = east });
        Console.WriteLine("  chain: steps {0}, effects {1}; gauge after a chain and a bit {2}; after a pause the step is {3}", string.Join(",", steps), string.Join(",", fx.OrderBy(x => x)), gauge, TwinBladesMotion.StepOf(me.Combo));
        Check(string.Join(",", steps) == "1,2,3,4,1" && fx.SetEquals(new[] { 1, 2, 3, 4 }), "the Lightbringer chains Dawn Cut, Mercy Cut, Halo Turn and Noon Sunburst, then starts over");
        Check(gauge >= 5, "each enemy a cut hits adds a light pip and the column adds two");
        Check(TwinBladesMotion.StepOf(me.Combo) == 0, "the chain starts over after a pause");
        reset();

        // Dawn's shaft (to your left) and Mercy's (to your right) heal the ally in them and hurt the foe; Mercy's wards too.
        const float Watch = 0.9f;  // s: long enough for any strike to have fallen
        Func<int, float> shaftSide = step => (step == 1 ? -1f : 1f) * Game.ShaftSpread;
        Func<int, float[]> shaft = step =>  // { the ally's gain, the foe's loss }
        {
            V2 at = from + V2.FromAngle(shaftSide(step)) * Game.ShaftDist;
            allyAt = at;
            var e = dummy(from + V2.FromAngle(shaftSide(step)) * (Game.ShaftDist + 20f));  // past the cut's reach, inside the shaft
            ally.Hp = ally.MaxHp * 0.3f;
            me.Combo = step == 1 ? 0 : (1 << 3) | (step - 1); me.ComboT = 1f;
            float a0 = ally.Hp, e0 = e.Hp;
            volley.Invoke(g, new object[] { me, 0f, 0 });
            play(Watch, new PlayerInput());
            return new[] { ally.Hp - a0, e0 - e.Hp };
        };
        allyAt = from + V2.FromAngle(-Game.ShaftSpread) * Game.ShaftDist;
        ally.Hp = ally.MaxHp * 0.3f;
        float still = ally.Hp;
        play(Watch, new PlayerInput());
        float aura = ally.Hp - still;  // (your healing aura, at the distance the shafts and the column fall)
        float[] dawn = shaft(1);
        float dawnShield = ally.ShieldHp;
        reset();
        float[] mercy = shaft(2);
        float shield = ally.ShieldHp;
        bool wardSeen = client.Game.Players[2].MercyT > 0f;
        float want = me.Weapon.Damage * Game.ShaftMult;
        Console.WriteLine("  shafts: Dawn healed {0:0.0} and hit for {1:0.0}; Mercy healed {2:0.0}, hit for {3:0.0}, ward {4:0} (aura {5:0.0}; seen on the client {6})",
            dawn[0] - aura, dawn[1], mercy[0] - aura, mercy[1], shield, aura, wardSeen);
        Check(Math.Abs(dawn[0] - aura - Game.ShaftHeal) < 1f && Math.Abs(mercy[0] - aura - Game.ShaftHeal) < 1f && dawn[1] >= want * 0.99f && mercy[1] >= want * 0.99f,
            "Dawn's and Mercy's shafts of sunlight heal the ally in them and hurt the foe");
        Check(dawnShield <= 0f && shield >= Game.MercyWard - 0.01f && wardSeen, "only Mercy's shaft wards, and every screen sees the ward");
        reset();

        // Halo Turn cuts all round you, and its ring pops shots and heals the allies in it.
        allyAt = from + new V2(-100f, 0f);
        ally.Hp = ally.MaxHp * 0.3f;
        still = ally.Hp;
        play(Watch, new PlayerInput());
        float haloAura = ally.Hp - still;
        var ahead = dummy(from + new V2(60f, 0f)); var behind = dummy(from + new V2(-60f, 0f)); var beyond = dummy(from + new V2(0f, 200f));
        var spawnShot = typeof(Game).GetMethod("SpawnBullet", flags);
        Func<byte, V2, Bullet> shot = (kind, at) => (Bullet)spawnShot.Invoke(g, new object[] { kind, at, V2.Zero, 0f, 9f, 5f, 0, false, 0f });
        var ringSmall = shot(Defs.SmallShot, from + new V2(70f, -100f)); var ringRed = shot(Defs.PierceShot, from + new V2(-70f, -100f)); var ringOut = shot(Defs.SmallShot, from + new V2(0f, -170f));
        me.Combo = (1 << 3) | 2; me.ComboT = 1f;
        ally.Hp = ally.MaxHp * 0.3f;
        float halo0 = ally.Hp;
        volley.Invoke(g, new object[] { me, 0f, 0 });
        play(Watch, new PlayerInput());
        float haloHeal = ally.Hp - halo0 - haloAura, cutA = ahead.MaxHp - ahead.Hp, cutB = behind.MaxHp - behind.Hp, cutC = beyond.MaxHp - beyond.Hp, haloWant = me.Weapon.Damage * Game.HaloMult;
        int haloPips = me.Light;
        bool popped = !g.Bullets.ContainsKey(ringSmall.Id), ringKept = g.Bullets.ContainsKey(ringRed.Id) && g.Bullets.ContainsKey(ringOut.Id);
        Console.WriteLine("  halo: healed {0:0.0}, hit ahead {1:0.0}, behind {2:0.0}, beyond {3:0.0}; {4} pips; shot popped {5}, red and far ones left {6}", haloHeal, cutA, cutB, cutC, haloPips, popped, ringKept);
        Check(Math.Abs(haloHeal - Game.HaloHeal) < 1f && cutA >= haloWant * 0.99f && cutB >= haloWant * 0.99f && cutC <= 0f && haloPips == 2, "Halo Turn cuts foes ahead and behind, adds their light, and its ring heals allies");
        Check(popped && ringKept, "Halo Turn's ring pops the shots in it, not red ones");
        reset();

        // Noon's column heals everyone in it (you too) and hurts the foes; a Radiant one heals double, wards them and spends the gauge.
        allyAt = from + new V2(Game.ColumnDist, 0f);
        float colDmg = 0f;
        int colPips = 0;
        float selfGain = 0f;
        Func<int, float> noon = light =>
        {
            var e = dummy(from + new V2(Game.ColumnDist + 30f, 0f));
            ally.Hp = ally.MaxHp * 0.3f;
            me.Hp = me.MaxHp * 0.3f;
            me.Light = light;
            me.Combo = (1 << 3) | Game.LightHalo; me.ComboT = 1f;
            float a0 = ally.Hp, h0 = me.Hp, e0 = e.Hp;
            volley.Invoke(g, new object[] { me, 0f, 0 });
            play(Watch, new PlayerInput());
            colDmg = e0 - e.Hp;
            colPips = me.Light;
            selfGain = me.Hp - h0;
            return ally.Hp - a0;
        };
        float plain = noon(0) - aura;
        float plainDmg = colDmg, plainSelf = selfGain;
        int plainPips = colPips;
        reset();
        float radiant = noon(Game.LightMax) - aura;
        float radiantWard = ally.ShieldHp;
        Console.WriteLine("  column: healed {0:0.0} (you {1:0.0}), hit for {2:0.0}, {3} pips; radiant {4:0.0}, ward {5:0}, gauge after {6}", plain, plainSelf, plainDmg, plainPips, radiant, radiantWard, colPips);
        Check(Math.Abs(plain - Game.ColumnHeal) < 1.5f && plainSelf >= Game.ColumnSelfHeal - 0.01f && plainDmg >= me.Weapon.Damage * Game.ColumnMult * 0.99f && plainPips == 2,
            "Noon's column heals the allies in it and you, hurts the foes and adds two light for each");
        Check(Math.Abs(radiant - plain * Game.LightRadiant) < 2f && radiantWard >= Game.MercyWard - 0.01f && colPips == 0, "a Radiant Noon heals double, wards everyone in its column and spends the gauge");
        reset();

        // Raising the parry takes back a column still to fall.
        var spared = dummy(from + new V2(Game.ColumnDist, 0f));
        me.Combo = (1 << 3) | Game.LightHalo; me.ComboT = 1f;
        volley.Invoke(g, new object[] { me, 0f, 0 });
        play(0.2f, new PlayerInput());
        typeof(Game).GetMethod("ResetLightChain", flags).Invoke(g, new object[] { me });
        play(Watch, new PlayerInput());
        Check(spared.Hp >= spared.MaxHp - 0.01f, "raising the parry takes back a column still to fall");
        reset();

        // Searing Dawn (the weapon-action key): a sun bursts over you: shots near popped (not red aimed ones), foes hurt and stunned,
        // allies healed; then it takes its cooldown.
        allyAt = from + new V2(-120f, 0f);
        var near = foe(EnemyType.Grunt, from + new V2(0f, 110f));
        var away = foe(EnemyType.Grunt, from + new V2(0f, Game.SearRadius + 120f));
        ally.Hp = ally.MaxHp * 0.3f;
        play(0.2f, new PlayerInput());
        var small = shot(Defs.SmallShot, from + new V2(120f, -60f));
        var red = shot(Defs.PierceShot, from + new V2(-60f, -120f));
        me.SearCd = 0f; me.FireCd = 0f;
        float b0 = ally.Hp;
        play(2f / 60f, new PlayerInput { WeaponAction = true, AimAt = east });
        float early = near.StunT, earlyHp = near.Hp;
        play(0.66f, new PlayerInput { AimAt = east });
        float healed = ally.Hp - b0;
        float nearStun = near.StunT, awayStun = away.StunT;
        bool smallGone = !g.Bullets.ContainsKey(small.Id), redLeft = g.Bullets.ContainsKey(red.Id);
        float cd = me.SearCd;
        play(2f / 60f, new PlayerInput { WeaponAction = true, AimAt = east });
        float cdAgain = me.SearCd;
        Console.WriteLine("  searing dawn: healed {0:0.0} (aura about {1:0.0}); stun {2:0.00} near, {3:0.00} far (before the burst {4:0.00}); small shot gone {5}, red left {6}; cooldown {7:0.0} s",
            healed, aura, nearStun, awayStun, early, smallGone, redLeft, cd);
        Check(early <= 0f && nearStun > 0.5f && awayStun <= 0f, "Searing Dawn stuns the foes near you as the sun bursts");
        float burn = near.MaxHp - near.Hp, farBurn = away.MaxHp - away.Hp, burnWant = me.Weapon.Damage * Game.SearMult;
        Console.WriteLine("  burst damage: {0:0.0} near (wants {1:0.0}), {2:0.0} far", burn, burnWant, farBurn);
        Check(earlyHp >= near.MaxHp - 0.01f && burn >= burnWant * 0.99f && farBurn <= 0f, "Searing Dawn hurts the foes near you as the sun bursts");
        Check(smallGone && redLeft, "Searing Dawn pops enemy shots, not red aimed ones");
        Check(healed >= Game.SearHeal * 0.99f && healed < Game.SearHeal + aura + 1f, "Searing Dawn heals the allies near you");
        Check(cd > Game.SearCooldown - 1.2f && cd <= Game.SearCooldown && cdAgain < cd, "Searing Dawn takes a 9 s cooldown");
        Check(burstSeen, "Searing Dawn reaches the other screens");

        // A shot on a warded ally: the ward soaks it and the plate facing it flashes on every screen.
        reset();
        ally.ShieldHp = 0f;
        allyAt = from + new V2(0f, -120f);
        var warder = typeof(Game).GetMethod("Ward", flags);
        warder.Invoke(g, new object[] { ally, Game.MercyWard });
        var hurt = typeof(Game).GetMethod("Damage", flags);
        float hp0 = ally.Hp;
        g.DevSetGod(2, false); ally.InvulnT = 0f;
        hurt.Invoke(g, new object[] { ally, 5f, "test" });
        g.DevSetGod(2, true);
        play(0.1f, new PlayerInput());
        Console.WriteLine("  ward struck: health {0:0} -> {1:0}; marks seen {2}; strikes seen {3}", hp0, ally.Hp, string.Join(",", marks.OrderBy(x => x)), string.Join(",", strikes.OrderBy(x => x)));
        Check(ally.Hp >= hp0 - 0.01f && marks.SetEquals(new[] { 1, 2, 3 }), "the ward soaks a shot; heal bursts, the ward snapping shut and a struck ward all reach the other screens");
        Check(strikes.SetEquals(new int[] { Game.LightShaftStrike, Game.LightWardStrike, Game.LightColumnStrike, Game.LightRadiantFx }), "the shafts, the column and the Radiant column all reach the other screens");

        // Its own sound bank (LightSoundBank.cs), and none of the generic swing whooshes.
        var wanted = new[] { Sfx.LightCut1, Sfx.LightCut2, Sfx.LightHalo, Sfx.LightNoon, Sfx.LightRadiant, Sfx.LightHit, Sfx.LightShaft, Sfx.LightHeal, Sfx.LightWard, Sfx.SearingDawn };
        var missing = wanted.Where(x => !heard.Contains(x)).ToList();
        Console.WriteLine("  lightbringer sounds missing: {0}", missing.Count == 0 ? "none" : string.Join(", ", missing));
        Check(missing.Count == 0, "every Lightbringer sound is raised: both cuts, Halo Turn, Noon and a Radiant Noon, a cut landing, a shaft, a heal, a ward and Searing Dawn");
        Check(!heard.Contains(Sfx.SwingLight) && !heard.Contains(Sfx.SwingHeavy) && !heard.Contains(Sfx.SpellHoly), "the Lightbringer no longer uses the generic swing and spell sounds");
        host.Leave(""); client.Leave("");
    }
}
