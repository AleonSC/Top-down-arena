using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Healer Ninja's Acupuncture Needles: the Pincushion (AcupunctureNeedles.cs) and the Straw Doll (StrawDoll.cs).
static partial class Program
{
    static void NeedlesTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Needle", Role.Healer, 0, 0, Kit.Ninja);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        var mate = g.Players[2];
        g.DevSetGod(1, true);
        g.DevSetLayout(LayoutId.Open);
        var w = Defs.WeaponOf(WeaponId.AcupunctureNeedles);
        Check(me.Weapon.Id == WeaponId.AcupunctureNeedles && w.Desc.Contains("Straw Doll"), "the Healer Ninja's first weapon is the Acupuncture Needles, with the Straw Doll (" + me.Weapon.Id + ")");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        V2 from = new V2(500f, 450f), far = new V2(500f, 800f), mateAt = far;
        float power = me.Stats.DmgMult;
        Func<EnemyType, V2, Enemy> Foe = (type, at) =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        var kinds = new List<Effect>();  // every effect raised since Clear
        Action Clear = () =>
        {
            queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Effects.Clear(); kinds.Clear();
            me.Pin.Step = 0; me.Pin.Swing = -1; me.Pin.Want = false; me.FireCd = 0f;
        };
        Action Forget = () => { g.Effects.Clear(); kinds.Clear(); };
        bool parry = false;
        Action<float, V2, bool, bool> Step = (secs, aim, fire, alt) =>
        {
            for (int f = 0; f < secs / dt - 0.01f; f++)
            {
                me.Pos = from; mate.Pos = mateAt; client.Game.Players[2].Pos = mateAt; queue.Clear();
                foreach (var e in g.Enemies.Values) e.FireT = 99f;
                foreach (var x in s)
                {
                    x.Poll();
                    x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = aim, Fire = fire, WeaponAction = alt && f < 3, Parry = parry } : new PlayerInput { AimAt = mateAt + new V2(300f, 0f) });
                }
                foreach (var fx in g.Effects)
                    if (!kinds.Contains(fx)) kinds.Add(fx);
            }
        };
        Action<V2, float> Click = (at, then) => { Step(dt, at, true, false); Step(then, at, false, false); };
        Action<int> Next = step => { me.Pin.Step = step; me.Pin.Idle = 0f; me.FireCd = 0f; };
        Func<FxKind, int> Seen = k => kinds.Count(fx => fx.Kind == k);
        Func<int, int> Swings = step => kinds.Count(fx => fx.Kind == FxKind.PinSwing && (int)fx.Pos2.Y == step);
        Clear();
        Step(0.5f, from + new V2(0f, -300f), false, false);

        // --- The Pincushion: a click a move, the needles stay in ---
        Clear();
        var foe = Foe(EnemyType.Grunt, from + new V2(200f, 0f));
        Step(dt, foe.Pos, true, false);
        Step(0.05f, foe.Pos, false, false);
        Check(Swings(Game.PinRight) == 1 && g.Bullets.Values.All(b => b.Kind != Defs.NeedleShot), "a click starts the first throw: nothing has left the hand yet");
        Step(0.35f, foe.Pos, false, false);
        float hit = 1e6f - foe.Hp;
        Check(foe.NeedlesIn == 1 && hit >= w.Damage * power - 0.5f && hit < w.Damage * power * 2.5f, "the needle hits for " + w.Damage + " and sticks in it (" + hit.ToString("0.0") + ", " + foe.NeedlesIn + " in)");
        Check(client.Game.Enemies[foe.Id].NeedlesIn == 1, "the other screen sees it in there");
        Step(dt, foe.Pos, true, false);
        Step(0.5f, foe.Pos, false, false);
        Check(foe.NeedlesIn == 2 && Swings(Game.PinLeft) == 1, "the next click throws with the other hand (" + foe.NeedlesIn + " in)");
        Step(dt, foe.Pos, true, false);
        Step(0.7f, foe.Pos, false, false);
        Check(foe.NeedlesIn == Game.NeedleMax && Swings(Game.PinFan) == 1, "the leap throws the rest, and five is as many as a body holds (" + foe.NeedlesIn + " in)");
        float pre = foe.Hp;
        Step(dt, foe.Pos, true, false);
        bool up = false;
        float pushed = foe.Pos.X;
        for (int f = 0; f < 36; f++)
        {
            Step(dt, foe.Pos, false, false);
            up |= Game.AirHeight(foe) > 1f;
        }
        float palm = pre - foe.Hp, all5 = Game.NeedleMax * Game.PalmDmg * power;
        Check(foe.NeedlesIn == 0 && palm >= all5 - 0.5f && palm < all5 * 1.5f, "the palm thrust drives all five out: " + all5.ToString("0") + " (" + palm.ToString("0.0") + ")");
        Check(up && foe.Pos.X > pushed + 15f, "and throws it back and up (" + (foe.Pos.X - pushed).ToString("0") + " px)");
        Check(Seen(FxKind.NeedlePalm) == 1 && kinds.Any(fx => fx.Kind == FxKind.NeedleBurst && (int)fx.Radius / 1000 == 5), "with the thrust and its burst of five on screen");
        Step(0.4f, foe.Pos, false, false);
        Forget();
        Click(foe.Pos, 0.05f);
        Check(Swings(Game.PinRight) == 1, "then the chain starts over");
        Step(Game.PinReset + 0.4f, foe.Pos, false, false);
        Forget();
        Click(foe.Pos, 0.05f);
        Check(Swings(Game.PinRight) == 1, "left alone, it starts over too");
        Step(Game.NeedleTime - 0.5f, foe.Pos, false, false);
        bool still = foe.NeedlesIn > 0;
        Step(1f, foe.Pos, false, false);
        Check(still && foe.NeedlesIn == 0, "needles fall out of an enemy after " + Game.NeedleTime + " s");

        // held: the whole chain again and again
        Clear();
        foe = Foe(EnemyType.Grunt, from + new V2(200f, 0f));
        for (int f = 0; f < 60 * 7; f++) { foe.Pos = from + new V2(200f, 0f); Step(dt, foe.Pos, true, false); }
        float dps = (1e6f - foe.Hp) / 7f;
        Check(Swings(Game.PinPalm) >= 3 && dps > 30f * power && dps < 65f * power, "held, it goes round by itself: " + Swings(Game.PinPalm) + " palms in 7 s, " + dps.ToString("0") + " damage a second");

        // the leap shares its needles out
        Clear();
        var pack = new[] { Foe(EnemyType.Grunt, from + new V2(220f, 0f)), Foe(EnemyType.Grunt, from + new V2(210f, 75f)), Foe(EnemyType.Grunt, from + new V2(210f, -75f)) };
        var behind = Foe(EnemyType.Grunt, from + new V2(-200f, 0f));
        Next(Game.PinFan);
        Step(dt, pack[0].Pos, true, false);
        Step(0.5f, pack[0].Pos, false, false);
        Check(pack.All(e => e.NeedlesIn >= 1) && pack.Sum(e => e.NeedlesIn) == Game.PinFanN && behind.NeedlesIn == 0, "the leap shares its five out between the enemies ahead (" + string.Join("/", pack.Select(e => e.NeedlesIn.ToString()).ToArray()) + ", behind " + behind.NeedlesIn + ")");

        // a boss-sized one is hurt but not thrown
        Clear();
        var big = Foe(EnemyType.Thunderhead, from + new V2(200f, 0f));
        big.NeedlesIn = 5; big.NeedleT = 3f; big.NeedleBy = me.Id;
        Next(Game.PinPalm);
        Step(dt, big.Pos, true, false);
        float highest = 0f;
        for (int f = 0; f < 40; f++) { Step(dt, big.Pos, false, false); highest = Math.Max(highest, Game.AirHeight(big)); }
        Check(1e6f - big.Hp >= all5 - 0.5f && highest == 0f, "a heavy enemy takes the palm but keeps its feet (" + (1e6f - big.Hp).ToString("0") + ")");

        // the parry drops a move that hasn't landed
        Clear();
        foe = Foe(EnemyType.Grunt, from + new V2(200f, 0f));
        foe.NeedlesIn = 3; foe.NeedleT = 4f; foe.NeedleBy = me.Id;
        Next(Game.PinPalm);
        Step(0.1f, foe.Pos, true, false);
        parry = true;
        Step(0.3f, foe.Pos, false, false);
        parry = false;
        Check(Swings(Game.PinBroken) == 1 && Seen(FxKind.NeedlePalm) == 0 && foe.NeedlesIn == 3, "a parry drops the palm; the needles stay in (" + foe.NeedlesIn + ")");
        Step(1.2f, foe.Pos, false, false);

        // --- A hurt teammate ---
        Clear();
        mateAt = from + new V2(180f, 0f);
        mate.Hp = mate.MaxHp * 0.3f;
        foe = Foe(EnemyType.Grunt, from + new V2(300f, 0f));
        Step(0.1f, mateAt, false, false);
        for (int k = 0; k < 2; k++) { Step(dt, mateAt, true, false); Step(0.4f, mateAt, false, false); }
        Check(mate.NeedleN == 2 && foe.NeedlesIn == 0 && client.Game.Players[2].NeedleN == 2, "needles stick in a hurt teammate in the way; the other screen sees them (" + client.Game.Players[2].NeedleN + ")");
        float h0 = mate.Hp;
        Step(1f, mateAt, false, false);
        float want = 2f * Game.NeedleHeal * power;
        Check(Math.Abs(mate.Hp - h0 - want) < want * 0.15f, "two heal " + want.ToString("0.0") + " a second (" + (mate.Hp - h0).ToString("0.0") + ")");
        Next(Game.PinPalm);
        h0 = mate.Hp;
        Step(dt, mateAt, true, false);
        Step(0.5f, mateAt, false, false);
        Check(mate.NeedleN == 0 && mate.Hp - h0 >= Game.PalmHeal * power - 0.5f && Seen(FxKind.NeedleHeal) == 1, "the palm heals them " + Game.PalmHeal + " and the needles are out (+" + (mate.Hp - h0).ToString("0.0") + ")");
        Step(0.6f, mateAt, false, false);
        mate.Hp = mate.MaxHp;
        Next(Game.PinRight);
        Step(dt, mateAt, true, false);
        Step(0.5f, mateAt, false, false);
        Check(mate.NeedleN == 0 && foe.NeedlesIn == 1, "with nothing to heal it flies on to the enemy behind");
        mate.Hp = mate.MaxHp * 0.3f;
        Next(Game.PinRight);
        Step(dt, mateAt, true, false);
        Step(0.4f, mateAt, false, false);
        bool one = mate.NeedleN == 1;
        Step(Game.NeedleTime, mateAt, false, false);
        Check(one && mate.NeedleN == 0 && client.Game.Players[2].NeedleN == 0, "they fall out of a teammate after " + Game.NeedleTime + " s");

        // --- The Straw Doll ---
        Clear();
        Action Ready = () => { me.DollReadyAt = 0f; typeof(Game).GetField("strawDollLocalCd", flags).SetValue(g, 0f); };
        mateAt = from + new V2(-60f, 120f);
        mate.Hp = mate.MaxHp * 0.3f;
        V2 mid = from + new V2(260f, 0f);
        var bound = new[] { Foe(EnemyType.Grunt, mid), Foe(EnemyType.Grunt, mid + new V2(50f, 60f)), Foe(EnemyType.Thunderhead, mid + new V2(40f, -70f)) };
        var away = Foe(EnemyType.Grunt, mid + new V2(0f, 260f));
        h0 = mate.Hp;
        Step(0.45f, mid, false, true);
        Check(Seen(FxKind.StrawDoll) == 1 && Seen(FxKind.DollBind) == 3 && bound.All(e => e.Hp >= 1e6f), "the Straw Doll binds the three near the cursor; nothing has hit yet (" + Seen(FxKind.DollBind) + ")");
        Step(0.35f, mid, true, false);
        Check(bound[0].StunT > 0f && bound[2].StunT <= 0f, "a stab holds them where they are, but not a heavy one");
        Check(Seen(FxKind.PinSwing) == 0, "Fire waits for it");
        up = false;
        float heavyUp = 0f;
        for (int f = 0; f < 48; f++) { Step(dt, mid, false, false); up |= Game.AirHeight(bound[0]) > 20f; heavyUp = Math.Max(heavyUp, Game.AirHeight(bound[2])); }
        float doll = Game.DollDmg.Sum() * power;
        Check(bound.All(e => Math.Abs(1e6f - e.Hp - doll) < doll * 0.3f) && away.Hp >= 1e6f, "three stabs and the nail: " + doll.ToString("0") + " to each bound, none to the others (" + string.Join("/", bound.Select(e => (1e6f - e.Hp).ToString("0")).ToArray()) + ")");
        Check(up && heavyUp == 0f && Seen(FxKind.DollStab) == 4, "the last throws them up, not the heavy one");
        float mended = mate.Hp - h0, mend = Game.DollHeals.Sum() * power;
        Check(mended >= mend - 1f && mended < mend + 12f && Seen(FxKind.DollWisp) > 0, "the most hurt player near is healed " + mend.ToString("0") + " (" + mended.ToString("0.0") + ")");
        Forget();
        Step(0.3f, mid, false, true);
        Check(Seen(FxKind.StrawDoll) == 0, "Alt again during its " + Game.DollCd + " s cooldown does nothing");

        Clear(); Ready();
        Step(0.3f, mid, false, true);
        Check(Seen(FxKind.StrawDoll) == 0 && g.StrawDollLocalCd <= 0f, "nobody near the cursor: nothing happens, and nothing is spent");
        Step(0.1f, mid, false, false);
        foe = Foe(EnemyType.Grunt, mid + new V2(0f, 180f));
        Step(0.3f, mid, false, true);
        Check(kinds.Any(fx => fx.Kind == FxKind.DollBind && (int)fx.Pos2.Y == foe.Id), "one a little way off is bound all the same");
        Step(0.3f, mid, false, false);
        float after = foe.Hp;
        parry = true;
        Step(0.2f, mid, false, false);
        parry = false;
        Step(1.2f, mid, false, false);
        Check(foe.Hp == after && after < 1e6f && kinds.Any(fx => fx.Kind == FxKind.StrawDoll && fx.Pos2.Y == 1f), "a parry drops the doll: no more stabs");

        // on a client: the message reaches the host
        Clear();
        mate.Hp = mate.MaxHp;
        mate.Kit = Kit.Ninja; mate.Role = Role.Healer; mate.Weapon = w;
        var cm = client.Game.Players[2];
        cm.Kit = Kit.Ninja; cm.Role = Role.Healer; cm.Weapon = w;
        foe = Foe(EnemyType.Grunt, mateAt + new V2(200f, 0f));
        Step(0.3f, mid, false, false);
        for (int f = 0; f < 90; f++)
        {
            me.Pos = from; mate.Pos = cm.Pos = mateAt;
            host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = mid });
            client.Poll(); client.Game.FixedStep(dt, new PlayerInput { AimAt = foe.Pos, WeaponAction = f > 2 && f < 6 });
        }
        Check(foe.Hp < 1e6f - 20f, "a client's Straw Doll works too (" + (1e6f - foe.Hp).ToString("0") + ")");
    }
}
