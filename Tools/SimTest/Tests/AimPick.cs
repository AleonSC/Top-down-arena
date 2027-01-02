using System.Linq;
using System;
using Arena;

// The aim pick (AimPick.cs): a placed or targeted ability's key brings up a ghost and spends nothing; Fire casts it at the
// cursor (no shot); the key again, Parry (no shield) or CancelPicks (Esc) put it away with nothing spent; with the setting off
// the key casts at once; Ally ghosts pick the player nearest the cursor.
static partial class Program
{
    static void AimPickTest(float dt)
    {
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Mage", Role.Dps, 0, 3, Kit.Soldier);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 3, Kit.Soldier);
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        Run(new[] { host, client }, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        int cid = cg.MyId;
        var cme = g.Players[cid];
        g.DevSetGod(1, true); g.DevSetGod(cid, true);
        g.AimPicksOn = true;

        V2 mePos = new V2(400f, 450f), cPos = new V2(400f, 650f);
        var hin = new PlayerInput { AimAt = new V2(600f, 450f) };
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
        Func<int> walls = () => g.Zones.Values.Count(z => z.Kind == ZoneKind.GustGate && z.Owner == 1);
        Action press = () => { hin.Ability = true; frames(1); hin.Ability = false; frames(1); };
        Action click = () => { hin.Fire = true; frames(1); hin.Fire = false; frames(1); };
        Action rclick = () => { hin.Parry = true; frames(1); hin.Parry = false; frames(1); };
        g.Zones.Clear(); g.Bullets.Clear();
        me.Slots[0].Id = AbilityId.GustGate; me.Slots[0].Charges = 1; me.Slots[0].Timer = 0f;
        frames(2);

        press();
        Check(g.AimPickSlot == 0 && walls() == 0 && me.Slots[0].Charges == 1, "the key brings up the ghost and spends nothing");
        Check(g.AimPickSpot(me, mePos + new V2(1000f, 0f)).DistanceTo(mePos + new V2(Game.GgReach, 0f)) < 0.5f, "the ghost stops at the spell's reach");
        press();
        Check(g.AimPickSlot < 0 && walls() == 0 && me.Slots[0].Charges == 1, "the key again cancels, nothing spent");

        press();
        hin.Parry = true; frames(1);
        Check(g.AimPickSlot < 0 && !me.Parrying && me.Slots[0].Charges == 1, "right click cancels, without raising the shield");
        frames(3);
        Check(!me.Parrying, "holding the right click that cancelled doesn't raise the shield");
        hin.Parry = false; frames(1);

        press();
        Check(g.CancelPicks() && g.AimPickSlot < 0 && me.Slots[0].Charges == 1, "Esc (CancelPicks) cancels, nothing spent");
        Check(!g.CancelPicks(), "nothing up: Esc is left to the pause menu");

        int shots = g.Bullets.Values.Count(b => b.Owner == 1);
        press();
        hin.Fire = true; frames(1);
        var m = g.Zones.Values.FirstOrDefault(z => z.Kind == ZoneKind.GustGate && z.Owner == 1);
        Check(m != null && m.Pos.DistanceTo(hin.AimAt) < 1f && me.Slots[0].Charges == 0 && g.AimPickSlot < 0, "the click casts it at the cursor and spends the charge");
        frames(10);
        Check(g.Bullets.Values.Count(b => b.Owner == 1) == shots, "the click (held) fires no shot");
        hin.Fire = false; frames(1);

        // No charge: the key does nothing.
        press();
        Check(g.AimPickSlot < 0, "on cooldown the key brings up no ghost");

        // The setting off: the key casts at once.
        g.Zones.Clear(); me.Slots[0].Charges = 1; me.Slots[0].Timer = 0f;
        g.AimPicksOn = false;
        press();
        Check(g.AimPickSlot < 0 && walls() == 1, "with the setting off the key casts at once");
        g.AimPicksOn = true;

        // Aeroaegis: the ghost picks the player nearest the cursor.
        me.Slots[0].Id = AbilityId.Aeroaegis; me.Slots[0].Charges = 1; me.Slots[0].Timer = 0f;
        hin.AimAt = cPos + new V2(20f, 0f);
        press();
        Check(g.AimPickSlot == 0 && g.AimPickAlly(me, hin.AimAt) == cme, "Aeroaegis' ghost goes to the teammate under the cursor");
        Check(g.AimPickAlly(me, mePos) == me, "...and to you with the cursor on you");
        click();
        Check(me.Slots[0].Charges == 0 && g.AimPickSlot < 0, "the click casts it");

        // A non-aimed ability (Barrier) still casts on the key.
        me.Slots[0].Id = AbilityId.Barrier; me.Slots[0].Charges = 1; me.Slots[0].Timer = 0f;
        press();
        Check(g.AimPickSlot < 0 && me.Slots[0].Charges == 0, "an ability round you casts on the key, as before");

        // A press-again ability: the first press aims; with it out, the key releases it as before (no ghost).
        var ult = me.Slots[Upgrades.UltSlot];
        ult.Id = AbilityId.WarStandard; ult.Charges = 1; ult.Timer = 0f;
        hin.AimAt = mePos + new V2(100f, 0f);
        hin.Ultimate = true; frames(1); hin.Ultimate = false; frames(1);
        Check(g.AimPickSlot == Upgrades.UltSlot, "a banner's key brings up its ghost");
        click(); frames(30);
        Check(g.AimPickSlot < 0 && g.BannerPress(me, Upgrades.UltSlot), "the click throws the banner");
        hin.Ultimate = true; frames(1); hin.Ultimate = false; frames(1);
        Check(g.AimPickSlot < 0 && !g.BannerPress(me, Upgrades.UltSlot), "with the banner up its key lifts it, no ghost");

        // A dash with a slam shows the slam's ring where you land (bigger with your cards).
        Check(Game.AimSpecOf(AbilityId.LeapSlam).Radius > 0f && Game.AimSpecOf(AbilityId.Blink).Radius == 0f, "Leap Slam's ghost has its slam ring, Blink's none");

        // Airstrike: the ghost is the jet's lane, and the cast bombs that same lane.
        me.Slots[0].Id = AbilityId.Airstrike; me.Slots[0].Charges = 1; me.Slots[0].Timer = 0f;
        hin.AimAt = mePos + new V2(300f, 120f);
        g.Effects.Clear();
        press();
        Check(g.AimPickSlot == 0 && Game.AimSpecOf(AbilityId.Airstrike).Shape == Game.AimShape.Lane, "Airstrike's ghost is a lane");
        bool lane = g.AirLane(me.Pos, me.Aim, hin.AimAt, false, out V2 flare, out V2 from, out V2 to);
        click(); frames(2);
        var run = g.Effects.FirstOrDefault(e => e.Kind == FxKind.Airstrike && e.Color.A > 0.75f);
        Check(lane && flare.DistanceTo(hin.AimAt) < 0.5f && run != null && run.Pos.DistanceTo(from) < 1f && run.Pos2.DistanceTo(to) < 1f, "the jet flies the lane the ghost showed, the same way");

        // Every table entry is a real ability.
        Check(Game.AimSpecs.Keys.All(id => id != AbilityId.None && Upgrades.Ability(id) != null), "every ghost is for a real ability");
        host.Leave(""); client.Leave("");
    }
}
