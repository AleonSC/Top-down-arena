using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The Tank Elementalist's Wind Clash: two stances, and the switch between them a move of its own (WindClash.cs, WindClashMotion.cs; Docs/WindClashRework.md).
static partial class Program
{
    /// Each stance plays its four steps in order, each blow hits whoever it reaches once and does to them what the move does; Tailwind sets a crowd down round where you
    /// stop, Thunderclap claps it into a stunned knot ahead and bursts shots; the cooldowns, a plain change, the parry, a boss; the other screen sees the stance.
    static void WindClashTest(float dt)
    {
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", bf);
        var shoot = typeof(Game).GetMethod("SpawnBullet", bf);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Gale", Role.Tank, 3, 0, Kit.Elementalist);
        var client = JoinAs(port, false, "Friend", Role.Dps, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Check(me.Weapon.Id == WeaponId.WindClash && Defs.WeaponCount(Role.Tank, Kit.Elementalist) == 4, "the Tank Elementalist's fourth key is Wind Clash (" + me.Weapon.Id + ")");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", bf).GetValue(g);
        V2 from = new V2(500f, 450f), aimAt = new V2(900f, 450f);
        bool held = true;  // you stand still (off for Tailwind, which carries you)
        Func<EnemyType, V2, Enemy> put = (type, off) =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { type, from + off, 0f, 0, false });
            d.MaxHp = d.Hp = 1e5f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        Func<V2, Enemy> grunt = off => put(EnemyType.Grunt, off);
        Action<float, bool, bool> play = (time, fire, alt) =>  // pressed on the first tick
        {
            int n = (int)Math.Round(time / dt);
            for (int f = 0; f < n; f++)
            {
                if (held) me.Pos = from;
                queue.Clear();
                foreach (var e in g.Enemies.Values) e.FireT = 99f;
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = aimAt, Fire = fire && f == 0, WeaponAction = alt && f == 0 } : new PlayerInput()); }
            }
        };
        Action clear = () =>
        {
            play(1.2f, false, false);
            g.Enemies.Clear(); g.Bullets.Clear();
            me.Combo &= ~7; me.ComboT = me.FireCd = me.WcDashCd = me.WcClapCd = me.WcSwitchCd = 0f; me.WcStance = 0; me.Pos = from;
            foreach (var n in new[] { "wcDashLocalCd", "wcClapLocalCd", "wcSwitchLocalCd" })
                typeof(Game).GetField(n, bf).SetValue(g, 0f);
        };
        Func<Enemy, float> lost = e => { float d = e.MaxHp - e.Hp; e.Hp = e.MaxHp; return d; };
        Func<float, float, bool> near = (a, b) => Math.Abs(a - b) < 0.6f;
        float unit = me.Stats.DmgMult;

        // One step of the chain with these set down where they belong; what each lost, how far it was moved out, how high it went and its longest stun.
        var spots = new[] { new V2(75f, 0f), new V2(60f, 62f), new V2(-80f, 0f), new V2(145f, 8f), new V2(0f, -140f) };
        var foes = new Enemy[0];
        var lostNow = new float[5]; var outBy = new float[5]; var upBy = new float[5]; var stunBy = new float[5];
        Action<WcMove> step = id =>
        {
            for (int i = 0; i < foes.Length; i++)
            {
                foes[i].Pos = from + spots[i]; foes[i].KnockLeft = V2.Zero;
                foes[i].AirT = foes[i].StunT = upBy[i] = stunBy[i] = 0f;
            }
            float len = WindClashMotion.Of(id).Len;
            for (float t = 0f; t < len; t += dt)
            {
                play(dt, t == 0f, false);
                for (int i = 0; i < foes.Length; i++)
                {
                    upBy[i] = Math.Max(upBy[i], foes[i].AirT > 0f ? foes[i].AirMax : 0f);
                    stunBy[i] = Math.Max(stunBy[i], foes[i].StunT);
                }
            }
            for (int i = 0; i < foes.Length; i++)
            {
                lostNow[i] = lost(foes[i]);
                outBy[i] = foes[i].Pos.DistanceTo(from) - spots[i].Length;
            }
            Console.WriteLine("  {0}: took {1}; moved {2}; up {3}; stunned {4}", id, string.Join("/", lostNow.Select(v => v.ToString("0.#"))), string.Join("/", outBy.Select(v => v.ToString("0"))),
                string.Join("/", upBy.Select(v => v.ToString("0.0"))), string.Join("/", stunBy.Select(v => v.ToString("0.0"))));
            Check(me.WcMove == (byte)id, "the next step is " + WindClashMotion.Of(id).Name + " (" + (WcMove)me.WcMove + ")");
        };

        // --- Gust: close ---
        clear();
        foes = spots.Select(at => grunt(at)).ToArray();
        play(dt, true, false);
        Check(g.Effects.Any(e => e.Kind == FxKind.WindStep), "a move is one effect (FxKind.WindStep)");
        play(0.1f, false, false);
        Check(client.Game.Effects.Any(e => e.Kind == FxKind.WindStep), "and the other screen sees it");
        play(2f, false, false);
        foreach (var e in foes) lost(e);
        step(WcMove.TwinPalms);
        Check(near(lostNow[0], 20f * unit) && lostNow[2] == 0f && lostNow[4] == 0f, "Twin Palms: both hit the one ahead, and nobody behind or beside you");
        step(WcMove.ScytheKick);
        Check(near(lostNow[0], 18f * unit) && near(lostNow[1], 18f * unit) && lostNow[2] == 0f, "Scythe Kick's blade sweeps the front once");
        step(WcMove.Updraft);
        Check(near(lostNow[0], 20f * unit) && upBy[0] > 0.5f && lostNow[2] == 0f, "Updraft throws who is ahead up into the air");
        step(WcMove.PointBlank);
        Check(near(lostNow[0], 40f * unit) && outBy[0] > 50f && stunBy[0] > 0.5f && lostNow[2] == 0f, "Point Blank carries them out ahead and stuns them (" + outBy[0].ToString("0") + " px)");
        play(0.02f, true, false);
        Check(me.WcMove == (byte)WcMove.TwinPalms, "after Point Blank the chain starts over at Twin Palms");
        play(0.5f, false, false); play(0.02f, true, false);
        Check(me.WcMove == (byte)WcMove.ScytheKick, "a next step in time goes on");
        play(0.54f + Game.WcChainWindow + 0.1f, false, false); play(0.02f, true, false);
        Check(me.WcMove == (byte)WcMove.TwinPalms, "a pause past the chain window starts it over");
        play(0.6f, false, false); foes[0].Pos = from + spots[0]; lost(foes[0]);
        play(0.04f, true, false); typeof(Game).GetMethod("ResetWindChain", bf).Invoke(g, new object[] { me }); play(0.6f, false, false);
        Check(lost(foes[0]) == 0f, "the parry takes back a blow that hasn't begun");

        // --- Whirl: medium areas ---
        clear();
        me.WcStance = 1;
        foes = spots.Select(at => grunt(at)).ToArray();
        step(WcMove.DragWind);
        Check(lostNow.All(v => near(v, 14f * unit)) && outBy[4] < -25f && outBy[3] < -25f, "Drag Wind hits all round you and pulls them in (" + outBy[4].ToString("0") + " px)");
        Check(foes.All(e => e.Pos.DistanceTo(from) > Game.WcPullStop - 2f), "but not into you");
        step(WcMove.WindWheel);
        Check(near(lostNow[0], 18f * unit) && near(lostNow[2], 18f * unit) && near(lostNow[4], 18f * unit) && outBy[0] > 15f, "Wind Wheel goes round twice, hitting each once a turn, and bats them out");
        step(WcMove.Twister);
        Check(near(lostNow[0], 25f * unit) && near(lostNow[3], 25f * unit) && lostNow[2] == 0f, "the Twister hits who is in it four times (+25%: they're in the air, Launch.cs)");
        Check(Math.Abs(outBy[0]) < 4f && Math.Abs(outBy[3]) < 4f && upBy[0] > 0.5f && stunBy[0] > 0f, "spins them off their feet and sets them down where they stood, stunned");
        step(WcMove.Downburst);
        Check(lostNow.All(v => near(v, 32f * unit)) && stunBy.All(v => v > 0.4f) && outBy[0] > 18f, "Downburst flattens everyone round you, stunned, and drives them out");

        // --- Tailwind: through them, and they're left round where you stop ---
        clear();
        var crowd = new[] { new V2(60f, -30f), new V2(90f, 30f), new V2(130f, 0f), new V2(50f, 20f) }.Select(at => grunt(at)).ToList();
        var boss = put(EnemyType.Gnomon, new V2(0f, -80f)); V2 bossAt = boss.Pos;
        held = false;
        play(0.84f, false, true);
        float gone = me.Pos.X - from.X;
        Console.WriteLine("  tailwind: {0:0} px; they're at {1}", gone, string.Join(" ", crowd.Select(e => "(" + (e.Pos.X - me.Pos.X).ToString("0") + "," + (e.Pos.Y - me.Pos.Y).ToString("0") + ")")));
        Check(me.WcStance == 1 && me.WcMove == (byte)WcMove.Tailwind, "Alt goes from Gust to Whirl with Tailwind");
        Check(gone > 80f && gone < 115f, "it carries you through them (" + gone.ToString("0") + " px)");
        Check(crowd.All(e => near(lost(e), 14f * unit) && e.Pos.DistanceTo(me.Pos) < 140f && e.Pos.DistanceTo(me.Pos) > 45f), "and sets everyone you passed down round you, hit once");
        Check(lost(boss) > 0f && boss.Pos.DistanceTo(bossAt) < 3f, "a boss is hurt but stays where it is");
        play(0.1f, false, false);
        Check(client.Game.Players[1].WcStance == 1, "the other screen sees the stance");

        // --- Thunderclap: everyone round you into a knot ahead ---
        held = true; from = me.Pos; aimAt = from + new V2(400f, 0f);
        g.Enemies.Clear(); g.Bullets.Clear();
        crowd = new[] { new V2(-90f, 30f), new V2(20f, 110f), new V2(-40f, -100f), new V2(100f, -60f) }.Select(at => grunt(at)).ToList();
        var shot = (Bullet)shoot.Invoke(g, new object[] { Defs.SmallShot, from + new V2(0f, -130f), new V2(0f, 60f), 0f, 3f, 10f, 0, false, 0f });
        float stun = 0f;
        for (float t = 0f; t < 0.86f; t += dt) { play(dt, false, t == 0f); stun = Math.Max(stun, crowd.Min(e => e.StunT)); }
        Console.WriteLine("  thunderclap: they're at {0}", string.Join(" ", crowd.Select(e => "(" + (e.Pos.X - from.X).ToString("0") + "," + (e.Pos.Y - from.Y).ToString("0") + ")")));
        Check(me.WcStance == 0 && me.WcMove == (byte)WcMove.Thunderclap, "Alt again goes back to Gust with Thunderclap");
        Check(crowd.All(e => near(lost(e), 26f * unit) && e.Pos.X - from.X > 40f && Math.Abs(e.Pos.Y - from.Y) < 55f) && stun > 0.5f, "it claps everyone round you into a stunned knot ahead");
        Check(!g.Bullets.ContainsKey(shot.Id) && g.Effects.Any(e => e.Kind == FxKind.WindCatch), "and bursts an enemy shot on its way in");

        // --- The key, cooling down ---
        int played = me.WcPlayed;
        play(0.3f, false, true);
        Check(me.WcStance == 1 && me.WcPlayed == played, "while its move cools down the stance changes without it");
        play(Game.WcAltCd, false, false);
        play(0.1f, false, true);
        Check(me.WcStance == 0 && me.WcMove == (byte)WcMove.Thunderclap && me.WcPlayed == played + 1, Game.WcAltCd + " s later it's back");

        var card = Upgrades.All.FirstOrDefault(u => u.Name == "Gale Force");
        Check(card != null && card.Weapons != null && card.Weapons.Contains(WeaponId.WindClash), "Gale Force is a Wind Clash card");
        clear();
        var plain = grunt(new V2(165f, 0f));
        me.WcStance = 1; play(0.56f, true, false);
        bool before = lost(plain) > 0f;
        clear(); plain = grunt(new V2(195f, 0f));
        me.WcStance = 1; play(0.56f, true, false);
        bool tooFar = lost(plain) > 0f;
        card.Apply(me.Stats);
        clear(); plain = grunt(new V2(195f, 0f));
        me.WcStance = 1; play(0.56f, true, false);
        Check(before && !tooFar && lost(plain) > 0f, "and makes its moves reach farther");
    }
}
