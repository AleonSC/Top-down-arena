using System.Linq;
using System;
using Arena;

// The Tank Soldier's Bulldoze ("Three Downs", Docs/BulldozeRework.md): three charges, a press each, pressed as a player would.
static partial class Program
{
    static void BulldozeTest(float dt)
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
        var reset0 = typeof(Game).GetMethod("ResetBullLocal", inst);
        g.Enemies.Clear();
        Func<EnemyType, V2, Enemy> foe = (type, at) =>
        {
            var e = (Enemy)spawnFoe.Invoke(g, new object[] { type, at, 0f, 0, false });
            e.SpawnT = 0f; e.Speed = 0f; e.MaxHp = e.Hp = 1e5f; e.Pos = at; e.FireT = 99f;
            return e;
        };
        // one in each charge's way, one only the landing reaches, a heavy beside the first, one nobody reaches
        V2[] home = { new V2(70f, 8f), new V2(215f, -50f), new V2(380f, 6f), new V2(480f, 88f), new V2(95f, -30f), new V2(200f, 190f) };
        var foes = home.Select((h, i) => foe(i == 4 ? HeavyFoe() : EnemyType.Grunt, c + h)).ToArray();
        bool key = false; V2 aim = c + new V2(600f, 0f);
        Action hold = () =>
        {
            foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Any(e => e.Id == id)) g.Enemies.Remove(id);
            foreach (var q in g.Players.Values) if (q != me) { q.Pos = new V2(40f, 40f); q.InvulnT = 1f; }
            me.Hp = me.MaxHp; me.FireCd = 1f;
            foreach (var e in foes) e.FireT = 99f;
        };
        Func<PlayerInput> input = () => new PlayerInput { AimAt = aim, Ability = key };
        Action<float> go = t =>
        {
            for (int i = Math.Max(1, (int)Math.Round(t / dt)); i > 0; i--)
            {
                hold();
                s[0].Poll(); s[0].Game.FixedStep(dt, input()); s[0].Game.Update(dt);
                for (int k = 1; k < s.Length; k++)
                    Step(s[k], dt);
            }
        };
        Action press = () => { key = true; go(dt); key = false; go(dt); };
        Action reset = () =>
        {
            go(0.8f);  // (whatever was still going)
            reset0.Invoke(g, null); g.Effects.Clear(); g.Bullets.Clear();
            me.Pos = c; me.InvulnT = 0f; aim = c + new V2(600f, 0f);
            me.Slots[0].Id = AbilityId.Bulldoze; me.Slots[0].Charges = 1; me.Slots[0].Timer = 0f; me.Slots[1].Id = AbilityId.None;
            for (int i = 0; i < foes.Length; i++) { foes[i].Pos = c + home[i]; foes[i].Hp = foes[i].MaxHp; foes[i].KnockLeft = V2.Zero; foes[i].StunT = foes[i].FrozenT = 0f; }
        };
        Func<int, float> hurt = i => (foes[i].MaxHp - foes[i].Hp) / me.Stats.DmgMult;
        Func<int, float, bool> took = (i, d) => Math.Abs(hurt(i) - d) < 0.6f;
        Func<Session, int> charges = x => x.Game.Effects.Count(e => e.Kind == FxKind.BullCharge);

        reset(); press();
        Check(charges(s[0]) == 1 && me.Slots[0].Charges == 0 && me.InvulnT > 0.2f, "the first press charges, spends the use and can't be hurt");
        Check(hurt(0) == 0f, "nobody's hit before it gets to them");
        go(0.3f);
        Check(Math.Abs(me.Pos.X - c.X - 145f) < 12f, "it carries you 145 px (" + (me.Pos.X - c.X) + ")");
        Check(took(0, 35f) && took(4, 35f) && hurt(1) == 0f && hurt(5) == 0f, "the shoulder hits those in its way for 35 (" + hurt(0) + ", " + hurt(4) + ")");
        go(0.25f);
        Check(foes[0].Pos.DistanceTo(c + home[0]) > 50f && foes[4].Pos.DistanceTo(c + home[4]) < 5f, "it throws them aside, but not a heavy");
        Check(charges(s[1]) == 1, "other screens see the charge");
        float timer = me.Slots[0].Timer;
        press(); go(0.3f);
        Check(charges(s[0]) == 2 && me.Slots[0].Charges == 0 && me.Slots[0].Timer < timer && g.BullLeft == 1, "pressed again it charges again, and costs nothing");
        Check(took(1, 45f), "the clothesline reaches wider, for 45 (" + hurt(1) + ")");
        press(); go(0.25f);
        Check(took(2, 70f) && hurt(3) == 0f, "the dropkick hits for 70 (" + hurt(2) + ")");
        go(0.25f);
        Check(foes[2].StunT > 0.2f, "and stuns");
        Check(took(3, 35f) && took(2, 70f), "its landing hits those round it for 35, and the kicked ones no more (" + hurt(3) + ", " + hurt(2) + ")");
        Check(Math.Abs(me.Pos.X - c.X - 450f) < 30f, "450 px in all (" + (me.Pos.X - c.X) + ")");
        press(); go(0.3f);
        Check(charges(s[0]) == 3, "there is no fourth");

        reset(); press(); go(0.08f); press();
        Check(charges(s[0]) == 1, "pressed too soon, the next waits");
        go(0.25f);
        Check(charges(s[0]) == 2, "and goes as the charge ends");

        reset(); press(); go(0.24f + Game.BullWindow + 0.1f); press(); go(0.2f);
        Check(charges(s[0]) == 0 || g.Effects.All(e => e.Kind != FxKind.BullCharge || (int)Math.Round(e.Radius) % 10 == 1), "left too long, the other charges are gone");
        me.Slots[0].Charges = 1; g.Effects.Clear(); press();
        Check(g.Effects.Any(e => e.Kind == FxKind.BullCharge && (int)Math.Round(e.Radius) == 11), "and the next use begins with the shoulder");

        reset(); press(); go(0.3f); aim = me.Pos + new V2(0f, -400f); float y = me.Pos.Y; press(); go(0.3f);
        Check(y - me.Pos.Y > 120f, "each charge goes where you aim");

        reset(); me.Pos = new V2(Game.Width - 60f, c.Y); press(); go(0.3f);
        Check(me.Pos.X <= Game.Width && !float.IsNaN(me.Pos.X), "it stops at the arena's edge");
        s[0].Leave(""); s[1].Leave("");
    }
}
