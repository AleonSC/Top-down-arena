using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Soldier DPS's fourth weapon, the Double Barrel (DoubleBarrel.cs).
static partial class Program
{
    /// Left then right barrel (9 pellets each, pierce 2), two shells then a break-open reload, no firing while it is open, damage falls off
    /// with distance, and the other screen sees the shells and the reload. Fire pressed as it snaps shut loads two shells that burn (your own
    /// game judges it), too early misses. Alt is Both Barrels: one cone, a slide back, a cooldown, then a fresh reload.
    static void DoubleBarrelTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Gunner", Role.Dps, 3, 0, Kit.Soldier);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Check(me.Weapon.Id == WeaponId.DoubleBarrel && Defs.WeaponCount(Role.Dps, Kit.Soldier) == 4, "the Soldier DPS's fourth key is the Double Barrel (" + me.Weapon.Id + ")");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        V2 from = new V2(400f, 450f);
        Func<V2, Enemy> Dummy = at =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        int pellets = 0;
        Action Ready = () => { me.DbUsed = me.DbBarrel = 0; me.DbReload = me.FireCd = me.DbAlt = me.DbAltCd = 0f; me.DbHot = 0; me.DbAsked = false; };
        Action<float, V2, bool, bool> Step = (secs, cursor, fire, alt) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                me.Pos = from; queue.Clear();
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = cursor, Fire = fire, WeaponAction = alt && f < 3 } : new PlayerInput()); }
                pellets += g.Bullets.Values.Count(b => b.Owner == 1 && b.Kind == Defs.DpsShot && b.Life0 - b.Life < dt * 1.5f);
            }
        };
        queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear();

        // one click: a barrel, then the other 0.32 s later, then the reload
        var near = Dummy(from + new V2(70f, 0f));
        V2 aimNear = near.Pos;
        Step(dt * 2f, aimNear, true, false);
        Check(me.DbUsed == 1 && me.DbBarrel == 1 && pellets == Game.DbPellets, "the first click fires the left barrel: 9 pellets, one shell spent, the right is next (used " + me.DbUsed + ", pellets " + pellets + ")");
        Check(near.Hp < near.MaxHp, "the pellets hit");
        Step(0.2f, aimNear, true, false);
        Check(me.DbUsed == 1, "the next barrel waits out the 0.32 s between shots");
        Step(0.2f, aimNear, true, false);
        Check(me.DbUsed >= 2 && me.DbReload > 0f, "the second barrel fires and the gun breaks open to reload (reload " + me.DbReload.ToString("0.00") + ")");
        int before = pellets;
        Step(0.4f, aimNear, true, false);
        Check(pellets == before && me.DbReload > 0f, "nothing fires while it is open");
        Check(client.Game.Players[1].DbReload > 0f && client.Game.Players[1].DbUsed == me.DbUsed, "the other screen sees the reload");
        Step(0.75f, aimNear, true, false);
        Check(me.DbUsed <= 1 && pellets > before, "it closes loaded and fires again");

        // damage falls off with distance: the same volley on a near and a far dummy
        Check(Math.Abs(Game.DbFalloff(100f) - 1f) < 1e-4f && Math.Abs(Game.DbFalloff(400f) - Game.DbMinMult) < 1e-4f && Game.DbFalloff(270f) < 0.8f && Game.DbFalloff(270f) > 0.5f, "the falloff is full to 140 px and 35% at 400 px");
        Step(1.5f, aimNear, false, false);  // (let it reload)
        g.Enemies.Clear(); g.Bullets.Clear(); Ready();
        var nearD = Dummy(from + new V2(70f, 0f));
        Step(dt * 2f, nearD.Pos, true, false);
        float nearLoss = nearD.MaxHp - nearD.Hp;
        Step(0.6f, nearD.Pos, false, false);
        g.Enemies.Clear(); g.Bullets.Clear(); Ready();
        var far = Dummy(from + new V2(370f, 0f));
        for (int i = 0; i < 4; i++)  // (a few volleys: some pellets miss at range)
        {
            Ready();
            Step(dt * 2f, far.Pos, true, false);
            Step(0.3f, far.Pos, false, false);
        }
        float farLoss = (far.MaxHp - far.Hp) / 4f;
        Check(nearLoss > 40f && farLoss > 0f && nearLoss > farLoss * 2f, "a volley at 70 px does far more than one at 370 px (" + nearLoss.ToString("0") + " vs " + farLoss.ToString("0") + ")");

        // pierce: the second enemy in a line is hit too
        g.Enemies.Clear(); g.Bullets.Clear(); Ready();
        var a = Dummy(from + new V2(60f, 0f)); var b2 = Dummy(from + new V2(120f, 0f));
        Step(dt * 2f, b2.Pos, true, false);
        Step(0.3f, b2.Pos, false, false);
        Check(a.Hp < a.MaxHp && b2.Hp < b2.MaxHp, "pellets pass through the first enemy to the one behind it");

        // Snap Shut: Fire let go and pressed again right as the gun closes
        Action<Session, bool> Trigger = (who, fire) =>  // one tick, `who` on the trigger
        {
            me.Pos = from; queue.Clear();
            foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == who ? new PlayerInput { AimAt = from + new V2(70f, 0f), Fire = fire } : new PlayerInput()); }
        };
        Func<Session, Player, float, int> SnapAt = (who, gun, at) =>  // empties the gun, presses `at` of the way through the reload it sees; the hot shells it had left once the first had gone
        {
            me.Stats = g.Players[2].Stats = new Stats();
            foreach (var x in s) x.Game.Me.FireCd = 0f;
            for (int i = 0; i < 400 && gun.DbReload <= 0f; i++) Trigger(who, true);
            for (int i = 0; i < 6; i++) Trigger(who, false);
            for (int i = 0; i < 400 && who.Game.DbSeen >= 0f && who.Game.DbSeen < at; i++) Trigger(who, false);
            int hot = 0;
            for (int i = 0; i < 20; i++) { Trigger(who, i < 3); hot = Math.Max(hot, gun.DbHot); }
            return hot;
        };
        g.Enemies.Clear(); g.Bullets.Clear(); Ready();
        var burnt = Dummy(from + new V2(70f, 0f));
        int hotShells = SnapAt(host, me, Game.DbSnapAt);
        Check(hotShells == 1 && me.DbUsed == 1 && me.DbReload <= 0f, "Fire pressed on the snap loads two dragon's breath shells and fires at once (left " + hotShells + ", spent " + me.DbUsed + ")");
        Check(burnt.BurnT > 0f && burnt.BurnDps >= Game.DbBurnDps && burnt.BurnBy == 1, "its pellets burn what they hit");
        Check(client.Game.Effects.Any(fx => fx.Kind == FxKind.DragonBreath && (int)fx.Radius == 1), "the other screen sees the fire");
        for (int i = 0; i < 90; i++) Trigger(host, i % 2 == 0);
        Check(me.DbHot == 0, "mashing Fire never lands it: the first press in the reload was too early");
        g.Bullets.Clear(); Ready(); for (int i = 0; i < 5; i++) Trigger(host, false);
        Check(SnapAt(host, me, 0.45f) == 0, "a press too early gives nothing");
        for (int i = 0; i < 90; i++) Trigger(host, false);
        Ready(); g.Bullets.Clear(); float held0 = burnt.BurnT = 0f;
        for (int i = 0; i < 180; i++) { Trigger(host, true); held0 = Math.Max(held0, me.DbHot); }
        Check(held0 == 0f, "holding Fire just reloads");
        float early, late;
        Game.DbWindow(me, out early, out late);
        Check(Math.Abs(early - 0.64f) < 1e-3f && Math.Abs(late - 0.9f) < 1e-3f, "the window is 0.10 s before the snap to 0.16 s after it");

        // what it is worth, right up close: every reload snapped against none
        Func<bool, float> Dps = timed =>
        {
            Ready(); g.Bullets.Clear(); burnt.BurnT = 0f;
            float hp = burnt.Hp;
            bool down = false;
            for (int i = 0; i < 1200; i++)
            {
                float u = host.Game.DbSeen;
                down = !timed || u < 0f || u >= Game.DbSnapAt;  // (let go of while it loads)
                Trigger(host, down);
            }
            return (hp - burnt.Hp) / (1200f * dt);
        };
        float plain = Dps(false), beat = Dps(true);
        Check(beat > plain * 1.25f && beat < plain * 1.6f, "snapping every reload is worth a quarter to a half more (" + plain.ToString("0") + " and " + beat.ToString("0") + " a second)");

        // the same over the network: a guest's own screen judges it
        Step(1.5f, aimNear, false, false);
        var guest = g.Players[2];
        guest.Weapon = client.Game.Me.Weapon = me.Weapon;
        int guestHot = SnapAt(client, guest, Game.DbSnapAt + 0.05f);
        Check(guestHot == 1, "a guest's press on the snap counts too (left " + guestHot + ")");

        // Alt: Both Barrels, mid-reload too
        for (int i = 0; i < 120; i++) Trigger(host, false);
        g.Enemies.Clear(); g.Bullets.Clear(); Ready(); pellets = 0;
        var close = Dummy(from + new V2(80f, 0f)); var end = Dummy(from + new V2(290f, 0f)); var behind = Dummy(from + new V2(-80f, 0f));
        var light = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, from + new V2(90f, 30f), 0f, 0, false });
        light.MaxHp = light.Hp = 1e6f; light.Speed = 0f; light.FireT = 99f; light.SpawnT = 0f;
        me.DbUsed = 2; me.DbReload = 0.6f;
        V2 ahead = from + new V2(300f, 0f), lightAt = light.Pos;
        float slid = 0f; bool stunned = false;
        for (int f = 0; f < (int)(Game.DbBothTime / dt) + 2; f++)
        {
            queue.Clear();
            if (f == 0) me.Pos = from;
            foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = ahead, WeaponAction = f < 3, Move = new V2(0f, 1f) } : new PlayerInput()); }
            if (f == 5) Check(me.DbReload <= 0f && me.DbAlt > 0f && close.Hp == close.MaxHp && me.Pos.DistanceTo(from) < 8f, "Alt works mid-reload: feet planted, nothing hit yet (reload " + me.DbReload.ToString("0.00") + ", at " + me.Pos.DistanceTo(from).ToString("0.0") + ")");
            slid = from.X - me.Pos.X; stunned |= light.StunT > 0f;
        }
        float hitClose = close.MaxHp - close.Hp, hitEnd = end.MaxHp - end.Hp;
        Check(hitClose > hitEnd * 1.8f && hitClose > 110f && hitEnd > 40f && behind.Hp == behind.MaxHp, "one blast in a cone, hardest up close, nothing behind (" + hitClose.ToString("0") + ", " + hitEnd.ToString("0") + ")");
        Check(light.Pos.DistanceTo(lightAt) > 50f && stunned, "light enemies are thrown and stunned (" + light.Pos.DistanceTo(lightAt).ToString("0") + " px)");
        Check(slid > 75f && slid < 110f, "it slides you back about 92 px (" + slid.ToString("0") + ")");
        Check(client.Game.Effects.Any(fx => fx.Kind == FxKind.BothBarrels && (int)fx.Radius == 1), "the other screen sees the blast");
        Step(0.2f, ahead, false, false);
        Check(me.DbReload > 0f && client.Game.Players[1].DbAltCd > 3f, "a fresh reload follows, and the cooldown shows on every screen");
        float hpThen = close.Hp;
        Step(1f, ahead, false, true);
        Check(close.Hp == hpThen && me.DbAlt <= 0f, "it can't be used again for 5 s");
    }
}
