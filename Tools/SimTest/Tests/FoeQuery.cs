using System;
using System.Linq;
using Arena;

// The shared attack queries (Core/FoeQuery.cs, Docs/Targeting.md): FoesInCircle, FoesInBox, FoesInCone and AllFoes give exactly the
// Targetable enemies whose body touches the shape, nest, and agree with the plain loops they replaced.
static partial class Program
{
    static System.Collections.Generic.List<Enemy> ToList(FoeQuery q)
    {
        var l = new System.Collections.Generic.List<Enemy>();
        foreach (var e in q) l.Add(e);
        return l;
    }

    static void FoeQueryTest()
    {
        var g = new Session().Game;
        var rng = new Random(7);
        for (int i = 0; i < 200; i++)
        {
            var e = new Enemy { Id = i + 1, Type = EnemyType.Grunt, Def = Defs.Get(EnemyType.Grunt), Radius = 8f + (float)rng.NextDouble() * 30f, Hp = 10f, MaxHp = 10f,
                Pos = new V2((float)rng.NextDouble() * Game.Width, (float)rng.NextDouble() * Game.Height) };
            if (i % 9 == 0) e.SpawnT = 0.5f;  // still spawning
            if (i % 13 == 0) e.Hp = 0f;       // dead this tick
            g.Enemies[e.Id] = e;
        }
        Func<Enemy, bool> ok = e => e.SpawnT <= 0f && e.Hp > 0f;
        var c = new V2(800f, 450f);
        var circle = ToList(g.FoesInCircle(c, 220f)).Select(e => e.Id).OrderBy(x => x).ToArray();
        var want = g.Enemies.Values.Where(e => ok(e) && !e.Pos.FartherThan(c, 220f + e.Radius)).Select(e => e.Id).OrderBy(x => x).ToArray();
        Check(circle.Length > 5 && circle.SequenceEqual(want), "FoesInCircle: the targetable enemies touching the circle (" + circle.Length + ")");
        V2 a = new V2(200f, 200f), b = new V2(1400f, 700f);
        var box = ToList(g.FoesInBox(a, b, 40f)).Select(e => e.Id).OrderBy(x => x).ToArray();
        var wantBox = g.Enemies.Values.Where(e => ok(e) && e.Pos.DistanceToSegment(a, b) <= 40f + e.Radius).Select(e => e.Id).OrderBy(x => x).ToArray();
        Check(box.Length > 3 && box.SequenceEqual(wantBox), "FoesInBox: touching the strip (" + box.Length + ")");
        var cone = ToList(g.FoesInCone(c, 0f, 0.5f, 500f)).Select(e => e.Id).OrderBy(x => x).ToArray();
        var wantCone = g.Enemies.Values.Where(e => ok(e) && !e.Pos.FartherThan(c, 500f + e.Radius) && Math.Abs(MathX.WrapPi((e.Pos - c).Angle)) <= 0.5f).Select(e => e.Id).OrderBy(x => x).ToArray();
        Check(cone.Length > 2 && cone.SequenceEqual(wantCone), "FoesInCone: in reach and inside the angle (" + cone.Length + ")");
        Check(g.AllFoes().Count() == g.Enemies.Values.Count(ok) && ToList(g.AllFoes()).All(ok), "AllFoes: every targetable enemy, none spawning or dead");
        int pairs = 0;
        foreach (var e in g.FoesInCircle(c, 150f))
            foreach (var o in g.FoesInCircle(e.Pos, 60f))
                pairs++;
        Check(pairs > 0, "queries nest (" + pairs + " pairs)");

        // Walls block attacks: a foe behind a wall from the attack's origin isn't hit; one beside it is; a burst on the wall still hits its own side.
        g.Enemies.Clear();
        LayoutId wl = LayoutId.Open; Solid w = default(Solid);
        for (int li = 0; li < Layouts.Count && wl == LayoutId.Open; li++)
        {
            var d = Layouts.Get((LayoutId)li);
            if ((LayoutId)li == LayoutId.Open || d == null) continue;
            foreach (var sd in d.Solids)
                if (!sd.Edge && !sd.Round && sd.HH >= 60f && sd.Pos.X - sd.HW > 150f && sd.Pos.X + sd.HW < Game.Width - 150f) { wl = (LayoutId)li; w = sd; break; }
        }
        Check(wl != LayoutId.Open, "found a wall to attack through");
        if (wl == LayoutId.Open) return;
        g.DevSetLayout(wl);
        V2 me = new V2(w.Pos.X - w.HW - 40f, w.Pos.Y);
        var behind = new Enemy { Id = 1, Type = EnemyType.Grunt, Def = Defs.Get(EnemyType.Grunt), Radius = 12f, Hp = 10f, MaxHp = 10f, Pos = new V2(w.Pos.X + w.HW + 30f, w.Pos.Y) };
        var front = new Enemy { Id = 2, Type = EnemyType.Grunt, Def = Defs.Get(EnemyType.Grunt), Radius = 12f, Hp = 10f, MaxHp = 10f, Pos = new V2(me.X - 40f, me.Y) };
        g.Enemies[1] = behind; g.Enemies[2] = front;
        float reach = (behind.Pos - me).Length + 20f;
        var hitC = ToList(g.FoesInCircle(me, reach)).Select(e => e.Id).ToArray();
        var hitK = ToList(g.FoesInCone(me, 0f, 0.6f, reach)).Select(e => e.Id).ToArray();
        var hitB = ToList(g.FoesInBox(me, behind.Pos, 10f)).Select(e => e.Id).ToArray();
        Check(hitC.SequenceEqual(new[] { 2 }) && hitK.Length == 0 && hitB.Length == 0, "a wall between keeps a foe from a blast, a swing and a thrust");
        V2 onWall = new V2(w.Pos.X - w.HW + 2f, w.Pos.Y);  // a burst that stopped just inside the wall's face
        var burst = ToList(g.FoesInCircle(onWall, 120f)).Select(e => e.Id).ToArray();
        Check(burst.Contains(2) && !burst.Contains(1), "a burst on the wall hits its own side only");
        V2 past = new V2(me.X, w.Pos.Y + w.HH + 20f);  // past the wall's end, a clear line along it
        behind.Pos = new V2(w.Pos.X + w.HW + 30f, w.Pos.Y + w.HH + 150f);
        Check(ToList(g.FoesInCone(past, (behind.Pos - past).Angle, 0.3f, 400f)).Any(e => e.Id == 1), "a foe in clear sight past the wall's end is hit");
        behind.Pos = new V2(w.Pos.X + w.HW + 30f, w.Pos.Y);
        g.DevSetLayout(LayoutId.Open);
        Check(ToList(g.FoesInCircle(me, reach)).Count == 2, "with no walls, both are hit");
    }
}
