using System;
using System.Linq;
using Arena;

// Every shield that moves with its owner (Combat.cs, Enters): walked straight at a volley, it stops each shot; one fired from inside still passes.
static partial class Program
{
    static void MovingShieldsTest(float dt)
    {
        const System.Reflection.BindingFlags inst = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        barriersAllowed = true;
        var s = StartScripted(dt, 3, 0);
        Run(s, dt, 20, () => s[0].Game.Enemies.Values.Any(e => !e.Def.IsBoss && e.SpawnT <= 0f));
        var g = s[0].Game;
        var me = g.Players[1];
        foreach (var x in s) x.Game.Bot = false;
        g.Props.Clear(); g.Layout = LayoutId.Open; g.RoomsUp = false;
        V2 c = new V2(Game.Width / 2f - 200f, Game.Height / 2f);
        var spawnShot = typeof(Game).GetMethod("SpawnBullet", inst);
        Action<V2, V2> shot = (at, vel) => spawnShot.Invoke(g, new object[] { Defs.SmallShot, at, vel, 0f, 5f, 1f, 0, false, 0f });
        var weapon = me.Weapon;
        bool parrying = false;
        Action tick = () => { foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == s[0] ? new PlayerInput { AimAt = me.Pos + new V2(300f, 0f), Parry = parrying } : new PlayerInput()); } };

        // One shield: `up` puts it up (again every tick), `r` its radius, `at` where it stands. Shots left inside it slipped through.
        Action<string, float, int, Action, Func<V2>, Action<V2>> walk = (name, r, n, up, at, move) =>
        {
            foreach (int way in r > 30f ? new[] { 1, 0 } : new[] { 1 })  // at the volley, then with the shots started inside (the Bubble's is your body)
            {
                g.Bullets.Clear(); g.Enemies.Clear();
                me.Pos = c; move(c); up();
                for (int f = 0; f < 3; f++) { g.Enemies.Clear(); up(); tick(); }
                g.Bullets.Clear(); up();
                for (int i = 0; i < n; i++)
                    if (way == 1) shot(at() + new V2(r + 30f + i * 9.7f, 0f), new V2(-400f, 0f));
                    else shot(at() + new V2(r * 0.7f, 0f), new V2(60f, 0f));
                var ids = g.Bullets.Keys.ToList();
                int slipped = 0;
                for (int f = 0; f < (way == 1 ? 26 : 1); f++)
                {
                    up(); g.Enemies.Clear();
                    move(at() + new V2(4f, 0f));
                    tick();
                    slipped = Math.Max(slipped, g.Bullets.Values.Count(b => ids.Contains(b.Id) && b.Pos.DistanceTo(at()) < r + b.Radius - 0.5f));
                }
                int met = ids.Count(id => !g.Bullets.ContainsKey(id));
                if (way == 1)
                    Check(slipped == 0 && met == n, name + ": walked at " + n + " shots, it stops them all (" + met + " stopped, " + slipped + " through)");
                else
                    Check(met == 0, name + ": shots that started inside still pass (" + met + " stopped)");
            }
        };
        Func<V2> mine = () => me.Pos;
        Action<V2> step = to => { me.Pos = to; me.Hp = me.MaxHp; me.InvulnT = 0f; me.Aim = 0f; };

        walk("Barrier", Game.BarrierRadius, 8, () => { me.BarrierT = me.BarrierFull = 3f; me.BarrierMax = me.BarrierHp = 1e6f; }, mine, step);
        me.BarrierT = 0f;
        walk("Blood Shell", Game.ShellRadius, 8, () => { me.ShellOn = true; me.Hp = me.MaxHp; }, mine, step);
        me.ShellOn = false;
        walk("Aeroaegis", Game.AegisRadius, 8, () => { me.AegisT = 3f; me.AegisHp = 1e6f; }, mine, step);
        me.AegisT = 0f;
        walk("Last Stand", Game.StandRadius, 8, () => { me.StandOn = true; me.StandT = 1f; me.StandAim = 0f; me.Hp = me.MaxHp; }, mine, step);
        me.StandOn = false;
        walk("Iron Armadillo", Game.ArmR, 8, () => { me.Slots[Upgrades.UltSlot].Id = AbilityId.IronArmadillo; me.ArmT = 3f; me.ArmAge = 1f; }, mine, step);
        me.ArmT = 0f;
        me.Weapon = Defs.WeaponOf(WeaponId.NeedleSwarm);
        walk("Needle Swarm", Game.NsOuter, 8, () => me.NsCount = 60, mine, step);
        me.Weapon = weapon;

        var parry = me.Stats.Parry;
        me.Stats.Parry = ParryKind.Maelstrom;
        walk("Maelstrom", Game.MaelstromCatch, 8, () => { parrying = true; me.ParryBroken = 0f; }, mine, step);
        me.Stats.Parry = ParryKind.Bubble;
        walk("Bubble", me.Def.HitR + 4f, 4, () => { parrying = true; me.ParryBroken = 0f; }, mine, step);
        parrying = false; me.Stats.Parry = parry;

        // A blocking companion on the move.
        var golem = new Minion { Id = 9001, Owner = 1, Kind = MinionKind.BasaltGolem, Pos = c, Disp = c, T = 60f, Duration = 60f };
        g.Minions[golem.Id] = golem;
        walk("a golem on the move", golem.Def.BlockRadius, 8, () => { golem.BlockHp = 1e6f; golem.T = 60f; me.Pos = new V2(60f, 60f); }, () => golem.Pos, to => golem.Pos = to);
        barriersAllowed = false;
        s[0].Leave(""); s[1].Leave("");
    }
}
