using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The Flamethrower and its variants as held streams (FlameStream.cs), played by the joining player so the taps and the
// Alt go over the network.
static partial class Program
{
    /// Holding Fire runs a stream to the cursor (no bullets): it hits what it touches and stops short of what's past the
    /// cursor; the cone locks where you aimed and holds the stream inside it; a tap sends one wave and no stream; Alt
    /// breaks the stream into a ball that follows the cursor, hurts what it touches and bursts when you let go (then the
    /// weapon relights after 1.2 s), or on its own when it wears out; the other screen sees the stream and the ball; the
    /// Water Gun's tip splashes wet and the Gale Gun's fan reaches far wider than the fire.
    static void FlameStreamTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Host", Role.Tank, 0, 0, Kit.Soldier);
        var client = JoinAs(port, false, "Pyro", Role.Tank, 0, 0, Kit.Elementalist);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[2];
        var mine = client.Game.Players[2];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Check(me.Weapon.Id == WeaponId.Flamethrower, "the joining Elementalist Tank holds the Flamethrower (" + me.Weapon.Id + ")");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        V2 from = new V2(500f, 450f), mateAt = new V2(200f, 800f);
        var keep = new Dictionary<Enemy, V2>();
        Func<V2, Enemy> Dummy = at =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            keep[d] = at;
            return d;
        };
        Action Clear = () => { queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear(); keep.Clear(); };
        int waves = 0, bursts = 0;
        var seenShots = new HashSet<int>();
        var counted = new HashSet<Effect>();
        bool streamSeen = false;
        Action<float, V2, bool, bool> Step = (secs, aim, fire, alt) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                me.Pos = from; mine.Pos = from; g.Players[1].Pos = mateAt; queue.Clear();
                foreach (var kv in keep) { kv.Key.Pos = kv.Value; kv.Key.FrozenT = 0f; }
                foreach (var x in s)
                {
                    x.Poll();
                    var input = x == client ? new PlayerInput { AimAt = aim, Fire = fire, WeaponAction = alt && f < 3 } : new PlayerInput { AimAt = mateAt + new V2(0f, 100f) };
                    x.Game.FixedStep(dt, input);
                }
                foreach (var bl in g.Bullets.Values)
                    if (bl.Owner == 2 && seenShots.Add(bl.Id) && Game.IsFtWave(bl.Kind))
                        waves++;
                foreach (var fx in g.Effects)
                    if (counted.Add(fx) && fx.Kind == FxKind.FtBurst)
                        bursts++;
                streamSeen |= me.FtOn;
            }
        };
        Func<Enemy, float> Hurt = e => 1e6f - e.Hp;
        Clear();
        Step(0.3f, from + new V2(150f, 0f), false, false);

        // The stream: to the cursor, no bullets, hits what it touches, not what's past the cursor.
        var near = Dummy(from + new V2(100f, 0f));
        var past = Dummy(from + new V2(320f, 0f));
        seenShots.Clear(); waves = 0;
        Step(0.8f, from + new V2(150f, 0f), true, false);
        Check(me.FtOn && mine.FtOn, "holding Fire runs the stream, and the other screen sees it");
        Check(Math.Abs(me.FtChain[Game.FtSegs].DistanceTo(from + new V2(150f, 0f))) < 6f, "it ends on the cursor (" + me.FtChain[Game.FtSegs].DistanceTo(from + new V2(150f, 0f)).ToString("0") + " px off)");
        Check(!g.Bullets.Values.Any(b => b.Owner == 2), "a held stream fires no bullets");
        Check(Hurt(near) > 30f && near.BurnT > 0f, "it burns what it touches (" + Hurt(near).ToString("0") + ")");
        Check(past.Hp >= 1e6f, "it stops at the cursor: an enemy past it is untouched");
        Check(waves == 0, "holding sends no wave");
        // reach: the cursor far away, the stream stops at its reach
        Step(0.5f, from + new V2(900f, 0f), true, false);
        float reach = g.FtReach(me);
        Check(Math.Abs(me.FtLen - reach) < 5f && Math.Abs(reach - 240f) < 1f, "with the cursor far off it reaches 240 px (" + me.FtLen.ToString("0") + ")");
        Check(past.Hp >= 1e6f, "an enemy 320 px out is past its reach");

        // The cone: it locked to where you aimed; the cursor straight up holds it 70 degrees off.
        Step(0.3f, from + new V2(0f, -200f), true, false);
        var up = Dummy(from + new V2(0f, -150f));
        var side = Dummy(from + V2.FromAngle(-70f * MathX.Pi / 180f) * 150f);
        Step(0.6f, from + new V2(0f, -200f), true, false);
        Check(Math.Abs(me.FtFacing) < 0.05f, "the cone's middle is where you aimed as it lit (" + me.FtFacing.ToString("0.00") + ")");
        Check(up.Hp >= 1e6f && side.Hp < 1e6f, "dragged past the cone's edge, the stream stays on the edge (straight up untouched, 70 degrees hit)");
        Step(0.3f, from, false, false);
        Check(!me.FtOn, "letting go puts the stream away");

        // A tap: one wave, no stream.
        Clear();
        var inLine = Dummy(from + new V2(150f, 0f));
        Step(0.5f, from + new V2(200f, 0f), false, false);
        seenShots.Clear(); waves = 0; streamSeen = false;
        Step(4 * dt, from + new V2(200f, 0f), true, false);
        Step(0.6f, from + new V2(200f, 0f), false, false);
        Check(waves == 1, "a tap sends one wave (" + waves + ")");
        Check(!streamSeen, "a tap shows no stream");
        Check(inLine.Hp < 1e6f && inLine.BurnT > 0f, "the fire wave burns what it meets (" + Hurt(inLine).ToString("0") + ")");
        Check(Math.Abs(Hurt(inLine) - 8f) < 3f, "for about 8 (" + Hurt(inLine).ToString("0.0") + ")");
        for (int k = 0; k < 3; k++)
        {
            Step(4 * dt, from + new V2(200f, 0f), true, false);
            Step(0.3f, from + new V2(200f, 0f), false, false);
        }
        Check(waves == 4, "every tap sends one (" + waves + " after 4 taps)");

        // Alt: the ball.
        Clear();
        V2 spot = from + new V2(150f, -170f);
        var target = Dummy(spot);
        var nearby = Dummy(spot + new V2(55f, 0f));
        var away = Dummy(from + new V2(-300f, 0f));
        Step(0.5f, from + new V2(150f, 0f), true, false);
        bursts = 0;
        Step(0.1f, from + new V2(150f, 0f), true, true);
        Check(me.FtBallOn && !me.FtOn, "Alt breaks the stream off into a ball");
        Step(0.1f, spot, true, false);
        Check(mine.FtBallOn, "the other screen sees the ball");
        Step(0.6f, spot, true, false);
        Check(me.FtBallPos.DistanceTo(spot) < 20f, "the ball follows the cursor (" + me.FtBallPos.DistanceTo(spot).ToString("0") + " px off)");
        Check(target.Hp < 1e6f && target.BurnT > 0f, "it burns what it touches (" + Hurt(target).ToString("0") + ")");
        Check(me.FtBall < 100 && me.FtBall > 0, "it wears down (" + me.FtBall + " left)");
        float before = Hurt(nearby);
        Step(0.1f, spot, false, false);
        Check(!me.FtBallOn && bursts == 1, "letting go bursts it (" + bursts + ")");
        Check(Hurt(nearby) - before >= 15f && away.Hp >= 1e6f, "the burst hits what's near it (" + (Hurt(nearby) - before).ToString("0") + ") and nothing far off");
        Check(Math.Abs(me.FtCool - (Game.FtRelight - 0.1f)) < 0.1f, "then the weapon relights after 1.2 s (" + me.FtCool.ToString("0.00") + " left)");
        Step(0.5f, from + new V2(150f, 0f), true, false);
        Check(!me.FtOn, "no stream while it relights");
        Step(0.9f, from + new V2(150f, 0f), true, false);
        Check(me.FtOn, "after it, the stream lights again");
        // worn out: it bursts on its own while you hold
        Clear();
        Step(0.1f, from + new V2(150f, 0f), true, true);
        bursts = 0;
        Step(3f, from + new V2(150f, -150f), true, false);
        Check(me.FtBallOn, "a ball touching nothing lasts 3 s");
        Step(0.6f, from + new V2(150f, -150f), true, false);
        Check(!me.FtBallOn && bursts == 1, "then it wears out and bursts while you still hold (" + bursts + ")");
        Step(1.4f, from, false, false);

        // The Water Gun: the tip splashes wet; the Gale Gun's fan is far wider than the fire's.
        Clear();
        me.Weapon = mine.Weapon = Defs.WeaponOf(WeaponId.WaterGun);
        V2 tip = from + new V2(200f, 0f);
        var atTip = Dummy(tip + new V2(0f, 30f));
        Step(0.8f, tip, true, false);
        Check(atTip.WetT > 0f && atTip.BurnT <= 0f, "the Water Gun's splash at the tip soaks an enemy beside it, and burns nothing");
        Step(0.3f, from, false, false);
        Func<WeaponId, float> wideHit = id =>
        {
            Clear();
            me.Weapon = mine.Weapon = Defs.WeaponOf(id);
            var off = Dummy(from + new V2(190f, 60f));
            Step(0.6f, from + new V2(220f, 0f), true, false);
            Step(0.3f, from, false, false);
            return Hurt(off);
        };
        float fireOff = wideHit(WeaponId.Flamethrower), galeOff = wideHit(WeaponId.GaleGun);
        Check(fireOff == 0f && galeOff > 0f, "the Gale Gun's fan catches an enemy 60 px off its line that the fire misses (" + galeOff.ToString("0") + ")");
        Console.WriteLine("  flame stream: near {0:0} in 0.8 s; wave {1:0.0}; reach {2:0}; gale off-line {3:0}", Hurt(near), Hurt(inLine), reach, galeOff);
        host.Leave("");
        FlameStreamBotTest(dt);
    }

    /// The smart bot with the Flamethrower: taps waves at a lone enemy, holds the stream on a pack and breaks it into a
    /// ball there, which it holds (drags) and lets burst.
    static void FlameStreamBotTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var (s, g, bot) = BotWeaponSetup(dt, BotSkill.Expert, Role.Tank, 0, Kit.Elementalist);
        Check(bot.Weapon.Id == WeaponId.Flamethrower, "the bot holds the Flamethrower");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        V2 center = new V2(Game.Width / 2f, Game.Height / 2f);
        var keep = new Dictionary<Enemy, V2>();
        Func<V2, Enemy> Dummy = at =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            keep[d] = at;
            return d;
        };
        int waves = 0, balls = 0, bursts = 0, streamTicks = 0;
        bool wasBall = false;
        var seen = new HashSet<int>();
        var heard = new HashSet<Effect>();
        Action step = () =>
        {
            queue.Clear();
            foreach (var e in g.Enemies.Values) if (!keep.ContainsKey(e)) e.Hp = 0f;
            foreach (var kv in keep) { kv.Key.Pos = kv.Value; kv.Key.Hp = Math.Max(kv.Key.Hp, 1e5f); }
            bot.Pos = center; g.Players[2].Pos = new V2(60f, 60f);
            foreach (var b in g.Bullets.Values) if (b.Owner == bot.Id && Game.IsFtWave(b.Kind) && seen.Add(b.Id)) waves++;
            foreach (var fx in g.Effects) if (fx.Kind == FxKind.FtBurst && heard.Add(fx)) bursts++;
            if (bot.FtBallOn && !wasBall) balls++;
            wasBall = bot.FtBallOn;
            if (bot.FtOn) streamTicks++;
        };
        bot.Pos = center;
        Run(s, dt, 0.5f, null, step);
        // a lone grunt: taps
        Dummy(center + new V2(150f, 0f));
        waves = 0; streamTicks = 0;
        Run(s, dt, 3f, null, step);
        Console.WriteLine("  flame bot: lone enemy: {0} waves, stream {1} ticks", waves, streamTicks);
        Check(waves >= 4 && streamTicks < 30, "the bot taps waves at a lone enemy (" + waves + " in 3 s) rather than holding the stream");
        // a pack: the stream, then the ball
        foreach (var e in keep.Keys) e.Hp = 0f;
        keep.Clear();
        Run(s, dt, 0.3f, null, step);
        for (int i = 0; i < 5; i++)
            Dummy(center + new V2(170f + (i % 2) * 30f, -60f + i * 30f));
        streamTicks = 0; balls = 0; bursts = 0;
        Run(s, dt, 8f, null, step);
        Console.WriteLine("  flame bot: pack: stream {0} ticks, {1} balls, {2} bursts", streamTicks, balls, bursts);
        Check(streamTicks > 30, "the bot holds the stream on a pack");
        Check(balls >= 1 && bursts >= 1, "and breaks it into a ball there, which bursts (" + balls + " balls, " + bursts + " bursts)");
        foreach (var x in s) x.Leave("");
    }
}
