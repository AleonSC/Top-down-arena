using System;
using System.Linq;
using System.Collections.Generic;
using Arena;

// The Wolf Whistle's moves (Assets/Scripts/Core/Weapons/Summoner/WolfWhistle.cs, MoonHowl.cs): Point and Pounce, and Moon Howl. The pack's size and health: WolfPack.cs here.
static partial class Program
{
    static void WolfWhistleTest(float dt)
    {
        Func<Enemy, float> took = e => e.MaxHp - e.Hp;
        var r = SumAltSetup(Role.Dps, 0, dt);
        var me = r.Me; var g = r.G; var o = me.Pack;
        Check(me.Weapon.Id == WeaponId.WolfWhistle, "the DPS Summoner's first weapon is the Wolf Whistle (" + me.Weapon.Id + ")");
        var fx = new HashSet<FxKind>();
        int seenMarks = 0;
        Action stand = () => { };
        // Plays `secs` with Fire as `fire` has it, the aim at r.Aim.
        Action<float, Func<float, bool>> play = (secs, fire) =>
        {
            for (int f = 0; f < Math.Round(secs / dt); f++)
            {
                me.Pos = r.From; r.Queue.Clear();
                foreach (var e in g.Enemies.Values) e.FireT = 99f;
                foreach (var x in r.All) { x.Poll(); x.Game.FixedStep(dt, x == r.Host ? new PlayerInput { AimAt = r.Aim, Fire = fire(f * dt) } : new PlayerInput()); }
                foreach (var v in r.Client.Game.Effects) fx.Add(v.Kind);
                seenMarks = Math.Max(seenMarks, r.Client.Game.PackMarks(r.Client.Game.Players[me.Id]).Count());
                stand();
            }
        };
        Func<float, bool> none = t => false, held = t => true;
        Func<List<Minion>> pack = () => g.Minions.Values.Where(m => m.Owner == me.Id && m.Kind == MinionKind.Wolf).ToList();
        play(1f, none);
        float one = me.Weapon.Damage * me.Stats.DmgMult;
        Func<float, float, bool> about = (v, want) => Math.Abs(v - want) < Math.Max(0.5f, want * 0.03f);
        Check(pack().Count == 1 && pack()[0].Pos.CloserThan(me.Pos, 80f), "one wolf, at your heel");

        // --- it never bites by itself
        r.Aim = r.From + new V2(200f, 0f);
        var near = r.Dummy(r.From + new V2(-60f, 40f));
        play(1.5f, none);
        Check(took(near) == 0f, "no wolf bites until you whistle, not even one standing beside it");

        // --- held on one: marks stack up; let go: a leap a mark
        V2 a0 = r.From + new V2(200f, 0f);
        var a = r.Dummy(a0);
        stand = () => { a.Pos = a0; a.KnockLeft = V2.Zero; near.Pos = r.From + new V2(-60f, 40f); };
        play(1.2f, held);
        Check(o.Marks.Count == Game.PackMax && o.MarksOn(a.Id) == Game.PackMax && o.MarksOn(near.Id) == 0, "held on one enemy, all " + Game.PackMax + " marks go on it (" + o.Marks.Count + ")");
        Check(seenMarks == Game.PackMax, "the other screen sees them (" + seenMarks + ")");
        Check(took(a) == 0f, "and nothing happens until you let go");
        play(0.45f, none);
        Check(about(took(a), one) && a.Def.Speed >= 0f, "let go: the wolf lands on it for " + one.ToString("0") + " (" + took(a).ToString("0.#") + ")");
        play(0.55f, none);
        Check(about(took(a), one * 2f), "one wolf works through the marks, a leap every " + Game.PounceEvery + " s (" + took(a).ToString("0.#") + ")");
        play(2f, none);
        Check(about(took(a), one * 5f) && o.Called == 0 && took(near) == 0f, "every mark is a bite, and only the marked are bitten (" + took(a).ToString("0.#") + ")");
        play(1f, none);
        Check(pack()[0].Pos.CloserThan(me.Pos, 80f), "then it comes back to your heel");

        // --- a sweep: one each, and a full pack lands together, and throws them
        g.ShowcaseWolves(me, 4);
        var spots = new[] { new V2(182f, -96f), new V2(238f, -30f), new V2(238f, 40f), new V2(180f, 98f) };
        a.Hp = 0f;
        stand = () => near.Pos = r.From + new V2(-60f, 40f);
        play(0.2f, none);
        var foes = spots.Select(q => r.Dummy(r.From + q)).ToList();
        for (int k = 0; k < foes.Count; k++)
        {
            r.Aim = foes[k].Pos;
            play(0.2f, held);
        }
        Check(foes.All(e => o.MarksOn(e.Id) == 1), "swept over four, each has one (" + string.Join(" ", foes.Select(e => o.MarksOn(e.Id).ToString()).ToArray()) + ")");
        var was = foes.Select(e => e.Pos).ToList();
        play(0.5f, none);
        Check(foes.All(e => about(took(e), one)), "let go: four wolves, one on each (" + string.Join(" ", foes.Select(e => took(e).ToString("0")).ToArray()) + ")");
        Check(Enumerable.Range(0, 4).All(k => foes[k].Pos.DistanceTo(was[k]) > 25f), "and each is knocked aside");

        // --- something heavy isn't thrown; a mark whose enemy has died goes to another close by
        foreach (var e in foes) e.Hp = 0f;
        play(0.8f, none);
        var big = (Enemy)r.Spawn.Invoke(g, new object[] { EnemyType.Thunderhead, r.From + new V2(220f, 0f), 0f, 0, false });
        big.MaxHp = big.Hp = 1e6f; big.SpawnT = 0f; big.Speed = 0f;
        bool heavy = big.Def.Heavy;
        V2 at = big.Pos;
        r.Aim = at;
        play(0.35f, held); play(0.6f, none);
        Check(heavy && about(took(big), one * 2f) && big.Pos.CloserThan(at, 3f) && big.AirT <= 0f, "a heavy takes the bites where it stands, two marks, two wolves (" + took(big).ToString("0") + ")");
        big.Hp = 0f;
        play(0.2f, none);
        var dies = r.Dummy(r.From + new V2(200f, 0f)); var next = r.Dummy(r.From + new V2(200f, 90f));
        r.Aim = dies.Pos;
        play(0.12f, held);
        Check(o.MarksOn(dies.Id) == 1 && o.MarksOn(next.Id) == 0, "one marked");
        play(2f * dt, none);
        dies.Hp = 0f;
        play(0.9f, none);
        Check(took(next) > 0f, "its enemy dead before the wolf lands, it goes for the next one");

        // --- the cards: Barrage a wolf and a mark, Multishot a starting wolf, also picked later
        int n0 = pack().Count;
        me.Stats.Fan = 1;
        play(0.1f, none);
        Check(pack().Count == n0 + 1 && Game.PackCap(me) == Game.PackMax + 1, "Barrage: one more wolf, and room for it (" + pack().Count + ")");
        me.Stats.ExtraShots = 1;
        play(0.1f, none);
        Check(pack().Count == n0 + 2, "Multishot, picked later: a wolf joins (" + pack().Count + ")");
        me.Stats.Fan = 0; me.Stats.ExtraShots = 0;

        // --- an empty pack
        foreach (var m in pack()) g.Minions.Remove(m.Id);
        play(Game.PackBack - 0.3f, none);
        int gone = pack().Count;
        play(0.5f, none);
        Check(gone == 0 && pack().Count == 1, "with every wolf fallen, one comes back after " + Game.PackBack + " s");

        // --- Moon Howl
        foreach (var e in g.Enemies.Values.ToList()) e.Hp = 0f;
        play(0.3f, none);
        g.ShowcaseWolves(me, 3);
        play(0.5f, none);
        var close = r.Dummy(r.From + new V2(120f, 0f)); var side = r.Dummy(r.From + new V2(-60f, 150f)); var farther = r.Dummy(r.From + new V2(330f, 0f));
        V2 c0 = close.Pos, s0 = side.Pos, f0 = farther.Pos;
        stand = () => { close.Pos = c0; side.Pos = s0; farther.Pos = f0; };
        r.Aim = close.Pos;
        r.HostAlt(WeaponAlt.Howl, close.Pos);
        play(0.35f, none);
        Check(close.StunT <= 0f && o.Howling, "Moon Howl: a breath in first");
        play(0.4f, none);
        Check(close.StunT > 0.4f && side.StunT > 0.4f && farther.StunT <= 0f, "then everyone within " + Game.MoonHowlRadius + " px is stunned, and nobody past it (" + close.StunT.ToString("0.00") + ", " + side.StunT.ToString("0.00") + ")");
        Check(took(close) == 0f, "it hurts nobody by itself");
        play(Game.MoonHunt - 0.75f + 0.5f, none);
        Check(me.MoonT > 0f && took(close) > 0f && took(side) > 0f, "then the pack hunts by itself (" + took(close).ToString("0") + ", " + took(side).ToString("0") + ")");
        float nip = Kits.Get(MinionKind.Wolf).Damage * Game.MoonBite * me.Stats.DmgMult;
        Check(about(took(close) % nip, 0f) || about(took(close) % nip, nip), "a bite of its own: " + nip.ToString("0") + ", half again as hard");
        // (a whistle in the moonlight)
        foreach (var e in new[] { side, farther }) e.Hp = 0f;
        float h0 = close.Hp;
        play(0.35f, held); play(0.45f, none);
        Check(h0 - close.Hp > one * Game.MoonBite, "a called leap in the moonlight is half again as hard too (" + (h0 - close.Hp).ToString("0") + ")");
        play(Game.MoonTime, none);
        h0 = close.Hp;
        play(1f, none);
        Check(me.MoonT <= 0f && close.Hp == h0, "the moon down, they heel again");
        r.HostAlt(WeaponAlt.Howl, close.Pos);
        play(0.1f, none);
        Check(!o.Howling, "ready again only after " + Game.MoonHowlCd + " s");
        play(Game.MoonHowlCd, none);
        r.HostAlt(WeaponAlt.Howl, close.Pos);
        play(0.1f, none);
        Check(o.Howling, "and then it is");
        foreach (var k in new[] { FxKind.WolfMark, FxKind.WolfCall, FxKind.WolfPounce, FxKind.MoonHowl })
            Check(fx.Contains(k), "the other screen gets " + k);

        // --- put away
        play(1.5f, none);
        Check(me.MoonT > 0f, "the moon is up");
        me.Weapon = Defs.WeaponOf(WeaponId.WispLantern);
        play(0.1f, none);
        Check(!o.Busy && me.MoonT <= 0f, "the whistle put away: no marks, no moon");
    }
}
