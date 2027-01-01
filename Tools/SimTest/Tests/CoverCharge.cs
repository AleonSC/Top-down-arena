using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Boss charges into Deployable Cover (CoverStopsCharge, DeployableCover.cs): the Warden's baton charge, the Colossus's, the Duelist's lunge, crossing and
// salute, the Devourer's lunge and a Twin Reaper's reap all end at the plates, with one ring and one rock, and do what they do at a wall; with no row in the way they run on.
static partial class Program
{
    static void CoverChargeTest(float dt)
    {
        ChargeCover(dt, 5, EnemyType.Warden, "the Warden's baton charge", (g, e) =>
        {
            var w = e.Warden;
            w.Stage = WardenStage.Riot; w.Step = 2; w.Turn = WardenTurn.Charge; w.TurnT = 0f; w.TurnLen = 2.1f; w.TransT = w.StunT = 0f; w.LightMode = WardenLight.Off;
            w.CallT = 0f; w.Aux = 0f; w.ChargeLeft = 620f;
        }, e => e.Hp = e.MaxHp * 0.2f, (g, e) => e.Warden.StunT > 0f);
        ChargeCover(dt, 25, EnemyType.Colossus, "the Colossus's charge", (g, e) =>
        {
            var c = e.Colossus;
            c.Slabs.Clear(); c.TransT = c.DazeT = c.HoldT = 0f; c.Stagger = false; c.ChargeLeft = 0f; c.ChargeDir = 0f; c.ChargeWarn = 0.1f; c.TurnT = 0f; c.TurnLen = 20f; c.ActT = 20f;
        }, e => e.Hp = e.MaxHp * 0.9f, (g, e) => e.Colossus.ChargeLeft == 0f && e.Colossus.DazeT == 0f && e.Colossus.Rings.Count > 0);
        foreach (var kind in new[] { DuelDash.Lunge, DuelDash.Cross, DuelDash.Salute })
            ChargeCover(dt, 30, EnemyType.Duelist, "the Duelist's " + kind.ToString().ToLower(), (g, e) =>
            {
                var q = e.Duel;
                q.TransT = q.SaluteT = q.StaggerT = q.Ring = 0f; q.TurnT = 0f; q.TurnLen = 20f; q.Turn = DuelTurn.Rest; q.Blades.Clear();
                q.Dash = kind; q.DashWarn = 0.1f; q.DashFrom = e.Pos; q.DashAng = 0f; q.DashLen = 620f; q.DashDone = 0f; q.Connected = false;
            }, e => e.Hp = e.MaxHp * 0.9f, (g, e) => e.Duel.Dash == DuelDash.None && !e.Duel.Blades.Any(b => b.Pos.X > e.Pos.X + 60f));
        // (A Blade Dancer's lunge is the same dash: a light enemy, so it rings the plate but there's nothing to rock.)
        ChargeCover(dt, 30, EnemyType.BladeDancer, "a Blade Dancer's lunge", (g, e) =>
        {
            if (e.Duel == null) e.Duel = new DuelState();
            var q = e.Duel;
            q.Blades.Clear(); q.Dash = DuelDash.Dancer; q.DashWarn = 0.1f; q.DashFrom = e.Pos; q.DashAng = 0f; q.DashLen = 620f; q.DashDone = 0f;
        }, e => e.Hp = e.MaxHp, (g, e) => e.Duel.Dash == DuelDash.None);
        ChargeCover(dt, 45, EnemyType.Devourer, "the Devourer's lunge", (g, e) =>
        {
            var q = e.Devour;
            q.TransT = q.InhaleT = q.BurrowT = q.JawsT = 0f; q.Turn = DevourTurn.Rest; q.TurnT = 0f; q.TurnLen = 20f; q.ActT = 20f;
            q.Lunging = true; q.LungeWarn = 0.1f; q.LungeFrom = e.Pos; q.LungeAng = 0f; q.LungeLen = 620f; q.LungeDone = 0f; q.LungeRing = false;
        }, e => e.Hp = e.MaxHp * 0.9f, (g, e) => !e.Devour.Lunging);
        ChargeCover(dt, 15, EnemyType.ReaperOfDusk, "a Twin Reaper's reap", (g, e) =>
        {
            var R = g.Reapers;
            R.Trans = 0; R.Turn = ReaperTurn.Reap; R.TurnT = 0f; R.TurnLen = 20f;
            var a = R.ReapA; a.Wait = a.T = a.A = 0f; a.Done = 0; a.Phase = 2; a.Len = a.Left = 620f; R.ReapB.Wait = 20f;
        }, e => e.Hp = e.MaxHp * 0.5f, (g, e) => g.Reapers.ReapA.Phase != 2);
    }

    /// One boss at (420, 450) charging right at a player at (1000, 450), with a row of cover between them and without.
    static void ChargeCover(float dt, int wave, EnemyType type, string what, Action<Game, Enemy> start, Action<Enemy> health, Func<Game, Enemy, bool> ended)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var cast = typeof(Game).GetMethod("CastCover", flags);
        var s = StartScripted(dt, wave, 0);
        var g = s[0].Game; var cg = s[1].Game;
        g.Bot = false; cg.Bot = false;
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Run(s, dt, 15f, () => { var b = Find(s[0], type); return b != null && b.SpawnT <= 0f && g.State == MatchState.Fighting; });
        Run(s, dt, 1f);
        bool boss = Defs.Get(type).IsBoss;
        var e = boss ? Find(s[0], type) : (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", flags).Invoke(g, new object[] { type, new V2(420f, 450f), 0f, 0, false });
        e.SpawnT = 0f;
        V2 from = new V2(420f, 450f), me = new V2(1000f, 450f);
        foreach (bool row in new[] { true, false })
        {
            Action hold = () =>
            {
                foreach (var o in g.Enemies.Values.ToList()) if (o != e && !o.Def.IsBoss) o.Hp = 0f; else if (o != e) o.Pos = new V2(200f, 800f);
                health(e);
                g.Players[1].Pos = me; cg.Players[2].Pos = g.Players[2].Pos = new V2(1000f, 820f);
                g.Players[1].Aim = MathX.Pi;
            };
            foreach (var z0 in g.Zones.Values.Where(q => q.Kind == ZoneKind.Cover)) z0.T = 0f;
            Zone z = null;
            if (row)
            {
                hold();
                cast.Invoke(g, new object[] { g.Players[1], from, false });
                z = g.Zones.Values.First(q => q.Kind == ZoneKind.Cover && q.T > 0f);
                Run(s, dt, 0.6f, null, () => { hold(); e.Pos = from; });
            }
            float plate = me.X - Game.CoverAhead, far = 0f, deep = 0f, t = 0f, endAt = -1f; int rang = 0, rocked = 0; var seen = new HashSet<Effect>();
            e.Pos = e.Disp = from; e.CoverTouchAt = e.RockAt = -9f;
            foreach (var fx in g.Effects) seen.Add(fx);
            start(g, e);
            Run(s, dt, 2f, () => endAt >= 0f && t > endAt + 0.1f, () =>
            {
                hold(); t += dt;
                far = Math.Max(far, e.Pos.X);
                if (row)
                    for (int i = 0; i < Game.CoverPlates; i++)
                        if (Game.CoverStands(z, i, out V2 at, out float face) && Game.CoverTouches(at, face, e.Pos, e.Radius - 2f))
                            deep += dt;
                foreach (var fx in g.Effects)
                    if (seen.Add(fx))
                    {
                        if (fx.Kind == FxKind.CoverHit && fx.Radius > 12f) rang++;
                        if (fx.Kind == FxKind.RockBack && (int)fx.Pos2.Y == e.Id) rocked++;
                    }
                if (endAt < 0f && t > 0.15f && ended(g, e)) endAt = t;
            });
            Console.WriteLine("  {0} ({1}), {2}: got to x {3:0} (the plates at {4:0}), in them {5:0.00} s, rang {6}, rocked {7}, over at {8:0.00} s", what, row ? "a row in the way" : "nothing in the way", row ? "" : "-", far, plate, deep, rang, rocked, endAt);
            if (row)
                Check(far < plate && far > plate - e.Radius - 40f && deep == 0f && rang == 1 && rocked == (boss ? 1 : 0) && endAt > 0f && endAt < 1.6f, what + " ends at the plates: it rings them, " + (boss ? "rocks back " : "") + "and does what it does at a wall");
            else
                Check(far > plate + 40f && rang == 0, "with no row there it runs on");
        }
        s[0].Leave(""); s[1].Leave("");
    }
}
