using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// Deployable Cover's placing (DeployableCover.cs): the key brings up a ghost facing your aim, snapped to the 41 px grid within
// 240 px; Parry and the wheel turn it 45 degrees at a time; Fire plants it there facing that way (no shot, no shield); a spot on
// another cover, in a wall or on a player is refused and spends nothing; the key again cancels; at the cap the oldest may be
// planted over (it folds); a client's plant reaches the host with its facing (Msg.Ability's cast-from).
static partial class Program
{
    static void CoverPickTest(float dt)
    {
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Tank", Role.Tank, 0, 3, Kit.Soldier);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 3, Kit.Soldier);
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        Run(new[] { host, client }, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        int cid = cg.MyId;
        var cme = g.Players[cid];
        g.DevSetGod(1, true); g.DevSetGod(cid, true);
        Check(me.Slots[0].Id == AbilityId.DeployableCover && cme.Slots[0].Id == AbilityId.DeployableCover, "both play Deployable Cover");

        V2 mePos = new V2(400f, 450f), cPos = new V2(400f, 650f);
        var hin = new PlayerInput { AimAt = new V2(900f, 450f) };
        var cin = new PlayerInput { AimAt = new V2(900f, 650f) };
        Action<int> frames = n =>
        {
            for (int f = 0; f < n; f++)
            {
                foreach (var e in g.Enemies.Values) { e.FireT = 99f; e.Pos = new V2(1500f, 300f); }
                me.Pos = mePos; cme.Pos = cPos;
                if (cg.Players.ContainsKey(cid)) cg.Players[cid].Pos = cPos;
                host.Poll(); client.Poll();
                g.FixedStep(dt, hin);
                cg.FixedStep(dt, cin);
                Nap(1);
            }
        };
        Func<List<Zone>> covers = () => g.Zones.Values.Where(z => z.Kind == ZoneKind.Cover && z.T > 0f).OrderBy(z => z.Id).ToList();
        g.Zones.Clear(); g.Bullets.Clear();
        me.Slots[0].Charges = 2; me.Slots[0].Timer = 0f;
        frames(2);

        // The key: the ghost comes up, facing your aim, snapped; nothing spent.
        hin.Ability = true; frames(1); hin.Ability = false; frames(1);
        Check(g.CoverPickSlot == 0 && Math.Abs(g.CoverPickRot) < 0.01f && covers().Count == 0 && me.Slots[0].Charges == 2,
            "the key brings up the ghost facing your aim, and spends nothing");
        var spot = g.CoverPickTarget(me, hin.AimAt);
        V2 want = Game.CoverSnap(mePos + new V2(Game.CoverReach, 0f));
        Check(spot.Ok && spot.At.DistanceTo(want) < 0.01f && Math.Abs(spot.At.X / Game.CoverGrid - Math.Round(spot.At.X / Game.CoverGrid)) < 1e-4f,
            "past 240 px the ghost stops at your reach, on a grid point");
        var near = g.CoverPickTarget(me, mePos + new V2(110f, 30f));
        Check(near.At.DistanceTo(Game.CoverSnap(mePos + new V2(110f, 30f))) < 0.01f, "nearer in, it snaps under the cursor");

        // Turning: Parry and the wheel, 45 degrees a step; Parry doesn't raise the shield.
        hin.Parry = true; frames(1);
        Check(Math.Abs(g.CoverPickRot - MathX.Pi / 4f) < 0.01f && !me.Parrying, "Parry turns the ghost 45 degrees (the shield stays down)");
        hin.Parry = false; frames(1);
        g.CoverTurn(1); g.CoverTurn(-1); g.CoverTurn(1);
        Check(Math.Abs(g.CoverPickRot - MathX.Pi / 2f) < 0.01f, "the wheel turns it a step each way");

        // Fire plants it there, facing that way, and doesn't shoot.
        int shots = g.Bullets.Values.Count(b => b.Owner == 1);
        hin.Fire = true; frames(1); hin.Fire = false; frames(2);
        var c0 = covers().FirstOrDefault();
        Check(c0 != null && c0.Pos.DistanceTo(want) < 0.01f && Math.Abs(c0.Aim - MathX.Pi / 2f) < 0.01f, "the click plants it on the ghost's grid point, facing the ghost's way");
        Check(me.Slots[0].Charges == 1 && g.CoverPickSlot < 0 && g.Bullets.Values.Count(b => b.Owner == 1) == shots, "it spends a charge, the pick ends, no shot is fired");
        frames(10);
        Check(g.Bullets.Values.Count(b => b.Owner == 1) == shots, "holding Fire after the click doesn't shoot until you let go");

        // A spot over that cover is refused and spends nothing; the key again cancels.
        hin.Ability = true; frames(1); hin.Ability = false; frames(1);
        g.CoverPickRot = MathX.Pi / 2f;
        Check(g.CoverPickTarget(me, hin.AimAt).Why == "ON A COVER", "the same spot again: ON A COVER");
        hin.Fire = true; frames(1); hin.Fire = false; frames(1);
        Check(covers().Count == 1 && me.Slots[0].Charges == 1 && g.CoverPickSlot == 0, "a click there plants nothing and spends nothing");
        Check(g.CoverBlocked(mePos + new V2(8f, 0f), 0f) == "ON A PLAYER", "on top of a player: ON A PLAYER");
        Check(g.CoverBlocked(new V2(g.ArenaMin.X + 4f, 450f), 0f) == "OFF THE FLOOR", "over the arena edge: OFF THE FLOOR");
        V2 beside = want + new V2(0f, Game.CoverHalf * 2f);
        Check(g.CoverBlocked(beside, MathX.Pi / 2f) == null, "end to end with it (two cells along): free, so covers line up into a wall");
        hin.Ability = true; frames(1); hin.Ability = false; frames(1);
        Check(g.CoverPickSlot < 0 && me.Slots[0].Charges == 1, "the key again cancels, keeping the charge");

        // At the cap, the oldest can be planted over: it folds.
        for (int k = 0; k < 2; k++)
        {
            me.Slots[0].Charges = 2;
            hin.Ability = true; frames(1); hin.Ability = false;
            hin.AimAt = mePos + new V2(-Game.CoverReach, -120f + k * 240f);
            frames(1);
            hin.Fire = true; frames(1); hin.Fire = false; frames(2);
        }
        Check(covers().Count == 3 && g.CoverFolds(me) == covers()[0], "three standing: the next would fold the oldest");
        me.Slots[0].Charges = 2;
        hin.AimAt = new V2(900f, 450f);
        hin.Ability = true; frames(1); hin.Ability = false; frames(1);
        g.CoverPickRot = MathX.Pi / 2f;
        Check(g.CoverPickTarget(me, hin.AimAt).Ok, "so its own spot is free to plant over");
        hin.Fire = true; frames(1); hin.Fire = false; frames(2);
        var now = covers();
        Check(now.Count == 3 && now.Any(z => z.Id != c0.Id && z.Pos.DistanceTo(want) < 0.01f) && !now.Any(z => z.Id == c0.Id), "the oldest folds and the new one stands in its place");

        // A client's plant reaches the host with its facing.
        g.Zones.Clear();
        cme.Slots[0].Charges = 2; cme.Slots[0].Timer = 0f;
        frames(10);
        cin.Ability = true; frames(1); cin.Ability = false; frames(1);
        Check(cg.CoverPickSlot == 0, "the client's game shows its own ghost");
        cg.CoverTurn(-1);
        V2 cwant = cg.CoverPickTarget(cg.Players[cid], cin.AimAt).At;
        cin.Fire = true; frames(1); cin.Fire = false; frames(6);
        var cc = covers().FirstOrDefault(z => z.Owner == cid);
        Console.WriteLine("  cover pick: client wanted ({0:0},{1:0}), host planted ({2:0},{3:0}) facing {4:0.00}", cwant.X, cwant.Y, cc != null ? cc.Pos.X : 0f, cc != null ? cc.Pos.Y : 0f, cc != null ? cc.Aim : 0f);
        Check(cc != null && cc.Pos.DistanceTo(cwant) < 0.01f && Math.Abs(cc.Aim + MathX.Pi / 4f) < 0.01f, "the host plants the client's cover on its ghost's grid point, facing its way");

        host.Leave(""); client.Leave("");
    }
}
