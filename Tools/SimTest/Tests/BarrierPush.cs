using System.Linq;
using System;
using Arena;

// The Tank Soldier's Barrier: enemies inside are put out at its edge and held there while it stands, even as you walk into them.
static partial class Program
{
    static void BarrierPushTest(float dt)
    {
        var s = StartBuffed(dt, 3, 0);
        Run(s, dt, 20, () => s[0].Game.Enemies.Values.Any(e => !e.Def.IsBoss && e.SpawnT <= 0f));
        var g = s[0].Game;
        var me = g.Players[1];
        g.Bot = false;
        foreach (var q in g.Players.Values) if (q != me) q.Pos = new V2(40f, 40f);
        V2 c = new V2(Game.Width / 2f, Game.Height / 2f);
        me.Pos = c;
        var foe = g.Enemies.Values.FirstOrDefault(e => !e.Def.IsBoss && e.SpawnT <= 0f);
        Check(foe != null, "there is an enemy to test with");
        foe.Pos = c + new V2(20f, 0f);
        float lim = me.BarrierRadius + foe.Radius - 2f;  // (less the step you take before the next tick)
        float worst = 9999f;
        V2 at = c;
        float t = 0f;
        Run(s, dt, 2f, null, () =>
        {
            me.BarrierT = Math.Max(me.BarrierT, 3f);
            me.BarrierHp = me.BarrierMax = 9999f;
            at += new V2(60f * dt, 0f);  // walking into it: it's pushed along
            me.Pos = at;
            t += dt;
            if (t > 0.1f && foe.Hp > 0f)  // (after the first ticks: the callback runs before the step)
                worst = Math.Min(worst, foe.Pos.DistanceTo(me.Pos));
        });
        Check(worst >= lim, "enemies are held outside the Barrier (closest " + worst + ", edge " + lim + ")");
        Check(foe.Hp <= 0f || foe.Pos.X > c.X + 60f, "walking into an enemy pushes it along (x " + (foe.Pos.X - c.X) + ")");
        me.BarrierT = 0f;
        s[0].Leave(""); s[1].Leave("");
    }
}
