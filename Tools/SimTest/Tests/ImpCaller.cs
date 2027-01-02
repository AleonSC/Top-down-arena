using System;
using System.Linq;
using System.Collections.Generic;
using Arena;

// The Imp Caller (Assets/Scripts/Core/Weapons/Summoner/ImpCaller.cs): Clingers (tap to throw, hold for the finger snap) and the Ring Dance (Alt, held).
static partial class Program
{
    static void ImpCallerTest(float dt)
    {
        var r = SumAltSetup(Role.Dps, 2, dt);
        var me = r.Me; var g = r.G; var seen = r.Client.Game;
        float power = me.Stats.DmgMult * me.Stats.MinionDmgMult;
        Check(me.Weapon.Id == WeaponId.ImpCaller, "the DPS Summoner's third weapon is the Imp Caller (" + me.Weapon.Id + ")");
        // Plays `secs` with Fire and Alt as the functions say (by the time since it began); `each` runs after every tick.
        Action<float, Func<float, bool>, Func<float, bool>, Action> play = (secs, fire, alt, each) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                float t = f * dt;
                me.Pos = r.From; r.Queue.Clear();
                foreach (var e in g.Enemies.Values) e.FireT = 99f;
                var input = new PlayerInput { AimAt = r.Aim, Fire = fire != null && fire(t), WeaponAction = alt != null && alt(t) };
                foreach (var x in r.All) { x.Poll(); x.Game.FixedStep(dt, x == r.Host ? input : new PlayerInput()); }
                if (each != null) each();
            }
        };
        Action tap = () => play(0.26f, t => t < 0.05f, null, null);
        Func<List<Minion>> imps = () => g.Minions.Values.Where(m => m.Owner == me.Id && m.Kind == MinionKind.Imp).ToList();
        Func<int, int> doing = s => imps().Count(m => m.Stacks == s);
        Func<Enemy, float> took = e => e.MaxHp - e.Hp;
        Action fill = () => { r.Clear(); for (int f = 0; f < 900 && doing(Game.ImpWaiting) < 5; f++) { me.CompanionCd = Math.Min(me.CompanionCd, 0.05f); play(dt, null, null, null); } play(0.5f, null, null, null); };
        Func<float, float, float, bool> near = (a, b, by) => Math.Abs(a - b) <= by;

        play(6.5f, null, null, null);
        Check(doing(Game.ImpWaiting) == 5, "one a second, five imps wait by you (" + doing(Game.ImpWaiting) + ")");

        // --- a tap: thrown, on its back, biting ------------------------------------------------------------------------------
        var foe = r.Dummy(r.From + new V2(200f, 0f));
        r.Aim = foe.Pos;
        tap();
        Check(doing(Game.ImpThrown) == 1 && doing(Game.ImpWaiting) == 4, "a tap throws one imp");
        play(0.35f, null, null, null);
        float land = took(foe);
        Check(doing(Game.ImpClinging) == 1 && near(land, 10f * power, 3.1f * power), "it lands on the enemy for 10 (" + land.ToString("0.0") + ")");
        Check(seen.Minions.Values.Any(m => m.Stacks == Game.ImpClinging && m.LinkTo == foe.Id), "the other screen sees it cling there");
        float h0 = foe.Hp;
        play(2f, null, null, null);
        float bite = h0 - foe.Hp;
        Check(near(bite, 24f * power, 3.1f * power), "it bites for 12 a second (" + bite.ToString("0.0") + " in 2 s)");
        play(2f, null, null, null);
        Check(doing(Game.ImpClinging) == 0, "after 4 s it lets go");
        play(1f, null, null, null);
        Check(doing(Game.ImpWaiting) == 5, "and is home again");

        // --- staggering -------------------------------------------------------------------------------------------------------
        fill();
        foe = r.Dummy(r.From + new V2(220f, 0f), false);
        r.Aim = foe.Pos;
        var aimed = new List<float>();
        play(0.5f, t => t < 0.05f, null, null);
        play(2f, null, null, () => { if (foe.ClungT > 0f) aimed.Add(Math.Abs(MathX.WrapPi(foe.Facing - (me.Pos - foe.Pos).Angle))); });
        Check(aimed.Count > 60 && aimed.Max() > 2f, "an enemy with one on its back staggers about, looking anywhere but at you (off by up to " + (aimed.Count > 0 ? aimed.Max() : 0f).ToString("0.0") + " rad)");
        r.Clear();
        play(1.5f, null, null, null);

        // --- the snap ----------------------------------------------------------------------------------------------------------
        Func<int, float> snap = n =>
        {
            fill();
            foe = r.Dummy(r.From + new V2(200f, 0f));
            r.Aim = foe.Pos;
            for (int i = 0; i < n; i++) tap();
            play(0.35f, null, null, null);
            Check(doing(Game.ImpClinging) == n, n + " cling to it");
            float hp = 0f;
            int lit = 0;
            play(1.2f, t => t < 0.6f, null, () => { if (lit == 0) hp = foe.Hp; lit = Math.Max(lit, doing(Game.ImpLit)); });
            Check(lit == n, "held for 0.45 s, the snap lights all of them (" + lit + ")");
            return hp - foe.Hp;
        };
        float one = snap(1), three = snap(3);
        Check(near(one, 45f * power, 1f), "one goes off for 45 (" + one.ToString("0") + ")");
        Check(near(three, 45f * 3f * 1.5f * power, 2f), "three on one enemy: 45 each, +25% for each other one (" + three.ToString("0") + ")");
        Check(seen.Effects.Any(e => e.Kind == FxKind.ImpBurst), "the other screen sees them go off");

        // a heavy takes the damage but isn't thrown; a light one is
        fill();
        var spawn = (Func<EnemyType, V2, Enemy>)((type, at) => { var d = (Enemy)r.Spawn.Invoke(g, new object[] { type, at, 0f, 0, false }); d.MaxHp = d.Hp = 1e6f; d.SpawnT = 0f; d.Speed = 0f; return d; });
        foreach (var type in new[] { EnemyType.Gnomon, EnemyType.Grunt })
        {
            fill();
            foe = spawn(type, r.From + new V2(200f, 0f));
            r.Aim = foe.Pos;
            tap();
            play(0.35f, null, null, null);
            V2 was = foe.Pos;
            float top = 0f, h1 = foe.Hp;
            play(1.2f, t => t < 0.6f, null, () => top = Math.Max(top, foe.AirT));
            bool light = type == EnemyType.Grunt;
            Check(h1 - foe.Hp > 30f * power && (light ? top > 0f && foe.Pos.X > was.X + 15f : top == 0f && foe.Pos.CloserThan(was, 6f)), light ? "a light enemy is thrown" : "a heavy takes it but isn't thrown");
        }

        // nothing clinging: a hold throws one
        fill();
        foe = r.Dummy(r.From + new V2(200f, 0f));
        r.Aim = foe.Pos;
        play(0.5f, t => t < 0.47f, null, null);
        Check(doing(Game.ImpThrown) + doing(Game.ImpClinging) == 1, "held with none clinging, it throws one");

        // its enemy dies: onto the next
        fill();
        foe = r.Dummy(r.From + new V2(200f, 0f));
        var next = r.Dummy(r.From + new V2(280f, 60f));
        r.Aim = foe.Pos;
        tap();
        play(0.35f, null, null, null);
        g.Enemies.Remove(foe.Id);
        play(0.5f, null, null, null);
        Check(imps().Any(m => m.Stacks == Game.ImpClinging && m.LinkTo == next.Id), "when its enemy dies it jumps on another near by");

        // missed: home
        fill();
        r.Aim = r.From + new V2(250f, 0f);
        tap();
        play(0.5f, null, null, null);
        Check(doing(Game.ImpBack) == 1, "thrown at nothing, it comes home");
        play(1.5f, null, null, null);
        Check(doing(Game.ImpWaiting) == 5, "(and waits again)");

        // --- damage on one enemy --------------------------------------------------------------------------------------------------
        fill();
        foe = r.Dummy(r.From + new V2(160f, 0f));
        r.Aim = foe.Pos;
        float held = -1f;
        var ids = new HashSet<int>();
        play(30f, t => {
            if (held >= 0f) { held += dt; if (doing(Game.ImpClinging) == 0) held = -1f; return held >= 0f; }
            if (doing(Game.ImpClinging) >= 3 || doing(Game.ImpWaiting) == 0 && doing(Game.ImpClinging) > 1) held = 0f;
            return doing(Game.ImpWaiting) > 0 && MathX.Fmod(t, 0.2f) < 0.1f;
        }, null, () => { foe.Pos = r.Aim; foreach (var m in imps()) ids.Add(m.Id); });
        float dps = took(foe) / 30f / power;
        Console.WriteLine("  imp caller: {0:0} a second on one enemy over 30 s with {1} imps, snapping at three", dps, ids.Count);
        Check(dps > 75f && dps < 110f, "80 to 90 a second on one enemy (" + dps.ToString("0") + ")");

        // --- the Ring Dance ----------------------------------------------------------------------------------------------------------
        fill();
        r.Aim = r.From + new V2(200f, 0f);
        foe = r.Dummy(r.From + new V2(50f, 0f));
        foe.MaxHp = foe.Hp = 1e6f;
        var far = r.Dummy(r.From + new V2(0f, 200f));
        float hurt0 = 0f, hurt1 = 0f;
        V2 stay = foe.Pos;
        play(1.5f, null, t => true, () => { foe.Pos = stay; });
        Check(doing(Game.ImpDancing) == 5 && g.RingDancing(me) && seen.RingDancing(seen.Players[me.Id]), "held: the five dance round you, on the other screen too");
        Check(imps().All(m => near(m.Pos.DistanceTo(me.Pos), Game.RingDanceR, 2f)), "44 px from you");
        hurt0 = took(foe);
        // (held on from there: the rig's first press is over)
        var shot = typeof(Game).GetMethod("SpawnBullet", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        for (int i = 0; i < 6; i++) shot.Invoke(g, new object[] { Defs.SmallShot, r.From + V2.FromAngle(i * 1.05f + 0.5f) * 110f, V2.FromAngle(i * 1.05f + 0.5f) * -300f, 0f, 3f, 5f, -1, false, 0f });
        play(1f, null, t => true, () => { foe.Pos = stay; });
        hurt1 = took(foe);
        Check(g.Bullets.Values.Count(b => b.Owner < 0) == 0, "shots are batted away");
        Check(near(hurt1 - hurt0, 20f * power, 5.1f * power), "20 a second to what touches the ring (" + (hurt1 - hurt0).ToString("0.0") + ")");
        Check(took(far) < 30f * power, "(and none beyond, but for a batted shot)");
        float f0 = took(foe), f1 = took(far);
        play(0.6f, null, null, null);
        Check(doing(Game.ImpDancing) == 0 && doing(Game.ImpFlung) == 0, "let go: they fly off");
        float sum = took(foe) - f0 + took(far) - f1;
        Check(took(foe) > f0 && took(far) > f1 && sum >= 5 * 45f * power * 0.95f, "at both enemies, 45 each (" + sum.ToString("0") + " in all)");
        Check(g.SummonerAltCd(WeaponId.ImpCaller) > 0.85f, "the 8 s cooldown begins (" + g.SummonerAltCd(WeaponId.ImpCaller).ToString("0.00") + ")");
        play(2f, null, null, null);
        play(0.3f, null, t => true, null);
        Check(doing(Game.ImpDancing) == 0, "pressed again during it, nothing happens");
        play(7f, null, null, null);
        float danced = 0f;
        r.Clear();
        play(4f, null, t => true, () => { if (doing(Game.ImpDancing) > 0) danced += dt; });
        Check(near(danced, 3f, 0.15f), "held on, it ends by itself after 3 s (" + danced.ToString("0.0") + ")");
        Check(imps().Count(m => m.Stacks == Game.ImpWaiting || m.Stacks == Game.ImpBack) >= 5, "with nobody near, they come home unhurt");

        me.RingDanceReadyAt = 0f;
        foreach (var m in imps()) g.Minions.Remove(m.Id);
        r.HostAlt(WeaponAlt.RingDance, r.Aim);
        Check(me.RingDanceT == 0f && me.RingDanceReadyAt == 0f, "with no imp waiting, nothing happens and no cooldown is spent");
        fill();
        me.Weapon = Defs.Weapon(Role.Dps, Kit.Summoner, 1);
        r.HostAlt(WeaponAlt.RingDance, r.Aim);
        Check(me.RingDanceT == 0f, "with another weapon, the Ring Dance does nothing");

        // --- a bot ------------------------------------------------------------------------------------------------------------------
        me.Weapon = Defs.WeaponOf(WeaponId.ImpCaller);
        r.Clear();
        play(3f, null, null, null);
        g.Bot = true;
        for (int i = 0; i < 3; i++) r.Dummy(r.From + new V2(210f, -50f + 50f * i));
        int thrown = 0, snapped = 0;
        play(12f, null, null, () => { thrown = Math.Max(thrown, doing(Game.ImpClinging)); snapped = Math.Max(snapped, doing(Game.ImpLit)); });
        g.Bot = false;
        Check(thrown > 0 && snapped > 0, "a bot throws them and snaps (" + thrown + " clinging, " + snapped + " lit at most)");
        r.Host.Leave(""); r.Client.Leave("");
    }
}
