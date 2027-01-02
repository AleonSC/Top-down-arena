using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arena;

// The Spirit Chalk (Assets/Scripts/Core/Weapons/Summoner/SpiritChalk.cs): the crane, the fox and the tiger of Living Drawings, Whale Breach, its cards, a bot, and the loadout preview.
static partial class Program
{
    static void SpiritChalkTest(float dt)
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var volley = typeof(Game).GetMethod("FireVolley", flags);
        var shoot = typeof(Game).GetMethod("SpawnBullet", flags);
        Func<Enemy, float> took = e => e.MaxHp - e.Hp;
        var r = SumAltSetup(Role.Healer, 2, dt);
        var me = r.Me; var g = r.G; var ally = g.Players[2];
        V2 far = new V2(200f, 800f), allyAt = far;
        Check(me.Weapon.Id == WeaponId.SpiritChalk, "the Healer Summoner's third weapon is the Spirit Chalk (" + me.Weapon.Id + ")");
        Action<float, bool> go = (secs, alt) =>
        {
            for (int f = 0; f < (int)Math.Round(secs / dt); f++)
            {
                ally.Pos = r.Client.Game.Me.Pos = allyAt;
                r.Step(dt * 0.5f, alt && f == 0);
            }
        };
        Action<int> fire = extra => volley.Invoke(g, new object[] { me, (r.Aim - r.From).Angle, extra });
        Func<ChalkMove, int> seen = m => r.Client.Game.Effects.Count(e => e.Kind == FxKind.ChalkStep && (int)e.Radius == Game.ChalkStepId(me.Id, m));
        Func<ChalkMove, int> legs = m => r.Client.Game.Effects.Count(e => { int o, s; ChalkMove k; bool h; Game.ChalkLegOf(e.Radius, out o, out s, out k, out h); return e.Kind == FxKind.ChalkLeg && o == me.Id && k == m; });
        Action clear = () => { go(3f, false); r.Clear(); me.Combo = 0; };
        go(0.5f, false);
        float dmg = me.Stats.DmgMult;

        // --- The crane ---------------------------------------------------------------------------------------------------------------
        var a = r.Dummy(r.From + new V2(180f, -30f)); var b = r.Dummy(r.From + new V2(270f, 20f)); var behind = r.Dummy(r.From + new V2(-160f, 0f));
        r.Aim = r.From + new V2(300f, 0f);
        allyAt = r.From + new V2(0f, 260f);
        me.Combo = 0;
        fire(0);
        float cd1 = me.FireCd;
        go(ChalkMotion.CraneOff - 0.05f, false);
        Check(took(a) == 0f && seen(ChalkMove.Crane) == 1, "1, the crane: drawn on the floor first; the other screen sees it");
        ally.Hp = ally.MaxHp * 0.3f;
        int mended = 0;
        for (float t = 0f; t < 2f; t += dt)
        {
            float h = ally.Hp;
            go(dt, false);
            if (ally.Hp - h > Game.ChalkCraneMend * 0.9f) mended++;
        }
        Check(Math.Abs(took(a) - 14f * dmg) < 0.1f && Math.Abs(took(b) - 14f * dmg) < 0.1f && took(behind) == 0f, "it flies through those ahead, 14 each, once (" + took(a).ToString("0.0") + ", " + took(b).ToString("0.0") + ")");
        Check(mended == 1, "then round to whoever is most hurt, and mends them 12, once");
        Check(legs(ChalkMove.Crane) >= 2, "the other screen is told of its way");
        allyAt = far;
        clear();

        // --- The fox -------------------------------------------------------------------------------------------------------------------
        a = r.Dummy(r.From + new V2(200f, 0f)); b = r.Dummy(r.From + new V2(290f, 50f));
        r.Aim = a.Pos;
        me.Combo = 1; me.ComboT = 1f;
        fire(0);
        float cd2 = me.FireCd;
        go(1.5f, false);
        Check(Math.Abs(took(a) + took(b) - 42f * dmg) < 0.1f && took(a) > 0f && took(b) > 0f, "2, the fox: three bites of 14, from one to the other (" + took(a).ToString("0.0") + ", " + took(b).ToString("0.0") + ")");
        clear();
        a = r.Dummy(r.From + new V2(200f, 0f));
        me.Combo = 1; me.ComboT = 1f;
        fire(0);
        go(1.5f, false);
        Check(Math.Abs(took(a) - 42f * dmg) < 0.1f, "one alone: back onto it, all three (" + took(a).ToString("0.0") + ")");
        me.Combo = 1; me.ComboT = 1f;
        float a0 = took(a);
        fire(1);
        go(1.8f, false);
        Check(Math.Abs(took(a) - a0 - 56f * dmg) < 0.1f, "an extra projectile: a fourth bite");
        clear();

        // --- The tiger -----------------------------------------------------------------------------------------------------------------
        a = r.Dummy(r.From + new V2(250f, 0f), false); a.Speed = 0f; b = r.Dummy(r.From + new V2(250f, 150f));
        r.Aim = r.From + new V2(230f, 0f);
        me.Combo = 2; me.ComboT = 1f;
        fire(0);
        float cd3 = me.FireCd;
        go(ChalkMotion.TigerLand - 0.06f, false);
        Check(took(a) == 0f, "3, the tiger: nothing till it lands");
        V2 was = a.Pos;
        go(0.12f, false);
        Check(Math.Abs(took(a) - 40f * dmg) < 0.1f && took(b) == 0f, "then 40 within " + (int)Game.ChalkTigerRadius + " px of your cursor (" + took(a).ToString("0.0") + ")");
        Check(Game.Airborne(a), "it throws them up");
        go(0.3f, false);
        Check(a.Pos.DistanceTo(was) > 20f && seen(ChalkMove.Tiger) == 1, "and shoves them (" + a.Pos.DistanceTo(was).ToString("0") + " px); the other screen sees it");
        fire(0);
        Check(TwinBladesMotion.StepOf(me.Combo) == 1, "and round to the crane again");
        go(cd1 + Game.ChalkWindow + 0.05f, false);
        Check(TwinBladesMotion.StepOf(me.Combo) == 0, "a pause and the chain starts over");
        float dps = (14f + 42f + 40f) / (cd1 + cd2 + cd3) * me.Stats.FireRateMult;
        Console.WriteLine("  the chain: {0:0.00} + {1:0.00} + {2:0.00} s, {3:0.0} damage a second", cd1, cd2, cd3, dps);
        Check(dps > 42f && dps < 49f, "about 46 damage a second on one target");
        clear();

        // --- Warding Ink ---------------------------------------------------------------------------------------------------------------
        Func<bool> eaten = () =>
        {
            g.Bullets.Clear();
            r.Aim = r.From + new V2(300f, 0f);
            me.Combo = 0;
            fire(0);
            go(0.4f, false);
            int id = ((Bullet)shoot.Invoke(g, new object[] { Defs.SmallShot, r.From + new V2(260f, 0f), new V2(-60f, 0f), 0f, 3f, 5f, 0, false, 0f })).Id;
            go(0.35f, false);
            bool gone = !g.Bullets.ContainsKey(id);
            clear();
            return gone;
        };
        bool plain = eaten();
        me.Stats.ChalkWard = true;
        bool ward = eaten();
        me.Stats.ChalkWard = false;
        Check(!plain && ward, "Warding Ink: a drawing swallows the bullets it meets; without the card it doesn't (" + ward + ", " + plain + ")");

        // --- Whale Breach ----------------------------------------------------------------------------------------------------------------
        r.Aim = r.From + new V2(250f, 0f);
        a = r.Dummy(r.Aim + new V2(80f, 0f)); b = r.Dummy(r.Aim + new V2(0f, 190f));
        var big = (Enemy)r.Spawn.Invoke(g, new object[] { EnemyType.Warden, r.Aim + new V2(-60f, 0f), 0f, 0, false });
        big.MaxHp = big.Hp = 1e6f; big.Speed = 0f; big.SpawnT = 0f;
        go(dt * 3f, true);
        Check(me.WhaleReadyAt > 0f && seen(ChalkMove.Breach) == 1, "Alt: Whale Breach, and its cooldown starts; the other screen sees it");
        float ready = me.WhaleReadyAt;
        r.HostAlt(WeaponAlt.WhaleBreach, r.Aim);
        Check(me.WhaleReadyAt == ready, "a second press does nothing");
        go(ChalkMotion.BreachUp - 0.1f, false);
        Check(took(a) == 0f, "nothing till the whale's out");
        float big0 = took(big);
        go(0.2f, false);
        Check(Math.Abs(took(a) - Game.WhaleLift * dmg) < 0.1f && Game.Airborne(a), "20, and up they go (" + took(a).ToString("0.0") + ")");
        Check(took(big) > big0 && !Game.Airborne(big), "a boss is hurt but stays down");
        go(ChalkMotion.BreachDown - ChalkMotion.BreachUp - 0.2f, false);
        float inward = a.Pos.DistanceTo(r.Aim);
        go(0.15f, false);
        Check(inward < 72f && Math.Abs(took(a) - (Game.WhaleLift + Game.WhaleDamage) * dmg) < 0.1f && took(b) == 0f, "drawn in (" + inward.ToString("0") + " px from its middle), and 50 as it comes down on them (" + took(a).ToString("0.0") + ")");
        allyAt = r.Aim + new V2(0f, 150f);
        me.Hp = me.MaxHp;
        go(0.3f, false);
        ally.Hp = ally.MaxHp * 0.3f;
        float h0 = ally.Hp;
        go(1f, false);
        float rain = ally.Hp - h0;
        go(3f, false);
        ally.Hp = h0;
        go(1f, false);
        float dry = ally.Hp - h0;  // (the Healer's own aura may mend too)
        Console.WriteLine("  the rain: {0:0.0} a second, {1:0.0} after it", rain, dry);
        Check(rain - dry > Game.WhaleRainHeal * 0.8f && rain - dry < Game.WhaleRainHeal * 1.6f, "its spray heals 12 a second for 3 s");
        allyAt = far;
        me.WhaleReadyAt = 0f;
        me.Weapon = Defs.Weapon(Role.Healer, Kit.Summoner, 0);
        r.HostAlt(WeaponAlt.WhaleBreach, r.Aim);
        Check(me.WhaleReadyAt == 0f, "with another weapon it does nothing");
        r.Host.Leave(""); r.Client.Leave("");

        // --- The lobby's loadout preview: the whole chain, then the whale -----------------------------------------------------------------
        var show = new Showcase { AltFire = true };
        show.Show(Role.Healer, Kit.Summoner, 2, Upgrades.FirstAbility(Role.Healer, Kit.Summoner, 0), false);
        var drawn = new HashSet<int>();
        for (int i = 0; i < (int)(11f / dt); i++)
        {
            show.Step(dt);
            foreach (var e in show.Game.Effects) if (e.Kind == FxKind.ChalkStep) drawn.Add((int)e.Radius & 15);
        }
        Check(drawn.Contains((int)ChalkMove.Breach), "the loadout preview's Alt shows the whale (" + string.Join(" ", drawn.Select(x => ((ChalkMove)x).ToString()).ToArray()) + ")");
        show.Stop();
    }
}
