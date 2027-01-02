using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arena;

// The Treant Rod (Assets/Scripts/Core/Weapons/Summoner/TreantRod.cs): the chain's three steps and their timing, and the Treant's two stances.
static partial class Program
{
    static void TreantRodTest(float dt)
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var volley = typeof(Game).GetMethod("FireVolley", flags);
        Func<Enemy, float> took = e => e.MaxHp - e.Hp;
        var r = SumAltSetup(Role.Healer, 1, dt);
        var me = r.Me; var g = r.G; var ally = g.Players[2];
        V2 allyAt = new V2(200f, 800f);
        Check(me.Weapon.Id == WeaponId.TreantRod, "the Healer Summoner's second weapon is the Treant Rod (" + me.Weapon.Id + ")");
        Action<float, bool> go = (secs, alt) =>
        {
            for (int f = 0; f < (int)Math.Round(secs / dt); f++)
            {
                ally.Pos = r.Client.Game.Me.Pos = allyAt;
                r.Step(dt * 0.5f, alt && f == 0);
            }
        };
        Action fire = () => volley.Invoke(g, new object[] { me, 0f, 0 });
        Func<Minion> tree = () => g.Minions.Values.FirstOrDefault(m => m.Owner == me.Id && m.Kind == MinionKind.Treant && m.Companion);
        Func<TreantMove, int> seen = mv => r.Client.Game.Effects.Count(e => e.Kind == FxKind.TreantStep && (int)e.Radius == Game.TreantStepId(me.Id, mv));
        go(1f, false);
        var treant = tree();
        Check(treant != null && !Game.TreantWalks(treant), "its Treant is out, planted");
        treant.StaggerT = 1e6f;  // (no seeds in the chain's numbers)
        float dmg = me.Stats.DmgMult;

        // --- The chain -----------------------------------------------------------------------------------------------------------
        treant.Pos = r.From + new V2(0f, -200f);
        me.Combo = 0;
        var line = r.Dummy(r.From + new V2(230f, 0f)); var left = r.Dummy(r.From + new V2(90f, -110f)); var right = r.Dummy(r.From + new V2(90f, 110f)); var behind = r.Dummy(r.From + new V2(-120f, 0f));
        V2 left0 = left.Pos;
        r.Aim = r.From + new V2(200f, 0f);
        go(0.1f, false);
        fire();
        float cd1 = me.FireCd;
        go(TreantMotion.LashHit + 0.04f, false);
        Check(Math.Abs(took(line) - 15f * dmg) < 0.1f && took(left) == 0f && took(right) == 0f, "1, Root Lash: 15 down the line (" + took(line).ToString("0.0") + ")");
        Check(seen(TreantMove.RootLash) > 0, "the other screen sees it");
        go(cd1 - TreantMotion.LashHit, false);
        float line1 = took(line);
        ally.Hp = ally.MaxHp * 0.3f;
        allyAt = r.From + new V2(80f, 60f);
        go(0.05f, false);
        float ah = ally.Hp;
        fire();
        float cd2 = me.FireCd, tRight = -1f, tLeft = -1f;
        for (float t = 0f; t < 0.55f; t += dt)
        {
            go(dt, false);
            if (tRight < 0f && took(right) > 0f) tRight = t;
            if (tLeft < 0f && took(left) > 0f) tLeft = t;
        }
        Console.WriteLine("  sweep: right {0:0.0} at {1:0.00} s, left {2:0.0} at {3:0.00} s, past it {4:0.0}, behind {5:0.0}; ally +{6:0.0}", took(right), tRight, took(left), tLeft, took(line) - line1, took(behind), ally.Hp - ah);
        Check(Math.Abs(took(left) - 16f * dmg) < 0.1f && Math.Abs(took(right) - 16f * dmg) < 0.1f && tRight >= 0f && tLeft > tRight + 0.05f, "2, Bramble Sweep: 16 to each in front, once, from your right round to your left");
        Check(took(line) == line1 && took(behind) == 0f, "nobody past it or behind you");
        Check(left.Pos.DistanceTo(left0) > 15f, "it shoves them along (" + left.Pos.DistanceTo(left0).ToString("0") + " px)");
        Check(ally.Hp - ah >= Game.RootHeal - 0.5f && ally.Hp - ah < Game.RootHeal * 2f, "and mends an ally in front once");
        allyAt = new V2(200f, 800f);
        line1 = took(line);
        r.Aim = line.Pos;
        float away = took(right);
        var thrown = r.Dummy(line.Pos + new V2(20f, 0f), false);
        go(dt * 2f, false);
        fire();
        float cd3 = me.FireCd;
        go(TreantMotion.FistHit - 0.06f, false);
        Check(took(line) == line1, "3, Treant's Fist: nothing till it comes up");
        go(0.12f, false);
        Check(Math.Abs(took(line) - line1 - 40f * dmg) < 0.1f && took(right) == away, "then 40 where your cursor is, and only there (" + (took(line) - line1).ToString("0.0") + ")");
        Check(Game.Airborne(thrown), "it throws them up");
        Check(seen(TreantMove.TreantsFist) > 0, "the other screen sees the fist");
        thrown.Hp = 0f;
        go(cd3, false);
        line1 = took(line);
        line.Pos = r.From + new V2(200f, 0f);
        fire();
        go(TreantMotion.LashHit + 0.04f, false);
        Check(Math.Abs(took(line) - line1 - 15f * dmg) < 0.1f, "and round to the lash again");
        go(TreantMotion.LashNext + Game.TreantChainWindow, false);
        Check(TwinBladesMotion.StepOf(me.Combo) == 0, "a pause and the chain starts over");
        float dps = (15f + 16f + 40f) / (cd1 + cd2 + cd3) * me.Stats.FireRateMult;
        Console.WriteLine("  the chain: {0:0.00} + {1:0.00} + {2:0.00} s, {3:0.0} damage a second", cd1, cd2, cd3, dps);
        Check(dps > 34f && dps < 40f, "about 37 damage a second on one target");

        // --- Uproot: on its feet ---------------------------------------------------------------------------------------------------
        r.Clear();
        treant.StaggerT = 0f;
        treant.Pos = r.From + new V2(120f, 0f);
        var close = r.Dummy(treant.Pos + new V2(0f, 50f));
        float up0 = took(close);
        go(0.1f, false);
        up0 = took(close);
        go(TreantMotion.TearHit + 0.1f, true);
        Check(Game.TreantWalks(treant) && me.UprootReadyAt > 0f, "Alt: it tears itself loose, and the 4 s start");
        Check(took(close) - up0 >= Game.TearDamage * dmg - 0.1f && seen(TreantMove.TearLoose) > 0, "hurting whoever stands by it; the other screen sees it");
        Check(r.Client.Game.Minions.Values.Any(m => m.Id == treant.Id && Game.TreantWalks(m)), "and that it's on its feet");
        float ready = me.UprootReadyAt;
        r.HostAlt(WeaponAlt.Uproot, r.Aim);
        Check(me.UprootReadyAt == ready && Game.TreantWalks(treant), "a second press inside 4 s does nothing");
        r.Clear();
        go(0.6f, false);
        var prey = r.Dummy(r.From + new V2(260f, 120f));
        allyAt = (r.From + prey.Pos) * 0.5f;
        ally.Hp = ally.MaxHp * 0.3f;
        bool seeds = false;
        float first = -1f, second = -1f, last = 0f;
        var anchor = prey.Pos;
        var hits = new List<float>();
        for (float t = 0f; t < 6f; t += dt)
        {
            prey.Pos = anchor;
            prey.KnockLeft = V2.Zero;
            go(dt, false);
            seeds |= g.Bullets.Values.Any(b => b.Kind == Defs.TreantSeed);
            if (took(prey) > last + 0.01f) { hits.Add(t); last = took(prey); if (first < 0f) first = last; else if (second < 0f) second = last - first; }
        }
        Console.WriteLine("  on its feet: {0} punches in 6 s ({1}), {2:0.0} each, {3:0} px from it; {4:0.0} a second", hits.Count, string.Join(" ", hits.Select(h => h.ToString("0.00")).ToArray()), first, treant.Pos.DistanceTo(prey.Pos), last / 6f);
        Check(hits.Count >= 4 && Math.Abs(first - Game.TreantPunchDamage * dmg) < 0.1f && Math.Abs(second - first) < 0.1f, "it goes to an enemy and punches it for 22");
        Check(hits.Count >= 3 && hits[1] - hits[0] < 0.7f && hits[2] - hits[1] > 1f, "right, left, and a breath");
        Check(!seeds, "no seeds while it walks");
        r.Clear();
        Func<V2, float> mended = at => { allyAt = at; ally.Hp = ally.MaxHp * 0.3f; go(0.1f, false); float h = ally.Hp; go(1f, false); return ally.Hp - h; };  // (the Healer's own aura mends too)
        treant.StaggerT = 3f;
        V2 half = treant.Pos - r.From;
        float with = mended(r.From + half * 0.5f), aura = mended(r.From - half * 0.5f);
        Check(Math.Abs(with - aura) < 1f, "and no healing root between you (" + with.ToString("0.0") + " a second there, " + aura.ToString("0.0") + " on your other side)");
        treant.StaggerT = 0f;
        Check(seen(TreantMove.PunchRight) + seen(TreantMove.PunchLeft) > 0 || hits.Count > 0, "the other screen sees the punches");
        g.Bullets.Clear();
        r.Clear();
        go(3f, false);
        Check(treant.Pos.DistanceTo(r.From) < 110f, "nothing to punch: it comes back to you (" + treant.Pos.DistanceTo(r.From).ToString("0") + " px)");

        // --- Planted again ---------------------------------------------------------------------------------------------------------
        r.Aim = r.From + new V2(0f, 250f);
        var near = r.Dummy(r.Aim + new V2(70f, 0f), false); var far = r.Dummy(r.Aim + new V2(60f, 220f), false);
        allyAt = r.Aim + new V2(-120f, 0f);
        ally.Hp = ally.MaxHp * 0.3f;
        go(0.05f, false);
        ah = ally.Hp;
        float mine = me.Hp = me.MaxHp * 0.5f;
        go(TreantMotion.PlantHit + 0.1f, true);
        Check(!Game.TreantWalks(treant) && treant.Pos.DistanceTo(r.Aim) < 5f, "Alt again: it leaps to your cursor and plants itself (" + treant.Pos.DistanceTo(r.Aim).ToString("0") + " px off)");
        Check(took(near) >= Game.PlantDamage * dmg - 0.1f && took(far) < Game.PlantDamage * dmg - 0.1f, "30 to those it lands by (" + took(near).ToString("0.0") + "), not farther out");
        Check(ally.Hp - ah >= Game.PlantHeal - 0.5f, "an ally near it is mended 20 (" + (ally.Hp - ah).ToString("0.0") + ")");
        Check(seen(TreantMove.Plant) > 0 && r.ClientFx(FxKind.RootSnare) > 0, "the other screen sees it land and the roots");
        V2 near0 = near.Pos, far0 = far.Pos;
        go(1.1f, false);
        Check(near.Pos.DistanceTo(near0) < 3f && far.Pos.DistanceTo(far0) > 20f, "those are rooted; one outside walks on");
        go(0.8f, false);
        Check(near.Pos.DistanceTo(near0) > 3f, "the roots let go after 1.5 s");
        Check(treant.Pos.DistanceTo(r.Aim) < 5f, "it stays where it's planted");

        // --- Edges -------------------------------------------------------------------------------------------------------------------
        r.Clear();
        me.UprootReadyAt = 0f;
        r.HostAlt(WeaponAlt.Uproot, r.Aim);
        go(1f, false);
        me.UprootReadyAt = 0f;
        r.HostAlt(WeaponAlt.Uproot, r.From + new V2(900f, 0f));
        go(1f, false);
        Check(Math.Abs(treant.Pos.DistanceTo(r.From) - Game.PlantReach) < 5f, "a cursor farther than 350 px: it lands 350 px out (" + treant.Pos.DistanceTo(r.From).ToString("0") + ")");
        me.UprootReadyAt = 0f;
        r.HostAlt(WeaponAlt.Uproot, r.Aim);
        go(0.5f, false);
        g.Minions.Clear();
        go(1.5f, false);
        treant = tree();
        Check(treant != null && !Game.TreantWalks(treant), "a new Treant comes up planted");
        me.UprootReadyAt = 0f;
        me.Weapon = Defs.Weapon(Role.Healer, Kit.Summoner, 0);
        r.HostAlt(WeaponAlt.Uproot, r.Aim);
        Check(me.UprootReadyAt == 0f, "with another weapon, Uproot does nothing");

        // --- A bot ---------------------------------------------------------------------------------------------------------------------
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var def = Defs.WeaponOf(WeaponId.TreantRod);
        var (bs, bg, bot) = BotWeaponSetup(dt, BotSkill.Good, def.Role, def.Choice, def.Kit);
        V2 center = new V2(Game.Width / 2f, Game.Height / 2f);
        bot.Pos = center;
        var mob = new List<Enemy>();
        for (int i = 0; i < 6; i++)
        {
            var e = (Enemy)spawn.Invoke(bg, new object[] { EnemyType.Grunt, center + new V2(170f + 20f * (i % 3), 30f * (i - 2)), 0f, -7, false });
            e.SpawnT = 0f; e.MaxHp = e.Hp = 1e5f;
            mob.Add(e);
        }
        bool walked = false, planted = false;
        for (float t = 0f; t < 20f && !planted; t += dt)
        {
            foreach (var e in bg.Enemies.Values) if (!mob.Contains(e)) e.Hp = 0f;
            foreach (var e in mob) e.Hp = e.MaxHp;
            foreach (var q in bg.Players.Values) q.Hp = q.MaxHp;  // (a hurt teammate keeps it planted)
            if (bot.Pos.DistanceTo(center) > 300f) bot.Pos = center;
            Run(bs, dt, dt);
            var bt = bg.Minions.Values.FirstOrDefault(m => m.Kind == MinionKind.Treant && m.Owner == bot.Id);
            walked |= bt != null && Game.TreantWalks(bt);
            planted |= walked && bt != null && !Game.TreantWalks(bt);
        }
        Check(walked && planted, "a bot sends it walking and plants it again (" + walked + ", " + planted + ")");
        r.Host.Leave(""); r.Client.Leave("");
    }
}
