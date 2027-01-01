using System;
using System.Linq;
using Arena;

// The Tank Soldier's Roar, Iron Lion (Core/Roar.cs, Docs/RoarRework.md).
static partial class Program
{
    static void RoarTest(float dt)
    {
        const System.Reflection.BindingFlags inst = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var s = StartScripted(dt, 3, 0);
        Run(s, dt, 20, () => s[0].Game.Enemies.Values.Any(e => !e.Def.IsBoss && e.SpawnT <= 0f));
        var g = s[0].Game;
        var me = g.Players[1];
        foreach (var x in s) x.Game.Bot = false;
        g.Props.Clear(); g.Layout = LayoutId.Open; g.RoomsUp = false;
        V2 c = new V2(Game.Width / 2f, Game.Height / 2f);
        var spawnFoe = typeof(Game).GetMethod("SpawnEnemyAt", inst);
        var spawnShot = typeof(Game).GetMethod("SpawnBullet", inst);
        var ability = typeof(Game).GetMethod("HostAbility", inst, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null);
        g.Enemies.Clear();
        Func<EnemyType, V2, Enemy> foe = (type, at) =>
        {
            var e = (Enemy)spawnFoe.Invoke(g, new object[] { type, at, 0f, 0, false });
            e.SpawnT = 0f; e.Speed = 0f; e.MaxHp = e.Hp = 1e5f; e.Pos = at; e.FireT = 99f;
            return e;
        };
        V2[] spots = { new V2(120f, 0f), new V2(190f, -40f), new V2(-120f, 0f), new V2(420f, 0f) };
        Enemy near = foe(EnemyType.Grunt, c), heavy = foe(HeavyFoe(), c), behind = foe(EnemyType.Grunt, c), far = foe(EnemyType.Grunt, c);
        var foes = new[] { near, heavy, behind, far };
        float aim = 0f;
        Action hold = () =>
        {
            foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Any(e => e.Id == id)) g.Enemies.Remove(id);
            foreach (var q in g.Players.Values) if (q != me) { q.Pos = new V2(40f, 40f); q.InvulnT = 1f; }
            if (!me.Downed) me.Hp = me.MaxHp;
            me.FireCd = 1f; aimOverride = me.Pos + V2.FromAngle(aim) * 200f;
            foreach (var e in foes) e.FireT = 99f;
        };
        Action<float> go = t => Run(s, dt, t, null, hold);
        Action reset = () =>
        {
            go(2f);  // (the last one over, everyone back on their feet)
            g.Bullets.Clear(); g.Effects.Clear(); aim = 0f;
            me.Pos = c; me.Aim = 0f; aimOverride = c + new V2(200f, 0f); me.TauntT = 0f; me.Slots[0].Id = AbilityId.Roar; me.Slots[0].Charges = 1; me.Slots[0].Timer = 0f; me.Slots[1].Id = AbilityId.None;
            for (int i = 0; i < foes.Length; i++)
            {
                var e = foes[i];
                e.Pos = c + spots[i]; e.Hp = e.MaxHp; e.KnockLeft = V2.Zero; e.StunT = e.FrozenT = e.AirT = e.AirRestT = 0f; e.TargetId = 2; e.RetargetT = 9f;
            }
        };
        Action press = () => ability.Invoke(g, new object[] { me.Id, 0, c + new V2(200f, 0f), false });
        Func<Enemy, float> hurt = e => (e.MaxHp - e.Hp) / me.Stats.DmgMult;
        Func<int> roars = () => g.Effects.Count(e => e.Kind == FxKind.IronLion && e.Radius > 0f);

        // everyone goes for you from the press, wherever they stand
        reset(); press();
        Check(foes.All(e => e.TargetId == me.Id) && me.TauntT > 4.9f, "every enemy goes for you at once");
        go(0.3f);
        Check(hurt(near) == 0f && roars() == 0, "while the breath is drawn nobody is hurt");
        go(0.2f);
        Check(roars() == 1 && s[1].Game.Effects.Any(e => e.Kind == FxKind.IronLion && e.Radius > 0f && (int)e.Pos2.X == 1), "then it roars, and other screens see it");
        go(0.1f);
        Check(Math.Abs(hurt(near) - 20f) < 1f && near.StunT > 1f, "the first wave hurts for 20 and stuns (" + hurt(near) + ")");
        go(1.1f);
        Check(Math.Abs(hurt(near) - 50f) < 1f, "the two behind it burn for 15 each (" + hurt(near) + ")");
        Check(near.Pos.DistanceTo(c) > 180f, "it's blown back (" + near.Pos.DistanceTo(c) + " px away)");
        Check(Math.Abs(hurt(heavy) - 50f) < 1f && heavy.Pos.DistanceTo(c + spots[1]) < 5f && heavy.StunT <= 0f, "a heavy one is hurt, not moved or stunned");
        Check(hurt(behind) == 0f && hurt(far) == 0f && behind.StunT <= 0f, "nobody behind you or past its reach is");
        go(1.5f);
        Check(near.StunT <= 0f && foes.All(e => e.TargetId == me.Id) && me.TauntT > 0f, "on their feet again, they still come for you");

        // it takes the way you aim as it roars, and keeps to it
        reset(); press(); go(0.2f); aim = MathX.Pi; go(0.3f); aim = 0f; go(1.2f);
        Check(Math.Abs(hurt(behind) - 50f) < 1f && hurt(near) == 0f, "it roars where you aim when the jaws open, to the end");

        // shots in it burn, others fly on
        reset(); press(); go(0.55f);
        float[] ways = { 0f, 0.35f, MathX.Pi };
        foreach (float a in ways)
            spawnShot.Invoke(g, new object[] { Defs.SmallShot, c + V2.FromAngle(a) * 260f, V2.FromAngle(a + MathX.Pi) * 60f, 0f, 9f, 5f, 0, false, 0f });
        go(0.45f);
        Check(g.Bullets.Values.Count(b => b.Owner == 0) == 1 && g.Bullets.Values.First(b => b.Owner == 0).Pos.X < c.X, "shots in its breath burn up, those elsewhere don't");

        // downed before it comes out: nothing does
        reset(); press(); go(0.2f); me.Downed = true; go(0.5f);
        Check(roars() == 0 && hurt(near) == 0f, "downed while drawing breath, there's no roar");
        me.Downed = false; me.Hp = me.MaxHp;
        aimOverride = null;
        s[0].Leave(""); s[1].Leave("");
    }
}
