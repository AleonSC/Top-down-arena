using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The tank Hemomancer's Blood Lash: its chain, the blood chains and Thousand Lashes (Core/BloodLash.cs).
static partial class Program
{
    static void BloodLashTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var damage = typeof(Game).GetMethod("Damage", flags);
        var fire = typeof(Game).GetMethod("FireVolley", flags);
        var weaponDash = typeof(Game).GetMethod("HostWeaponDash", flags);

        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Tank", Role.Tank, 0, 0, Kit.Hemomancer);
        var client = JoinAs(port, false, "Healer", Role.Healer, 0, 0, Kit.Hemomancer);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var hp = g.Players[1];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Check(hp.Weapon.Id == WeaponId.BloodLash, "the tank Hemomancer starts with the Blood Lash");

        var keep = new HashSet<Enemy>();
        Action clear = () => { foreach (var e in g.Enemies.Values) if (!keep.Contains(e)) e.Hp = 0f; };
        Func<V2, Enemy> dummy = at => { var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false }); e.Hp = e.MaxHp = 1e6f; keep.Add(e); return e; };
        Action<float> run = secs => Run(s, dt, secs, null, () => { clear(); foreach (var e in keep) if (e.StunT <= 0f) e.FrozenT = 5f; });
        Action lash = () => fire.Invoke(g, new object[] { hp, 0f, 0 });
        Func<LashMove, float> len = m => BloodLashMotion.Of(m).Len + 0.05f;
        Func<float, float, bool> near = (a, b) => Math.Abs(a - b) < 1f;
        hp.Pos = hp.Disp = new V2(300f, 450f);
        clear(); run(0.3f);
        hp.Hp = hp.MaxHp; hp.Clot = 0; hp.Combo = 0; hp.ComboT = 0f;

        // Flay: everyone in the sweep, for the same; the tip taunts; every hit hooks a chain (one more link from the tip).
        var close = dummy(new V2(360f, 450f));
        var far = dummy(new V2(450f, 450f));
        var behind = dummy(new V2(230f, 450f));
        close.TargetId = far.TargetId = behind.TargetId = 2;
        close.RetargetT = far.RetargetT = behind.RetargetT = 10f;
        Action home = () => { close.Pos = close.Disp = new V2(360f, 450f); far.Pos = far.Disp = new V2(450f, 450f); behind.Pos = behind.Disp = new V2(230f, 450f); hp.Pos = hp.Disp = new V2(300f, 450f); foreach (var e in keep) e.StunT = 0f; };
        float n0 = close.Hp, f0 = far.Hp, b0 = behind.Hp;
        lash(); run(len(LashMove.Flay));
        float flay = n0 - close.Hp, tipDmg = f0 - far.Hp;
        var cp = client.Game.Players[1];
        Console.WriteLine("  flay: close {0:0.0}, tip {1:0.0}; links {2}/{3}; client sees {4} chains; step {5}", flay, tipDmg, Game.LinksOn(hp, close.Id), Game.LinksOn(hp, far.Id), cp.Chains.Count, Game.LashStepOf(hp.Combo));
        Check(Game.LashStepOf(hp.Combo) == 1 && flay > 0f && Math.Abs(tipDmg - flay) < 0.5f && behind.Hp == b0, "1, Flay: the same to everyone in front, once each; nobody behind you");
        Check(far.TargetId == 1 && close.TargetId == 2, "its tip taunts; a closer hit doesn't");
        Check(Game.LinksOn(hp, close.Id) == 1 && Game.LinksOn(hp, far.Id) == 2 && cp.Chains.Count == 2 && Game.LinksOn(cp, far.Id) == 2 && hp.Clot == 0,
            "each lash hooks a chain: +1 link, +2 from the tip (clients see the chains); hits don't build Clot");

        // Viper: six bites, from enemy to enemy; one bitten again takes less and no more links.
        home(); n0 = close.Hp; f0 = far.Hp; b0 = behind.Hp;
        lash(); run(len(LashMove.Viper));
        float per = flay / BloodLashMotion.Of(LashMove.Flay).Dmg, both = (n0 - close.Hp) + (f0 - far.Hp);
        Console.WriteLine("  viper: close {0:0.0}, far {1:0.0}; links {2}/{3}", n0 - close.Hp, f0 - far.Hp, Game.LinksOn(hp, close.Id), Game.LinksOn(hp, far.Id));
        Check(Game.LashStepOf(hp.Combo) == 2 && near(both, (2f * BloodLashMotion.Of(LashMove.Viper).Dmg + 4f * Game.LashAgain) * per) && behind.Hp == b0, "2, Viper: six bites between the two ahead, the first on each the hardest");
        Check(Game.LinksOn(hp, close.Id) == 2 && Game.LinksOn(hp, far.Id) == 3, "a link for each enemy bitten, not for each bite");

        // Crossfang: two cracks; links stop at the cap.
        home(); n0 = close.Hp; f0 = far.Hp;
        lash(); run(len(LashMove.Crossfang));
        Console.WriteLine("  crossfang: close {0:0.0}, far {1:0.0}; links {2}/{3}", n0 - close.Hp, f0 - far.Hp, Game.LinksOn(hp, close.Id), Game.LinksOn(hp, far.Id));
        Check(Game.LashStepOf(hp.Combo) == 3 && near(n0 - close.Hp, 80f * per) && near(f0 - far.Hp, 80f * per), "3, Crossfang: two cracks, each on everyone ahead");
        Check(Game.LinksOn(hp, close.Id) == Game.LashMaxLinks && Game.LinksOn(hp, far.Id) == Game.LashMaxLinks, "up to 4 links on one enemy");

        // Undertow: all round you, and drags a light enemy in.
        home();
        var light = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, new V2(300f, 590f), 0f, 0, false });
        light.Hp = light.MaxHp = 1e6f; keep.Add(light);
        n0 = close.Hp; f0 = far.Hp; b0 = behind.Hp;
        lash(); run(len(LashMove.Undertow));
        Console.WriteLine("  undertow: {0:0.0} {1:0.0} {2:0.0}; the grunt at {3:0} px (from 140)", n0 - close.Hp, f0 - far.Hp, b0 - behind.Hp, light.Pos.DistanceTo(hp.Pos));
        Check(Game.LashStepOf(hp.Combo) == 4 && near(n0 - close.Hp, 52f * per) && near(f0 - far.Hp, 52f * per) && near(b0 - behind.Hp, 52f * per), "4, Undertow: the full circle, once each");
        Check(light.Pos.DistanceTo(hp.Pos) < 130f, "and drags them in");

        // The Spine Splitter: the line, then every chain is ripped out: damage a link, and the links become Clot.
        home(); light.Pos = light.Disp = new V2(300f, 590f);
        float l0 = light.Hp; b0 = behind.Hp; f0 = far.Hp;
        int onBehind = Game.LinksOn(hp, behind.Id), onLight = Game.LinksOn(hp, light.Id);
        lash(); run(len(LashMove.SpineSplitter));
        Console.WriteLine("  spine: far {0:0.0}, off the line {1:0.0} ({2} links) and {3:0.0} ({4}); clot {5}; chains {6}", f0 - far.Hp, b0 - behind.Hp, onBehind, l0 - light.Hp, onLight, hp.Clot, hp.Chains.Count);
        Check(Game.LashStepOf(hp.Combo) == 5 && near(f0 - far.Hp, (90f + Game.LashRipPer * Game.LashMaxLinks * Game.LaunchMult) * per), "5, Spine Splitter: the line hits for 90 and throws them, and its chains rip out for 20 a link (a quarter more in the air)");
        Check(onBehind == 1 && near(b0 - behind.Hp, Game.LashRipPer * per) && near(l0 - light.Hp, Game.LashRipPer * onLight * per), "chains on enemies off the line rip out too");
        Check(hp.Chains.Count == 0 && hp.Clot == hp.ClotMax, "every link is spent as Clot (capped at 5)");

        // After it the chain starts over; a pause longer than the window starts it over too.
        home(); lash(); run(len(LashMove.Flay));
        Check(Game.LashStepOf(hp.Combo) == 1, "after the Spine Splitter the next press is Flay again");
        run(Game.LashChainWindow + 0.1f);
        lash(); run(len(LashMove.Flay));
        Check(Game.LashStepOf(hp.Combo) == 1, "a pause longer than the window starts the chain over");

        // Chains hold 3 s after the last hit, then drop a link every 0.5 s.
        int before = hp.ChainLinks.Sum(x => (int)x);
        run(Game.LashLinkHold + Game.LashLinkFade + 0.1f);
        int after = hp.ChainLinks.Sum(x => (int)x);
        Console.WriteLine("  fade: links {0} -> {1}", before, after);
        Check(before > 0 && after < before, "chains hold for 3 s, then drop a link every 0.5 s");

        // Thousand Lashes: ten at everyone in front, then the one from overhead; a Clot for each enemy struck.
        home(); hp.Clot = 0; hp.Aim = 0f; hp.Combo = 0; hp.ComboT = 0f;
        n0 = close.Hp; b0 = behind.Hp;
        weaponDash.Invoke(g, new object[] { 1, WeaponAlt.ThousandLashes, far.Pos });
        run(0.1f);
        bool cSees = client.Game.Effects.Any(x => x.Kind == FxKind.LashStep && (int)x.Radius == 10 + (int)LashMove.ThousandLashes);
        run(len(LashMove.ThousandLashes) - 0.1f);
        float want = (10f * BloodLashMotion.Of(LashMove.ThousandLashes).Dmg + BloodLashMotion.FinaleDmg) * per;
        Console.WriteLine("  thousand lashes: {0:0.0} (want {1:0.0}), behind {2:0.0}; clot {3}", n0 - close.Hp, want, b0 - behind.Hp, hp.Clot);
        Check(cSees && near(n0 - close.Hp, want) && behind.Hp == b0, "Thousand Lashes: ten lashes and the last from overhead on whoever is in front (clients see it)");
        Check(hp.Clot == 2, "a Clot for each enemy struck");
        home(); n0 = close.Hp;
        weaponDash.Invoke(g, new object[] { 1, WeaponAlt.ThousandLashes, far.Pos });
        run(0.5f);
        Check(close.Hp == n0, "it can't start again while cooling down");
        lash(); run(len(LashMove.Flay));
        Check(hp.Chains.Count > 0, "chains are back on with the next lash");

        // Putting the Blood Lash away drops the chains.
        hp.Weapon = Defs.Weapon(Role.Tank, Kit.Hemomancer, 1);
        run(0.1f);
        Check(hp.Chains.Count == 0, "chains drop with the weapon");
        hp.Weapon = Defs.Weapon(Role.Tank, Kit.Hemomancer, 0);

        s[0].Leave(""); s[1].Leave("");
    }
}
