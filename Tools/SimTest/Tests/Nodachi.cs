using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Tank Ninja's fourth weapon, the Nodachi (Nodachi.cs, NodachiMotion.cs).
static partial class Program
{
    /// Arashi's four steps land their damage and go round; there's no timer (a wait keeps the place); Alt switches to Mamori with Ebb and back
    /// with Surge, each on its own cooldown (a plain switch in between), and both stances keep their place; Mamori's moves, its slower walk, its
    /// cone blocking shots and Suriage batting them back; the Storm's armoured wind-ups; what flies up and what's stunned; the parry sends both
    /// combos back to the start; the other screen sees the stance and the places; Tamahagane and the extra projectile.
    static void NodachiTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var shoot = typeof(Game).GetMethod("SpawnBullet", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Blade", Role.Tank, 3, 0, Kit.Ninja);
        var client = JoinAs(port, false, "Friend", Role.Dps, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Check(me.Weapon.Id == WeaponId.Nodachi && me.Weapon.Melee && Defs.WeaponCount(Role.Tank, Kit.Ninja) == 4, "the Tank Ninja's fourth key is the Nodachi (" + me.Weapon.Id + ")");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        V2 from = new V2(400f, 450f), far = from + new V2(400f, 0f);
        var dummies = new HashSet<int>();  // the test's own enemies; anything else the wave brings in (a faction squad, a portal) is cleared each step
        Func<V2, EnemyType, Enemy> Dummy = (at, type) =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            dummies.Add(d.Id);
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        var heard = new HashSet<Sfx>();  // what the other screen played
        Action<float, bool, bool> Step = (secs, fire, alt) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                me.Pos = from; queue.Clear();
                foreach (var id in g.Enemies.Keys.Where(id => !dummies.Contains(id)).ToList()) g.Enemies.Remove(id);
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = far, Fire = fire && f < 2, WeaponAction = alt && f < 3 } : new PlayerInput()); }
                foreach (var c in client.Game.Sounds) heard.Add(c.Sfx);
            }
        };
        float mult = me.Stats.DmgMult;
        queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear();

        // Arashi: five steps, each landing as its edge comes round, then round again
        var d1 = Dummy(from + new V2(100f, 0f), EnemyType.Brute);
        float[] want = { 24f, 26f, 16f + 16f, 64f };
        for (int k = 0; k < 4; k++)
        {
            float before = d1.Hp;
            d1.Pos = from + new V2(100f, 0f);
            me.FireCd = 0f;
            Step(dt * 2f, true, false);
            Check(me.NodCode == k && me.NodStorm == (k + 1) % 4, "press " + (k + 1) + " is " + NodachiMotion.Storm[k].Name + " (code " + me.NodCode + ", next " + me.NodStorm + ")");
            if (k == 1)
            {
                var armour = (float)typeof(Game).GetMethod("NodArmor", flags).Invoke(g, new object[] { me });
                Check(Math.Abs(armour - Game.NodArmorCut) < 0.001f, "a Storm step's wind-up is armoured: " + (Game.NodArmorCut * 100f) + "% less damage taken (" + armour + ")");
            }
            if (k == 0 || k == 3)
            {
                var hit = NodachiMotion.Storm[k].Segs[k == 0 ? 0 : 1];
                Step(hit.T1 + 0.05f, false, false);
                if (k == 0)
                    Check(d1.AirT > 0f, "Hikizuri throws up what it rips (" + d1.AirT.ToString("0.00") + ")");
                else
                    Check(d1.StunT > 0.5f, "Kabuto-wari stuns what its line opens under (" + d1.StunT.ToString("0.00") + ")");
                Step(NodachiMotion.Storm[k].Dur - hit.T1 + 0.1f, false, false);
            }
            else
                Step(NodachiMotion.Storm[k].Dur + 0.15f, false, false);
            float took = before - d1.Hp;
            Check(Math.Abs(took - want[k] * mult) < 1f, NodachiMotion.Storm[k].Name + " deals " + want[k] + " to an enemy 100 px ahead (" + took.ToString("0.#") + ")");
        }
        var armourAfter = (float)typeof(Game).GetMethod("NodArmor", flags).Invoke(g, new object[] { me });
        Check(armourAfter == 0f, "and the armour is down once the step is over");
        Check(g.Effects.Any(e => e.Kind == FxKind.NodStep && Math.Round(e.Radius) == 103), "each step is sent as FxKind.NodStep (Kabuto-wari: id 1, code 3)");
        Check(me.NodStorm == 0, "after Kabuto-wari the Storm combo is back at Hikizuri");

        // no timer: a long wait keeps the place
        me.FireCd = 0f; Step(dt * 2f, true, false); Step(0.8f, false, false);
        me.FireCd = 0f; Step(dt * 2f, true, false);
        Step(4f, false, false);
        Check(me.NodStorm == 2, "four seconds idle and the Storm combo still waits at Tatsumaki (" + me.NodStorm + ")");

        // Alt: Mamori; both stances keep their place
        float speed = me.Speed;
        d1.Pos = from + new V2(100f, 0f);
        float was = d1.Hp;
        byte count = me.NodCount;
        Step(dt * 4f, false, true);
        Check(me.NodStance == 1 && me.NodCode == 12 && me.NodCount != count, "Alt switches to Mamori, the Guard stance, with Ebb (code " + me.NodCode + ")");
        Check(me.InvulnT > 0f, "the hop back is untouchable");
        Check(Math.Abs(me.Speed - speed * Game.NodGuardSlow) < 0.5f, "you walk at 85% in it (" + me.Speed.ToString("0") + " of " + speed.ToString("0") + ")");
        Step(0.4f, false, false);
        Check(Math.Abs(was - d1.Hp - 20f * mult) < 1f, "Ebb's cut deals 20 (" + (was - d1.Hp).ToString("0.#") + ")");
        me.FireCd = 0f; Step(dt * 2f, true, false);
        Check(me.NodCode == 8 && me.NodGuard == 1 && me.NodStorm == 2, "Fire plays Mamori's first step, Kasumi-zuki, and the Storm keeps its place (" + me.NodCode + ", " + me.NodGuard + ", " + me.NodStorm + ")");
        Step(0.6f, false, false);
        Check(client.Game.Players[1].NodStance == 1 && client.Game.Players[1].NodStorm == 2 && client.Game.Players[1].NodGuard == 1, "the other screen sees the stance and both places");
        d1.Pos = from + new V2(100f, 0f); was = d1.Hp;
        Step(dt * 4f, false, true);
        Check(me.NodStance == 0 && me.NodCode == 4, "Alt back to Arashi is Surge (code " + me.NodCode + ")");
        Step(0.4f, false, false);
        Check(Math.Abs(was - d1.Hp - 22f * mult) < 1f && d1.AirT > 0f, "Surge's rising cut deals 22 and throws them up (" + (was - d1.Hp).ToString("0.#") + ", " + d1.AirT.ToString("0.00") + ")");
        Check(me.NodStorm == 2 && me.NodGuard == 1, "and both stances kept their place");
        me.FireCd = 0f; Step(dt * 2f, true, false);
        Check(me.NodCode == 2, "so the next press is Tatsumaki (" + me.NodCode + ")");
        Step(1.2f, false, false);

        // the switch again before Ebb is ready: only the stance changes; ready again after NodChangeCd
        count = me.NodCount; was = d1.Hp;
        float left = me.NodEbbCd;
        Step(dt * 4f, false, true);
        Step(0.4f, false, false);
        Check(left > 0f && me.NodStance == 1 && me.NodCount == count && Math.Abs(was - d1.Hp) < 0.01f, "with Ebb still cooling (" + left.ToString("0.0") + " s), Alt only changes stance");
        float mine = (float)typeof(Game).GetField("nodEbbLocalCd", flags).GetValue(g);
        Check(Math.Abs(mine - me.NodEbbCd) < 0.1f, "your own screen counts the same cooldown (" + mine.ToString("0.00") + ", " + me.NodEbbCd.ToString("0.00") + ")");
        Step(dt * 4f, false, true);
        Step(Game.NodChangeCd, false, false);
        Check(me.NodStance == 0 && me.NodEbbCd <= 0f && me.NodSurgeCd <= 0f, "both are ready again after " + Game.NodChangeCd + " s");

        // what the switch cuts short never lands
        d1.Pos = from + new V2(100f, 0f); me.NodStorm = 3; me.FireCd = 0f;
        Step(dt * 2f, true, false); Step(0.2f, false, false); was = d1.Hp;
        Step(dt * 4f, false, true); Step(0.8f, false, false);
        Check(Math.Abs(was - d1.Hp - 20f * mult) < 1f, "Kabuto-wari broken off by the switch never lands, only Ebb does (" + (was - d1.Hp).ToString("0.#") + ")");

        // where Ebb and Surge take you
        foreach (int code in new[] { 4, 12 })
        {
            var hop = NodachiMotion.StepOf(code).Segs[0];
            typeof(Game).GetField("DashT", System.Reflection.BindingFlags.Public | flags).SetValue(g, 0f);
            me.Pos = from; me.NodCode = (byte)code; me.NodCount++;
            for (int f = 0; f < 0.5f / dt; f++) { queue.Clear(); foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = me.Pos + new V2(400f, 0f) } : new PlayerInput()); } }
            Check(Math.Abs(me.Pos.X - from.X - hop.Reach) < 12f && Math.Abs(me.Pos.Y - from.Y) < 4f, NodachiMotion.StepOf(code).Name + " takes you " + hop.Reach + " px along your aim (" + (me.Pos.X - from.X).ToString("0") + ")");
        }

        // Mamori's thrust, and its cone blocking a shot while it plays
        me.NodStance = 1;
        Step(0.4f, false, false);
        me.NodGuard = 0;
        g.Enemies.Clear(); g.Bullets.Clear();
        var d2 = Dummy(from + new V2(120f, 0f), EnemyType.Brute);
        me.FireCd = 0f; Step(dt * 2f, true, false);
        var b = (Bullet)shoot.Invoke(g, new object[] { Defs.SmallShot, from + new V2(100f, 10f), new V2(-300f, 0f), 0f, 2f, 5f, 0, false, 0f });
        Step(0.1f, false, false);
        Check(!g.Bullets.ContainsKey(b.Id), "a small shot coming in front is blocked while a step plays");
        Step(0.4f, false, false);
        Check(Math.Abs(d2.MaxHp - d2.Hp - 12f * mult) < 1f, "Kasumi-zuki deals 12 to an enemy 120 px ahead (" + (d2.MaxHp - d2.Hp).ToString("0.#") + ")");
        var b2 = (Bullet)shoot.Invoke(g, new object[] { Defs.SmallShot, from + new V2(100f, 10f), new V2(-300f, 0f), 0f, 2f, 5f, 0, false, 0f });
        Step(0.1f, false, false);
        Check(g.Bullets.ContainsKey(b2.Id) || b2.Pos.DistanceTo(from) < 40f, "with no step playing the cone is down");
        g.Bullets.Clear();

        // Suriage sends it back; Issen's line lands a beat after the cut
        g.Enemies.Clear(); Dummy(from + new V2(-300f, 0f), EnemyType.Brute);
        me.NodGuard = 1; me.FireCd = 0f; Step(dt * 2f, true, false);
        var b3 = (Bullet)shoot.Invoke(g, new object[] { Defs.SmallShot, from + new V2(100f, 10f), new V2(-300f, 0f), 0f, 2f, 5f, 0, false, 0f });
        Step(dt * 3f, false, false);
        Check(!g.Bullets.ContainsKey(b3.Id) && g.Bullets.Values.Any(x => x.Kind == Defs.HolyShot && x.Owner == 1 && x.Vel.X > 0f), "Suriage bats a small shot back as yours");
        Step(0.6f, false, false); g.Bullets.Clear();
        var d3 = Dummy(from + new V2(300f, 0f), EnemyType.Brute);
        me.NodGuard = 3; me.FireCd = 0f; Step(dt * 2f, true, false);
        Step(0.55f, false, false);
        bool held = d3.Hp == d3.MaxHp;
        Step(0.7f, false, false);
        Check(held && Math.Abs(d3.MaxHp - d3.Hp - 56f * mult) < 1f, "Issen cuts 300 px out for 56, a beat after the blade moved (" + (d3.MaxHp - d3.Hp).ToString("0.#") + ")");

        // every Mamori step, then the sounds: each step its own, a cut landing, a block, both switches with their move and without, none of the Katana's
        g.Enemies.Clear(); Dummy(from + new V2(60f, 0f), EnemyType.Brute);
        me.NodGuard = 0;
        for (int k = 0; k < 4; k++) { me.FireCd = 0f; Step(dt * 2f, true, false); Step(NodachiMotion.Guard[me.NodCode & 7].Dur + 0.1f, false, false); }
        foreach (var cue in new[] { Sfx.NodHikizuri, Sfx.NodKesagiri, Sfx.NodTatsumaki, Sfx.NodKabuto, Sfx.NodKasumi, Sfx.NodSuriage, Sfx.NodTsuka, Sfx.NodIssen, Sfx.NodEbb, Sfx.NodSurge,
            Sfx.NodHit, Sfx.NodBlock, Sfx.NodToStorm, Sfx.NodToGuard })
            Check(heard.Contains(cue), "the other screen hears " + cue);
        Check(!heard.Contains(Sfx.KatanaSwipe1) && !heard.Contains(Sfx.KatanaLunge) && !heard.Contains(Sfx.SwingHeavy), "and none of the Katana's or the plain swing sounds");

        // the parry starts both combos over
        me.NodStorm = 3; me.NodGuard = 2;
        typeof(Game).GetMethod("ResetAttackChains", flags).Invoke(g, new object[] { me });
        Check(me.NodStorm == 0 && me.NodGuard == 0, "raising the parry sends both combos back to their first step");

        // Tamahagane
        var card = Upgrades.All.FirstOrDefault(u => u.Name == "Tamahagane");
        Check(card != null && card.Rarity == Rarity.Rare && card.MaxStacks == 2 && Array.IndexOf(card.Weapons, WeaponId.Nodachi) >= 0, "Tamahagane is the Nodachi's Rare card");
        if (card != null)
        {
            card.Apply(me.Stats);
            Check(Math.Abs(me.Stats.NodReachMult - 1.15f) < 0.001f && Math.Abs(me.Stats.NodConeBonus - 30f) < 0.001f, "it reaches 15% farther and widens the cone by 30 degrees");
        }

        // an extra projectile: one more crack past Kabuto-wari's
        g.Enemies.Clear(); me.NodStance = 0; me.NodStorm = 3;
        var d4 = Dummy(from + new V2(350f, 0f), EnemyType.Brute);
        typeof(Game).GetMethod("FireNodachi", flags).Invoke(g, new object[] { me, 0f, 1f, 1 });
        Step(1.2f, false, false);
        Check(Math.Abs(d4.MaxHp - d4.Hp - 64f * Game.NodAftershockMult) < 1f, "an extra projectile opens one more crack, farther out, at 60% (" + (d4.MaxHp - d4.Hp).ToString("0.#") + ")");
    }
}
