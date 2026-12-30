using System;
using System.Linq;
using System.Collections.Generic;
using Arena;

// The Security Camera (Core/SecurityCamera.cs, Docs/SecurityCamera.md): planted in a room's corner, it sweeps, locks on,
// raises the alarm (four of the faction's basic enemy), rests; shot down in six hits it calls two and leaves a wreck.
static partial class Program
{
    static void SecurityCameraTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 6 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        Action noPicks = () => { foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; } };
        Run(s, dt, 20f, () => g.State == MatchState.Fighting && g.Wave == 6, noPicks);
        foreach (var gg in new[] { g, cg }) { gg.Diff.Set(DiffKnob.ArenaExpanding, 1f); gg.Expanded.Clear(); gg.Nodes.Clear(); gg.ExpandOpen = true; }
        Run(s, dt, 0.6f, () => cg.Expanded.Count == CoreBoxes, noPicks);
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        var me = g.Players[1]; var friend = g.Players[2];
        Action clear = () => { foreach (var o in g.Enemies.Values) if (o.Type != EnemyType.SecurityCamera) o.Hp = 0f; };
        Action park = () => { me.Pos = me.Disp = new V2(-4000f, -4000f); friend.Pos = friend.Disp = new V2(-4000f, -3000f); };  // (out of every light)

        // Planted in a corner of the room, looking in; not counted for the wave.
        var box = g.Expanded[0];
        Func<ExpansionRoom, Enemy> plant = b => g.PlaceCamera(new V2(b.X + 34f, b.Y + 34f), MathX.Tau / 8f, 1f);
        var cam = plant(box);
        clear(); park();
        Run(s, dt, 0.2f, null, noPicks);
        bool corner = cam != null && (Math.Abs(cam.Pos.X - box.X) < 40f || Math.Abs(cam.Pos.X - (box.X + box.W)) < 40f) && (Math.Abs(cam.Pos.Y - box.Y) < 40f || Math.Abs(cam.Pos.Y - (box.Y + box.H)) < 40f);
        V2 ahead = cam != null ? cam.Pos + V2.FromAngle(cam.Ang) * 60f : V2.Zero;
        bool looksIn = cam != null && ahead.X > box.X && ahead.X < box.X + box.W && ahead.Y > box.Y && ahead.Y < box.Y + box.H;
        Check(corner && looksIn && Game.IsPlanted(EnemyType.SecurityCamera) && !Game.IsTrap(EnemyType.SecurityCamera), "a camera is planted in a room's corner, looking in, and doesn't count for the wave");

        // It sweeps, within its corner's arc.
        float a0 = cam.Facing, widest = 0f;
        for (int f = 0; f < 240; f++) { park(); clear(); Run(s, dt, dt, null, noPicks); widest = Math.Max(widest, Math.Abs(MathX.WrapPi(cam.Facing - cam.Ang))); }
        Check(Math.Abs(MathX.WrapPi(cam.Facing - a0)) > 0.3f && widest <= Game.CamSweepHalf + 0.02f && cam.Phase == Game.CamSweep, "its light sweeps the room, within its arc");
        var ce = cg.Enemies.Values.FirstOrDefault(x => x.Type == EnemyType.SecurityCamera);
        Check(ce != null && MathX.AngleWithin(ce.Facing, cam.Facing, 0.25f), "the friend's game sees the camera and where its light points");

        // Caught in the light: locked on, then the alarm, then four of the basic enemy come in, then it rests.
        Func<int> callers = () => g.Enemies.Values.Count(x => x.Type != EnemyType.SecurityCamera && x.Hp > 0f && x.Pos.CloserThan(cam.Pos, 260f));  // (near it: the wave goes on spawning elsewhere)
        clear(); Run(s, dt, 0.1f, null, noPicks);
        int before = callers();
        bool locked = false, alarm = false;
        for (float t = 0f; t < 1.5f && !alarm; t += dt)
        {
            me.Pos = me.Disp = cam.Pos + V2.FromAngle(cam.Facing) * 160f; friend.Pos = friend.Disp = new V2(-4000f, -3000f);
            Run(s, dt, dt, null, noPicks);
            locked |= cam.Phase == Game.CamLock;
            alarm = cam.Phase == Game.CamAlarm;
        }
        park();
        Run(s, dt, Game.CamTelegraph + 0.2f, null, noPicks);
        int came = callers() - before;
        Check(locked && alarm && came == Game.CamAlarmCount && cam.Phase == Game.CamRest, "caught in the light it locks on, raises the alarm, and four enemies come in (" + came + ")");
        clear(); park();
        Run(s, dt, Game.CamCooldown + 0.2f, null, noPicks);
        Check(cam.Phase == Game.CamSweep, "after the alarm it rests, then sweeps again");

        // A short look drains away: no alarm.
        clear();
        for (float t = 0f; t < 0.35f; t += dt) { me.Pos = me.Disp = cam.Pos + V2.FromAngle(cam.Facing) * 160f; Run(s, dt, dt, null, noPicks); }
        bool held = cam.Phase == Game.CamLock && cam.T2 > 0.2f;
        park();
        Run(s, dt, 0.8f, null, noPicks);
        Check(held && cam.Phase == Game.CamSweep && cam.T2 <= 0f && callers() == 0, "stepping out of the light drains the lock, with no alarm");

        // Shot down: six hits whatever they hit for, two called in, a wreck left.
        var hurt = typeof(Game).GetMethod("HurtEnemy", flags);
        clear(); Run(s, dt, 0.1f, null, noPicks);
        int before2 = callers();
        for (int k = 0; k < Game.CamHits - 1; k++) hurt.Invoke(g, new object[] { cam, 9999f, 1 });
        bool standing = cam.Hp > 0f;
        hurt.Invoke(g, new object[] { cam, 1f, 1 });
        Run(s, dt, 0.3f, null, noPicks);
        bool gone = !g.Enemies.ContainsKey(cam.Id) || cam.Hp <= 0f;
        bool wreck = g.Effects.Any(x => x.Kind == FxKind.CameraWreck) && cg.Effects.Any(x => x.Kind == FxKind.CameraWreck);
        Check(standing && gone && callers() - before2 == Game.CamDownCount && wreck, "shot down in six hits it calls two and leaves a wreck (on both screens)");

        // Shot down by a zone's damage (Dec 2 2026 crash: the backup spawned inside TickZones' loop over Enemies, "Collection was
        // modified"): the backup waits for the kill sweep, so the loop goes on.
        var cam2 = plant(g.Expanded[1]);
        clear(); Run(s, dt, 0.1f, null, noPicks);
        Func<int> near2 = () => g.Enemies.Values.Count(x => x.Type != EnemyType.SecurityCamera && x.Hp > 0f && x.Pos.CloserThan(cam2.Pos, 260f));
        int before3 = near2();
        cam2.Hp = 1f;
        g.AddZone(ZoneKind.WorldTree, me, cam2.Pos, 60f, 2f);
        string threw = null;
        try { Run(s, dt, 0.3f, null, noPicks); } catch (Exception ex) { threw = ex.GetType().Name + ": " + ex.Message; }
        Check(threw == null && (!g.Enemies.ContainsKey(cam2.Id) || cam2.Hp <= 0f) && near2() - before3 == Game.CamDownCount,
            "shot down by a zone it still calls two, with no crash in the zone tick (" + (threw ?? "ok") + ")");
        foreach (var x in s) x.Leave("");
    }
}
