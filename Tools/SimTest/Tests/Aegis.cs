using System.Linq;
using System;
using System.Reflection;
using Arena;

// Aeroaegis: the vortex goes to the player the cursor is nearest, and enemies are held out of it. What its look goes by (Game/AeroaegisFxLook.cs): an effect for the cast and one for each shot sent back, on every screen.
static partial class Program
{
    static void AegisTest(float dt)
    {
        var s = StartScripted(dt, 3, 0);
        Run(s, dt, 20, () => s[0].Game.Enemies.Values.Any(e => !e.Def.IsBoss && e.SpawnT <= 0f));
        var g = s[0].Game;
        var me = g.Players[1];
        var ally = g.Players.Values.First(p => p != me);
        g.Bot = false;
        foreach (var q in g.Players.Values) if (q != me && q != ally) q.Pos = new V2(40f, 40f);
        V2 c = new V2(Game.Width / 2f, Game.Height / 2f);
        me.Pos = c;
        ally.Pos = c + new V2(300f, 0f);
        var pick = typeof(Game).GetMethod("AegisTarget", BindingFlags.NonPublic | BindingFlags.Instance);
        Check(pick.Invoke(g, new object[] { me, ally.Pos + new V2(20f, 0f) }) == ally, "a cursor near an ally sends the vortex to them");
        Check(pick.Invoke(g, new object[] { me, me.Pos + new V2(20f, 0f) }) == me, "a cursor near you keeps it on you");
        ally.Downed = true;
        Check(pick.Invoke(g, new object[] { me, ally.Pos }) == me, "a downed ally isn't picked");
        ally.Downed = false;
        // An enemy placed inside is put out at the rim and stays out while it presses in.
        var foe = g.Enemies.Values.First(e => !e.Def.IsBoss && e.SpawnT <= 0f);
        ally.AegisT = 4f;
        foe.Pos = ally.Pos + new V2(20f, 0f);
        float worst = 9999f;
        Run(s, dt, 2.5f, null, () =>
        {
            ally.AegisT = Math.Max(ally.AegisT, 2f);
            if (foe.Hp > 0f)
                worst = Math.Min(worst, foe.Pos.DistanceTo(ally.Pos));
        });
        Check(worst >= Game.AegisRadius + foe.Radius - 1f, "enemies are held outside the vortex (closest " + worst + ")");

        // Cast for real on the ally, then shot at from both sides.
        const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        var cast = typeof(Game).GetMethod("HostAbility", inst, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null);
        var fire = typeof(Game).GetMethod("SpawnBullet", inst);
        var theirs = s[1].Game;
        int turned = 0, turnedThere = 0;
        bool homeward = true;
        Action<bool> use = mastered =>
        {
            foreach (var e in g.Enemies.Values) { e.Pos = new V2(60f, 60f); e.FireT = 99f; }
            g.Bullets.Clear(); g.Effects.Clear(); theirs.Effects.Clear();
            ally.AegisT = me.AegisT = 0f;
            me.Kit = Kit.Elementalist; me.Slots[0].Id = AbilityId.Aeroaegis; me.Slots[0].Charges = 1; me.Slots[0].Timer = 0f;
            if (mastered) me.MasteryXp[AbilityId.Aeroaegis] = Game.MasteryXpFor[Game.MasteryMax - 1]; else me.MasteryXp.Remove(AbilityId.Aeroaegis);
            cast.Invoke(g, new object[] { me.Id, 0, ally.Pos, false });
        };
        Action<bool, float> shoot = (boss, dmg) =>
        {
            foreach (float a in new[] { 0.4f, 3.3f })
                fire.Invoke(g, new object[] { Defs.SmallShot, ally.Pos + V2.FromAngle(a) * 80f, V2.FromAngle(a) * -330f, 0f, 2f, dmg, 0, boss, 0f });
        };
        use(false);
        var up = g.Effects.FirstOrDefault(e => e.Kind == FxKind.AeroaegisCast);
        Check(up != null && (int)up.Pos2.X == ally.Id && up.Pos2.Y == ally.AegisT, "the cast's effect names who it's round and how long it stands");
        Run(s, dt, 0.2f);
        Check(theirs.Effects.Any(e => e.Kind == FxKind.AeroaegisCast) && theirs.Players[ally.Id].AegisT > 2f, "a guest sees it go up");
        shoot(false, 5f);
        for (int i = 0; i < 20; i++)
        {
            Run(s, dt, dt);
            turned = Math.Max(turned, g.Effects.Count(e => e.Kind == FxKind.AeroaegisTurn));
            turnedThere = Math.Max(turnedThere, theirs.Effects.Count(e => e.Kind == FxKind.AeroaegisTurn));
            foreach (var e in g.Effects.Where(e => e.Kind == FxKind.AeroaegisTurn && e.T < dt * 1.5f))  // (just sent: the ally walks on)
                homeward &= (int)e.Pos2.X == ally.Id && V2.FromAngle(e.Pos2.Y).Dot((e.Pos - ally.Pos).Normalized()) > 0.9f
                    && g.Bullets.Values.Any(b => b.Kind == Defs.ArcaneShot && b.Owner == ally.Id && b.Vel.Normalized().Dot(V2.FromAngle(e.Pos2.Y)) > 0.99f);
        }
        Check(turned == 2 && turnedThere == 2, "each shot sent back has its effect, for a guest too (" + turned + ", " + turnedThere + ")");
        Check(homeward, "it goes the way its effect says");
        Check(ally.AegisT > 2f, "ordinary shots don't wear it down");
        shoot(true, 400f);
        Run(s, dt, 0.25f);
        Check(ally.AegisT == 0f, "a boss's shots past its 300 break it");
        use(true);
        up = g.Effects.FirstOrDefault(e => e.Kind == FxKind.AeroaegisCast);
        Check(up != null && up.Pos2.X == ally.Id + 0.5f && ally.AegisT == 4.5f && ally.AegisReflectMult >= 2f, "mastered: 4.5 s, twice as hard, and its effect says so");
        Run(s, dt, 4.7f);
        Check(ally.AegisT == 0f, "and then it's over");
        s[0].Leave(""); s[1].Leave("");
    }
}
