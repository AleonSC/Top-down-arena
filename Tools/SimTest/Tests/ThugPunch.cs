using System;
using System.Collections.Generic;
using Arena;

static partial class Program
{
    /// The Thug's charged punch (ThugPunch.cs): it plants and winds up only when you're close, the jab lands if you stay in
    /// its wedge, and a step to the side during the wind-up dodges it.
    static void ThugPunchTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var queueField = typeof(Game).GetField("spawnQueue", flags);
        var s = StartPlain(dt, 23);
        var g = s[0].Game;
        var me = g.Players[1]; var friend = g.Players[2];
        Run(s, dt, 8f, () => g.State == MatchState.Fighting);
        ((List<EnemyType>)queueField.GetValue(g)).Clear(); ClearSquads(g);
        foreach (var e0 in g.Enemies.Values) e0.Hp = 0f;
        Run(s, dt, 0.2f);
        g.Bullets.Clear();

        // Standing still: it walks in, plants, and its punches land.
        V2 home = new V2(800f, 450f);
        var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Thug, home + new V2(-400f, 0f), 0f, 0, false });
        e.SpawnT = 0f; e.Hp = e.MaxHp = 1e6f; e.Traits = 0;
        Run(s, dt, 15f, () => g.State == MatchState.Fighting, () => { Alone(g, e, queueField); e.Pos = home + new V2(-400f, 0f); me.Pos = home; friend.Downed = true; });  // (the cleared wave's break first)
        int punches = 0, hits = 0; float farthest = 0f, moved = 0f; byte last = 0; V2 lastPos = e.Pos;
        Run(s, dt, 12f, null, () =>
        {
            Alone(g, e, queueField);
            bool hurt = me.Hp < me.MaxHp - Game.PunchDamage + 0.5f;
            me.Pos = home; me.Hp = me.MaxHp; me.InvulnT = 0f;
            friend.Pos = new V2(150f, 820f); friend.Downed = true;
            if (e.LarderStage == Game.LarderWinding && last == Game.LarderIdle)
                farthest = Math.Max(farthest, e.Pos.DistanceTo(me.Pos));
            if (e.LarderStage == Game.LarderActing && last != Game.LarderActing) { punches++; if (hurt) hits++; }
            if (e.LarderStage != Game.LarderIdle && e.LarderStage < Game.ThugAiming && last != Game.LarderIdle && last < Game.ThugAiming) { moved += e.Pos.DistanceTo(lastPos); }
            last = e.LarderStage; lastPos = e.Pos;
        });
        Console.WriteLine("  thug 12 s: punches {0}, that hit {1}, farthest wind-up start {2:0} px, moved while punching {3:0.0} px", punches, hits, farthest, moved);
        Check(punches >= 3, "it punches again and again while you stand in front of it");
        Check(hits >= punches - 1, "its punches land on you when you stay in the wedge");
        Check(farthest <= Game.PunchTrigger + e.Radius + 10f, "it only winds up when you're close");
        Check(moved < 8f, "it plants its feet while it punches");

        // Sidestepping: as soon as it winds up, step out of the wedge; the jab misses.
        e.LarderStage = Game.LarderIdle; e.LarderCd = 0f; e.ChargeCd = 100f;  // (no charges here: ThugChargeTest)
        me.Pos = home; e.Pos = home + new V2(-45f, 0f);
        float prevHp = me.Hp; int dodged = 0, tried = 0; V2 side = home; bool stepping = false;
        Run(s, dt, 6f, null, () =>
        {
            Alone(g, e, queueField); friend.Downed = true; me.InvulnT = 0f;
            if (e.LarderStage == Game.LarderWinding && !stepping) { stepping = true; side = e.Pos + V2.FromAngle(e.Facing + MathX.Pi / 2f) * 90f; }
            if (stepping) me.Pos = side;
            else me.Pos = home;
            if (e.LarderStage == Game.LarderActing && last != Game.LarderActing) { tried++; if (me.Hp >= prevHp - 1f) dodged++; }
            prevHp = me.Hp;
            if (e.LarderStage == Game.LarderIdle && last == Game.LarderActing) { stepping = false; e.Pos = home + new V2(-45f, 0f); }
            if (me.Hp < 60f) { me.Hp = me.MaxHp; prevHp = me.Hp; }
            last = e.LarderStage;
        });
        Console.WriteLine("  sidestep: {0} of {1} punches dodged", dodged, tried);
        Check(tried >= 2 && dodged == tried, "a step to the side during the wind-up dodges the punch");
        e.Hp = 0f; Run(s, dt, 0.3f);
    }

    /// The Thug's charge (ThugPunch.cs): from mid range it plants, armoured, its line follows you, locks, then it rushes
    /// along it; standing still you're hit and shoved, stepping aside as it locks dodges it, and it goes once more; then a 15 s cooldown with a
    /// fading speed boost.
    static void ThugChargeTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var hurt = typeof(Game).GetMethod("HurtEnemy", flags, null, new[] { typeof(Enemy), typeof(float), typeof(int) }, null);
        var queueField = typeof(Game).GetField("spawnQueue", flags);
        var s = StartPlain(dt, 29);
        var g = s[0].Game;
        var me = g.Players[1]; var friend = g.Players[2];
        Run(s, dt, 8f, () => g.State == MatchState.Fighting);
        ((List<EnemyType>)queueField.GetValue(g)).Clear(); ClearSquads(g);
        foreach (var e0 in g.Enemies.Values) e0.Hp = 0f;
        Run(s, dt, 0.2f);
        V2 home = new V2(800f, 450f), start = home + new V2(-200f, 0f);
        var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Thug, start, 0f, 0, false });
        e.SpawnT = 0f; e.Hp = e.MaxHp = 1e6f; e.Traits = 0;
        Run(s, dt, 15f, () => g.State == MatchState.Fighting, () => { Alone(g, e, queueField); e.Pos = start; e.LarderStage = Game.LarderIdle; me.Pos = home; friend.Downed = true; });

        // Armour: a hit while it's idle vs braced.
        float before = e.Hp; hurt.Invoke(g, new object[] { e, 100f, 0 }); float plain = before - e.Hp;

        // Standing still: it braces, the line follows, locks, and the rush hits and shoves you.
        e.Pos = start; e.ChargeCd = 0f; e.LarderCd = 0f; e.LarderStage = Game.LarderIdle;
        byte last = 0; float braced = 0f, movedAiming = 0f, hpAtRush = 0f, worst = 0f, aimFar = 0f; V2 lastPos = e.Pos, pushedTo = home; bool rushed = false, done = false; int drops = 0; float prevHp = me.Hp;
        Run(s, dt, 4f, () => done, () =>
        {
            Alone(g, e, queueField); friend.Downed = true; me.InvulnT = 0f;
            if (!rushed) { me.Pos = home; me.Hp = me.MaxHp; }
            if (e.LarderStage == Game.ThugAiming && last == Game.LarderIdle) aimFar = e.Pos.DistanceTo(me.Pos);
            if (e.LarderStage == Game.ThugAiming && braced == 0f) { float b0 = e.Hp; hurt.Invoke(g, new object[] { e, 100f, 0 }); braced = b0 - e.Hp; }
            if ((e.LarderStage == Game.ThugAiming || e.LarderStage == Game.ThugLocked) && last == e.LarderStage) movedAiming += e.Pos.DistanceTo(lastPos);
            if (e.LarderStage == Game.ThugRushStage && !rushed) { rushed = true; hpAtRush = me.Hp; }
            if (rushed) { worst = Math.Max(worst, hpAtRush - me.Hp); pushedTo = me.Pos; if (me.Hp < prevHp - 0.5f) drops++; }
            prevHp = me.Hp;
            if (rushed && e.LarderStage == Game.LarderIdle) done = true;
            last = e.LarderStage; lastPos = e.Pos;
        });
        Console.WriteLine("  charge: started {0:0} px away, hit {1:0} vs braced {2:0}, moved aiming {3:0.0} px, rush took {4:0} HP in {7} hit(s), shoved {5:0} px, cooldown {6:0.0} s",
            aimFar, plain, braced, movedAiming, worst, pushedTo.DistanceTo(home), e.ChargeCd, drops);
        Check(rushed && done, "it charges from mid range");
        Check(aimFar <= Game.ChargeTrigger + 5f && aimFar > Game.ChargeMin, "it only charges from mid range");
        Check(Math.Abs(braced - plain * Game.ChargeArmor) < 1f, "it takes ChargeArmor of a hit while braced");
        Check(movedAiming < 4f, "it plants its feet while the line builds");
        Check(worst >= Game.ChargeDamage - 1f && drops == 1, "standing still, the rush hits you once");
        Check(pushedTo.DistanceTo(home) > 20f, "the rush shoves you");
        Check(e.ChargeCd > Game.ChargeEvery - 2f, "then the charge is on cooldown");

        // The speed boost: faster just after, fading out; no second charge during the cooldown.
        float boost = Game.ThugRushMult(e);
        int charges = 0; last = e.LarderStage;
        me.Pos = home; e.Pos = home + new V2(-200f, 0f);
        Run(s, dt, 12f, null, () =>
        {
            Alone(g, e, queueField); friend.Downed = true; me.Hp = me.MaxHp; me.InvulnT = 0f;
            me.Pos = e.Pos + new V2(200f, 0f);  // (kept in its range: it would charge if it could)
            if (e.LarderStage == Game.ThugAiming && last != Game.ThugAiming) charges++;
            last = e.LarderStage;
        });
        float later = Game.ThugRushMult(e);
        Console.WriteLine("  after: speed x{0:0.00}, 12 s later x{1:0.00}, charges during the cooldown {2}", boost, later, charges);
        Check(boost > 1f + Game.ChargeRush * 0.85f && later < 1f + Game.ChargeRush * 0.3f && later > 1f, "the speed boost fades over the cooldown");
        Check(charges == 0, "no second charge during the cooldown");

        // Dodging: step aside as the line locks; the rush misses, it goes once more, and that can be dodged the same way.
        e.ChargeCd = 0f; e.LarderCd = 0f; e.LarderStage = Game.LarderIdle; e.Pos = start;
        int tried = 0, dodged = 0; float hp0 = 0f, clock = 0f; bool going = false; V2 side = home; last = 0;
        Run(s, dt, 8f, () => tried >= 2 && e.LarderStage == Game.LarderIdle, () =>
        {
            Alone(g, e, queueField); friend.Downed = true; me.InvulnT = 0f;
            if (e.LarderStage == Game.ThugLocked && last == Game.ThugAiming) { going = true; side = me.Pos + V2.FromAngle(e.Facing + MathX.Pi / 2f) * 70f; hp0 = me.Hp; }
            clock += dt;
            if (!going) { me.Pos = home + new V2(0f, 60f * (float)Math.Sin(clock * 2f)); me.Hp = me.MaxHp; }  // (moving: the line follows)
            else me.Pos = side;
            if (e.LarderStage != Game.ThugRushStage && last == Game.ThugRushStage) { tried++; if (me.Hp >= hp0 - 1f) dodged++; going = false; home = me.Pos; }
            last = e.LarderStage;
        });
        Console.WriteLine("  sidestep as it locks: {0} of {1} charges dodged", dodged, tried);
        Check(tried == 2 && dodged == 2, "a missed charge comes again once, and a step aside as the line locks dodges both");
        Check(e.ChargeCd > Game.ChargeEvery - 1f, "after the second it's on cooldown");
        e.Hp = 0f; Run(s, dt, 0.3f);
    }

    /// Keeps the Thug the only enemy: the wave's later spawns would hurt the player too.
    static void Alone(Game g, Enemy e, System.Reflection.FieldInfo queueField)
    {
        ((List<EnemyType>)queueField.GetValue(g)).Clear(); ClearSquads(g);
        foreach (var o in g.Enemies.Values) if (o != e) o.Hp = 0f;
        g.Bullets.Clear();
    }
}
