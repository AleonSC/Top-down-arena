using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The Warhammer (Core/Warhammer.cs): Hammer and Nail, and Batter Up.
static partial class Program
{
    static void WarhammerTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Hammer", Role.Tank, 0, 0, Kit.Knight);
        var client = JoinAs(port, false, "Friend", Role.Dps, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Check(me.Weapon.Id == WeaponId.Warhammer && !Game.ChargeWeapon(me.Weapon.Id), "the Tank Knight's Warhammer doesn't charge");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        V2 from = new V2(500f, 450f), far = from + new V2(400f, 0f);
        var dummies = new HashSet<int>();
        Func<float, float, EnemyType, Enemy> Dummy = (x, y, type) =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { type, from + new V2(x, y), 0f, 0, false });
            dummies.Add(d.Id);
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        var heard = new HashSet<Sfx>();
        bool pinned = true;
        Action each = null;
        Action<float, bool, bool> Step = (secs, fire, alt) =>
        {
            for (int f = 0; f < Math.Round(secs / dt); f++)
            {
                if (pinned)
                    me.Pos = from;
                queue.Clear();
                foreach (var id in g.Enemies.Keys.Where(id => !dummies.Contains(id)).ToList()) g.Enemies.Remove(id);
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = far, Fire = fire && f < 2, WeaponAction = alt && f < 3 } : new PlayerInput()); }
                foreach (var c in client.Game.Sounds) heard.Add(c.Sfx);
                if (each != null) each();
            }
        };
        Action Clear = () => { Step(1.2f, false, false); g.Enemies.Clear(); dummies.Clear(); g.Bullets.Clear(); me.FireCd = 0f; me.Combo &= ~7; me.ComboT = 0f; };
        Func<Enemy, float> Lost = e => e.MaxHp - e.Hp;
        float mult = me.Stats.DmgMult, full = me.Weapon.Damage * mult;
        Clear();

        // The chain, step by step
        var front = Dummy(90f, 0f, EnemyType.Grunt);
        var side = Dummy(30f, 90f, EnemyType.Grunt);
        var back = Dummy(-90f, 0f, EnemyType.Grunt);
        var rim = Dummy(Game.HammerCentre(me.Weapon.Reach) + Game.HammerRadius - 4f, 40f, EnemyType.Grunt);  // out of the swings' way, in the Slam's
        float before = 0f, high = 0f;
        each = () => high = Math.Max(high, Game.AirHeight(front));
        Step(Game.HamHitAt[0] - 0.05f, true, false);
        Check(TwinBladesMotion.StepOf(me.Combo) == 1 && Lost(front) == 0f, "the first press winds up the Sweep, nothing hurt yet");
        Check(client.Game.Effects.Any(e => e.Kind == FxKind.HammerSwing && Math.Round(e.Radius) == 11), "the other screen sees the step (id 1, step 1)");
        Step(0.1f, false, false);
        Check(Math.Abs(Lost(front) - full * Game.HamMult[0]) < 1f && Math.Abs(Lost(side) - Lost(front)) < 1f && Lost(back) == 0f, "the Sweep hits the whole front once for " + (full * Game.HamMult[0]).ToString("0") + ", not behind you (" + Lost(front).ToString("0.#") + ")");
        Check(Game.Airborne(front), "and trips them: off their feet");
        Step(Game.HamNext[0] - Game.HamHitAt[0] - 0.05f, false, false);
        float low = high;
        before = Lost(front); high = 0f;
        me.FireCd = 0f; Step(Game.HamHitAt[1] + 0.05f, true, false);
        Check(TwinBladesMotion.StepOf(me.Combo) == 2 && Lost(front) - before >= full * Game.HamMult[1] - 1f, "the second press is the Upswing (" + (Lost(front) - before).ToString("0.#") + ")");
        Step(Game.HamNext[1] - Game.HamHitAt[1] - 0.05f, false, false);
        Check(high > low + 15f && Game.Airborne(front), "it throws them up, higher than the trip did (" + low.ToString("0") + ", then " + high.ToString("0") + " px)");
        before = Lost(front);
        V2 rimAt = rim.Pos;
        float rimBefore = Lost(rim);
        me.FireCd = 0f; Step(Game.HamHitAt[2] - 0.05f, true, false);
        Check(TwinBladesMotion.StepOf(me.Combo) == 3 && Game.Airborne(front), "the third press is the Slam, and they're still up as it comes down");
        Step(0.1f, false, false);
        Check(Math.Abs(Lost(front) - before - full * Game.LaunchMult) < 1f, "it catches them in the air for 25% more (" + (Lost(front) - before).ToString("0.#") + ")");
        Step(0.1f, false, false);
        Check(!Game.Airborne(front) && front.StunT > 0f, "drives them into the floor, stunned");
        Check(Math.Abs(Lost(rim) - rimBefore - full) < 1f && Game.Airborne(rim) && rim.Pos.DistanceTo(from) > rimAt.DistanceTo(from) + 8f, "and throws out one who stood at the rim (" + (Lost(rim) - rimBefore).ToString("0.#") + ")");
        Check(heard.Contains(Sfx.HammerSwing) && heard.Contains(Sfx.HammerSlam) && heard.Contains(Sfx.KnuckleImpact) && heard.Contains(Sfx.KnuckleImpactHeavy), "each has its sound on the other screen");
        me.FireCd = 0f; Step(dt * 2f, true, false);
        Check(TwinBladesMotion.StepOf(me.Combo) == 1, "and the chain goes round to the Sweep");
        Step(Game.HamNext[0] + Game.HamChainWindow + 0.1f, false, false);
        me.FireCd = 0f; Step(dt * 2f, true, false);
        Check(TwinBladesMotion.StepOf(me.Combo) == 1, "a wait starts the chain over");

        // The parry takes back a blow still winding up
        Clear();
        front = Dummy(90f, 0f, EnemyType.Grunt);
        Step(dt * 2f, true, false);
        typeof(Game).GetMethod("ResetAttackChains", flags).Invoke(g, new object[] { me });
        Step(0.5f, false, false);
        Check(TwinBladesMotion.StepOf(me.Combo) == 0 && Lost(front) == 0f, "raising the parry starts the chain over, and the Sweep never lands");

        // Extra projectiles: aftershocks further out
        Clear();
        me.Stats.ExtraShots += 1;
        var beyond = Dummy(Game.HammerCentre(me.Weapon.Reach) + Game.HammerRadius + 30f, 0f, EnemyType.Brute);
        me.Combo = 2; me.ComboT = 1f; me.FireCd = 0f;
        Step(Game.HamHitAt[2] + Game.HamAfterGap + 0.1f, true, false);
        Check(Math.Abs(Lost(beyond) - full * Game.HamAfterMult) < 1f, "an extra projectile is an aftershock further out, at 60% (" + Lost(beyond).ToString("0.#") + ")");
        me.Stats.ExtraShots -= 1;

        // Batter Up
        Clear();
        each = null;
        front = Dummy(80f, 0f, EnemyType.Grunt);
        var second = Dummy(200f, 12f, EnemyType.Grunt);
        var third = Dummy(290f, -12f, EnemyType.Grunt);
        var wide = Dummy(200f, 120f, EnemyType.Grunt);
        V2 frontAt = front.Pos, secondAt = second.Pos;
        Step(Game.HamBatWind - 0.05f, false, true);
        Check(Lost(front) == 0f && me.HamBatCd > 0f && client.Game.Effects.Any(e => e.Kind == FxKind.HammerSwing && Math.Round(e.Radius) == 10 + Game.HamBat), "Alt winds Batter Up, on both screens");
        Step(0.1f, false, false);
        Check(Math.Abs(Lost(front) - full) < 1f && Lost(second) == 0f, "it knocks the nearest one for " + full.ToString("0") + " (" + Lost(front).ToString("0.#") + ")");
        Step(Game.HamBatTime + 0.1f, false, false);
        float flew = front.Pos.X - frontAt.X;
        Check(Math.Abs(flew - Game.HamBatFar) < 40f, "who flies off (" + flew.ToString("0") + " px)");
        Check(Math.Abs(Lost(second) - full * Game.HamBowlMult) < 1f && Math.Abs(Lost(third) - full * Game.HamBowlMult) < 1f && Lost(wide) == 0f, "through whoever is behind, " + (full * Game.HamBowlMult).ToString("0") + " each (" + Lost(second).ToString("0.#") + ", " + Lost(third).ToString("0.#") + ")");
        Check(Math.Abs(second.Pos.Y - secondAt.Y) > 15f && second.StunT > 0f && front.StunT > 0f, "thrown aside, everybody stunned");
        before = Lost(front) + Lost(second) + Lost(third);
        front.Pos = frontAt;
        Step(Game.HamBatWind + 0.2f, false, true);
        Check(Lost(front) + Lost(second) + Lost(third) == before, "not again until it's back");
        me.HamBatCd = 0f; typeof(Game).GetField("hamBatLocalCd", flags).SetValue(g, 0f);
        front.Hp = 1f; front.Pos = frontAt; front.KnockLeft = V2.Zero;
        Step(Game.HamBatWind + 0.15f, false, true);
        Check(g.Enemies.ContainsKey(front.Id), "one it kills flies on");
        Step(Game.HamBatTime + 0.2f, false, false);
        Check(!g.Enemies.ContainsKey(front.Id) || front.Hp <= 0f, "and dies where it comes down");

        // A Heavy takes it and stays; the parry gives it back
        Clear();
        me.HamBatCd = 0f; typeof(Game).GetField("hamBatLocalCd", flags).SetValue(g, 0f);
        var heavy = Dummy(80f, 0f, FirstEnemy(d => d.Heavy && !d.IsBoss && d.Speed > 0f));
        V2 heavyAt = heavy.Pos;
        Step(Game.HamBatWind + 0.4f, false, true);
        Check(Lost(heavy) > 0f && heavy.Pos.DistanceTo(heavyAt) < 5f, "a Heavy (" + heavy.Type + ") takes the blow and stays where it is (" + Lost(heavy).ToString("0") + ", " + heavy.Pos.DistanceTo(heavyAt).ToString("0") + " px)");
        me.HamBatCd = 0f; typeof(Game).GetField("hamBatLocalCd", flags).SetValue(g, 0f);
        Step(0.1f, false, true);
        typeof(Game).GetMethod("ResetAttackChains", flags).Invoke(g, new object[] { me });
        before = Lost(heavy);
        Step(0.6f, false, false);
        Check(Lost(heavy) == before && me.HamBatCd == 0f, "raising the parry drops the wind-up, and it's ready again");

        // Your own game steps in with each blow, up to them
        Clear();
        pinned = false;
        me.Pos = from;
        for (int i = 0; i < 3; i++) { me.FireCd = 0f; Step(Game.HamNext[i], true, false); }
        float moved = me.Pos.X - from.X, all = Game.HamStepIn[0] + Game.HamStepIn[1] + Game.HamStepIn[2];
        Check(Math.Abs(moved - all) < 12f, "the three steps carry you " + all.ToString("0") + " px in (" + moved.ToString("0") + ")");

        // The bot
        Clear();
        Dummy(70f, 0f, EnemyType.Grunt); Dummy(150f, 5f, EnemyType.Grunt); Dummy(220f, -5f, EnemyType.Grunt);
        me.Pos = from; me.Aim = 0f; typeof(Game).GetField("hamBatLocalCd", flags).SetValue(g, 0f);
        bool firing = false; V2 aimAt = far;
        var rule = Defs.WeaponOf(WeaponId.Warhammer).BotAlt;
        Check(rule != null && rule(g, new Game.AltView { Me = me, Near = 3 }, dt, false, ref firing, ref aimAt), "the bot bats a line of them");
    }
}
