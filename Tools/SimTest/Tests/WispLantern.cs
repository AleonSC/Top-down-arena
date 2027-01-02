using System;
using System.Linq;
using System.Collections.Generic;
using Arena;

// The Wisp Lantern (Assets/Scripts/Core/Weapons/Summoner/WispLantern.cs, LockUp.cs): Flick, Cross, Haunt twice, Tear out; the Alt, Lock-Up.
static partial class Program
{
    static void WispLanternTest(float dt)
    {
        Func<Enemy, float> took = e => e.MaxHp - e.Hp;
        var r = SumAltSetup(Role.Dps, 1, dt);
        var me = r.Me; var g = r.G; var o = me.Wisps;
        Check(me.Weapon.Id == WeaponId.WispLantern, "the DPS Summoner's second weapon is the Wisp Lantern (" + me.Weapon.Id + ")");
        var seen = new HashSet<FxKind>();
        // Plays `secs` with Fire as `fire` has it, the aim at r.Aim.
        Action<float, Func<float, bool>> play = (secs, fire) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                me.Pos = r.From; r.Queue.Clear();
                foreach (var e in g.Enemies.Values) e.FireT = 99f;
                foreach (var x in r.All) { x.Poll(); x.Game.FixedStep(dt, x == r.Host ? new PlayerInput { AimAt = r.Aim, Fire = fire(f * dt) } : new PlayerInput()); }
                foreach (var fx in r.Client.Game.Effects) seen.Add(fx.Kind);
            }
        };
        Func<float, bool> none = t => false, tap = t => t < 0.05f;
        Func<int> wisps = () => g.Minions.Values.Count(m => m.Owner == me.Id && m.Kind == MinionKind.Wisp);
        play(1.5f, none);
        Check(wisps() == 3, "three wisps orbit you (" + wisps() + ")");
        float one = me.Weapon.Damage * me.Stats.DmgMult;
        Func<float, float, bool> about = (v, want) => Math.Abs(v - want) < Math.Max(0.5f, want * 0.03f);

        // --- the chain, a tap a step
        V2 a0 = r.Aim - new V2(20f, 0f), b0 = r.Aim + new V2(30f, 70f);
        var a = r.Dummy(a0); var b = r.Dummy(b0); var far = r.Dummy(r.From + new V2(-250f, 0f));
        Action stand = () => { a.Pos = a0; b.Pos = b0; };
        play(0.62f, tap);
        Check(about(took(a), one) && about(took(b), one) && o.Step == Game.WispCross, "Flick: one wisp through the enemy at your cursor and the one near it, 30 each (" + took(a).ToString("0.#") + ", " + took(b).ToString("0.#") + ")");
        float ha = a.Hp, hb = b.Hp;
        stand();
        play(0.52f, tap);
        Check(about(ha - a.Hp, one * 26f / 30f) && about(hb - b.Hp, one * 26f / 30f) && o.Step == Game.WispHauntOne, "Cross: two, one into each, 26 each (" + (ha - a.Hp).ToString("0.#") + ", " + (hb - b.Hp).ToString("0.#") + ")");
        ha = a.Hp; hb = b.Hp;
        stand();
        play(0.62f, tap);
        float bite = ha - a.Hp;
        Check(o.Haunting == 1 && bite > one * 0.4f && bite < one * 0.9f && b.Hp == hb, "Haunt: one goes into the enemy and burns it (" + bite.ToString("0.#") + " so far), the other left alone");
        stand();
        play(0.55f, tap);
        Check(o.Haunting == 3 && b.Hp < hb && o.Step == Game.WispTearOut, "Haunt again: two more, into the one without (" + o.Haunting + " in)");
        ha = a.Hp; hb = b.Hp;
        stand();
        play(0.3f, tap);
        Check(a.AirT > 0f && b.AirT > 0f && a.StunT > 0f, "Tear out: both lifted on the line first");
        play(0.3f, none);
        float ta = ha - a.Hp, tb = hb - b.Hp;
        Check(ta > one * 2.3f && tb > ta && o.Haunting == 0, "then torn out of both, harder out of the one with two in it (" + ta.ToString("0.#") + ", " + tb.ToString("0.#") + ")");
        Check(a.Pos.X < a0.X - 10f, "and hauled toward you (" + (a0.X - a.Pos.X).ToString("0") + " px)");
        play(0.5f, none);
        Check(took(far) == 0f, "an enemy behind you is never touched");
        Check(o.Step == Game.WispFlick && wisps() == 3, "the chain is round, and the wisps are with you");
        foreach (var k in new[] { FxKind.WispStep, FxKind.WispFlight, FxKind.WispHaunt, FxKind.WispHome, FxKind.WispTear })
            Check(seen.Contains(k), "the other screen gets " + k);

        // --- held, and left alone
        var steps = new List<int>();
        int last = -1;
        stand();
        for (int f = 0; f < 3.7f / dt; f++)
        {
            stand();
            play(dt * 0.5f, t => true);
            if (o.Swing != last && o.Swing >= 0) steps.Add(o.Swing);
            last = o.Swing;
        }
        Check(steps.Take(6).SequenceEqual(new[] { 0, 1, 2, 3, 4, 0 }), "Fire held plays the five and starts over (" + string.Join(" ", steps) + ")");
        play(1f, none);
        r.Clear();
        play(3f, none);
        Check(o.Step == Game.WispFlick && !o.Busy, "left alone, it starts over");
        play(0.62f, tap); play(1.3f, none);
        Check(o.Step == Game.WispFlick, "a second of nothing takes it back to Flick");

        // --- nobody to tear them out of; a haunted enemy dying; staying their time
        o.Step = Game.WispTearOut;
        play(0.02f, t => true);
        Check(o.Swing == Game.WispFlick, "with no wisp in anyone, Tear out is passed over");
        play(1.5f, none);
        a = r.Dummy(a0); b = r.Dummy(b0);
        o.Step = Game.WispHauntOne;
        play(0.5f, tap);
        hb = b.Hp;
        g.Enemies.Remove(a.Id);
        play(0.5f, none);
        Check(o.Haunting == 1 && b.Hp < hb, "a haunted enemy gone: its wisp goes on into the next");
        play(3.2f, none);
        float done = b.Hp;
        play(0.5f, none);
        Check(o.Haunting == 0 && b.Hp == done, "and comes home after 3 s in it");

        r.Clear();
        a = r.Dummy(a0); b = r.Dummy(b0); var c = r.Dummy(r.Aim + new V2(40f, -60f));
        o.Step = Game.WispHauntOne;
        play(0.62f, tap); play(0.55f, tap);
        Check(took(a) > 0f && took(b) > 0f && took(c) > 0f, "three enemies: a wisp in each");
        play(3.5f, none);

        // --- the parry, and more wisps
        r.Clear();
        o.Step = Game.WispFlick;
        play(0.05f, t => true);
        Check(o.Swing == Game.WispFlick, "a step is being wound up");
        typeof(Game).GetMethod("ResetWispStep", NonPub).Invoke(g, new object[] { me });
        play(0.3f, none);
        Check(o.Swing < 0 && o.Step == Game.WispFlick, "a parry drops it, and the chain keeps its place");
        me.Stats.ExtraShots = 2;
        play(6f, none);
        int many = wisps();
        a = r.Dummy(a0); b = r.Dummy(b0);
        o.Step = Game.WispFlick;
        play(0.62f, tap);
        Check(many == 5 && about(took(a) + took(b), one * 3f), "two extra projectiles: five wisps, three of them in a Flick (" + many + ", " + (took(a) + took(b)).ToString("0.#") + ")");
        me.Stats.ExtraShots = 0;
        r.Clear();
        play(2f, none);
    }

    static void LockUpTest(float dt)
    {
        Func<Enemy, float> took = e => e.MaxHp - e.Hp;
        var r = SumAltSetup(Role.Dps, 1, dt);
        var me = r.Me;
        r.Step(1.5f);
        var inside = r.Dummy(r.Aim + new V2(50f, 30f)); var ring = r.Dummy(r.Aim + new V2(-100f, 0f)); var off = r.Dummy(r.Aim + new V2(0f, 190f));
        V2 in0 = inside.Pos;
        int t0 = r.ClientFx(FxKind.LockUp);
        r.Step(dt * 3f, true);
        Check(me.LockUpReadyAt > 0f && me.Wisps.GoneT > 0f && r.Host.Game.LockUpLocalCd > 8f, "Alt throws the lantern: out of your hand, 9 s until the next");
        r.Step(0.3f);
        Check(took(inside) == 0f && r.ClientFx(FxKind.LockUp) > t0, "it's in the air for a moment, and the other screen sees it");
        r.Step(0.6f);
        float burnt = took(inside);
        Check(inside.Pos.DistanceTo(r.Aim) < in0.DistanceTo(r.Aim) * 0.7f && inside.StunT > 0f, "down: who's under it is dragged in and held (" + inside.Pos.DistanceTo(r.Aim).ToString("0") + " px from " + in0.DistanceTo(r.Aim).ToString("0") + ")");
        Check(burnt > 5f && took(ring) == 0f, "and burns (" + burnt.ToString("0.#") + "), nobody outside it does");
        me.Wisps.Want = true;
        r.Step(0.45f);
        float burn = Game.LockUpBurn * me.Stats.DmgMult;
        Check(Math.Abs(took(inside) - burn) < burn * 0.05f && me.Wisps.Swing < 0, "60 in all, and no Fire while it's away (" + took(inside).ToString("0.#") + ")");
        r.Step(0.3f);
        float blow = Game.LockUpDmg * me.Stats.DmgMult;
        Check(took(inside) >= burn + blow * 0.95f && Math.Abs(took(ring) - blow) < blow * 0.3f && took(off) == 0f, "it blows open: 50 within 115 px (" + took(inside).ToString("0.#") + ", " + took(ring).ToString("0.#") + ", off " + took(off).ToString("0.#") + ")");
        Check(inside.AirT > 0f && inside.Pos.DistanceTo(r.Aim) > 60f, "thrown out and up (" + inside.Pos.DistanceTo(r.Aim).ToString("0") + " px)");
        r.Step(0.6f);
        Check(me.Wisps.GoneT <= 0f, "the lantern is back in your hand");
        float ready = me.LockUpReadyAt;
        r.HostAlt(WeaponAlt.LockUp, r.Aim);
        Check(me.LockUpReadyAt == ready && me.Wisps.GoneT <= 0f, "a second press during the cooldown does nothing");
        me.LockUpReadyAt = 0f;
        me.Weapon = Defs.Weapon(Role.Dps, Kit.Summoner, 2);
        r.HostAlt(WeaponAlt.LockUp, r.Aim);
        Check(me.LockUpReadyAt == 0f, "with another weapon, Lock-Up does nothing");
    }
}
