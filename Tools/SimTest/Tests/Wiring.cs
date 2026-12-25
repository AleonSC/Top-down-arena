using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Wiring (Core/Wiring.cs, Docs/Wiring.md) and placed cameras (SecurityCamera.cs PlantSetCameras): rows that turn and mirror, the
// editor's problems, a built cell's plate, door and camera on both machines, the door shut until a player stands on its plate,
// open on every game, held open while someone is in its way, then shut again.
static partial class Program
{
    static void WiringTest(float dt)
    {
        // Rows: a door turns as two points and keeps its swing; a mirror flips its swing. Cameras, plates and doors are no room traps.
        var row = Wiring.Door(300, 200, 300, 400, 1, -1);  // (swings to the right, away from its plate)
        var cell = CellGen.Empty("Wiring rows");
        cell.SetTraps = new[] { row, Wiring.Plate(100, 250, 100, 100, 1), Wiring.Camera(120, 40, 45), Wiring.Door(150, 500, 300, 500, 2, -1), Wiring.Lever(420, 500, 2) };
        var m = CellLayouts.Mirrored(cell).SetTraps[0];
        Check(m[1] == 300 && m[3] == 300 && m[2] == 200 && m[4] == 400 && m[6] == 1, "a mirrored door keeps its ends' heights and swings the other way");
        Check(RoomTraps.SetTrapsOf(cell.SetTraps, 0).Count == 0, "cameras, plates and doors are not room traps");
        Check(Wiring.FreeChannel(cell.SetTraps) == 3, "the next free wire skips the ones in use");
        var probs = CellLayoutEdits.Problems(cell);
        Check(!probs.Any(p => p.Contains("door") || p.Contains("camera")), "a wired door and a camera by a wall have no problems (" + string.Join("; ", probs) + ")");
        var bad = CellGen.Empty("Wiring problems");
        bad.SetTraps = new[] { Wiring.Door(300, 200, 300, 400), Wiring.Door(100, 100, 100, 200, 3), Wiring.Camera(300, 300) };
        probs = CellLayoutEdits.Problems(bad);
        Check(probs.Any(p => p.Contains("has no wire")) && probs.Any(p => p.Contains("which no plate or lever powers")) && probs.Any(p => p.Contains("camera") && p.Contains("no wall")),
            "the editor flags an unwired door, a wire with no plate and a camera with no wall (" + probs.Count + ")");

        // In play: a Mono piece built over the cell.
        int before = CellLayouts.All.Length;
        int li = CellLayouts.Add(cell);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 6 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var s = new[] { host, client };
        try
        {
            WaitForGame(host, client, dt);
            var g = host.Game; var cg = client.Game;
            Action calm = () => { foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; } foreach (var id in g.Enemies.Keys.ToList()) if (g.Enemies[id].Type != EnemyType.SecurityCamera) g.Enemies.Remove(id); };
            Run(s, dt, 20f, () => g.State == MatchState.Fighting && g.Wave == 6, calm);
            foreach (var gg in new[] { g, cg }) { gg.Diff.Set(DiffKnob.ArenaExpanding, 1f); gg.Expanded.Clear(); gg.Nodes.Clear(); gg.ExpandOpen = true; }
            Run(s, dt, 0.6f, () => cg.Expanded.Count == CoreBoxes, calm);
            g.Enemies.Clear();
            var me = g.Players[1];
            me.Hand[0] = (int)Expansion.MakePieceCard(PieceShape.Mono);
            var spot = Expansion.PlacementsFor(g.Expanded, PieceShape.Mono).First();
            ForceCells(spot.Rooms[0], li);
            g.PlayPieceCard(0, spot.Orient, spot.X, spot.Y);
            Run(s, dt, 1f, () => g.Expanded.Count == CoreBoxes + 1 && cg.Expanded.Count == CoreBoxes + 1, calm);
            for (int i = 0; i < g.Expanded.Count; i++) { var r = g.Expanded[i]; r.Unseen = false; g.Expanded[i] = r; }
            Run(s, dt, 0.3f, null, calm);

            var hw = g.CurrentWorld; var cw = cg.CurrentWorld;
            var hDoor = hw.Shifts.FirstOrDefault(x => x.IsDoor); var cDoor = cw.Shifts.FirstOrDefault(x => x.IsDoor);
            Check(hw.Plates.Length == 1 && cw.Plates.Length == 1 && hDoor != null && cDoor != null && hDoor.Hinge.CloserThan(cDoor.Hinge, 0.01f) && hw.Plates[0].Channel == hDoor.DoorChannel,
                "the built cell has its plate and door, on the same wire, in the same place on both machines");
            var cams = g.Enemies.Values.Where(e => e.Type == EnemyType.SecurityCamera).ToList();
            Check(cams.Count == 1, "the cell's placed camera is planted, and no random one (" + cams.Count + ")");
            if (cams.Count == 1)
            {
                var cam = cams[0];
                Check(Math.Abs(cam.CamSweepHalf - 45f * (float)Math.PI / 180f) < 0.01f && V2.FromAngle(cam.Ang).Dot(cam.Pos - new V2(spot.Rooms[0].X + spot.Rooms[0].W / 2f, spot.Rooms[0].Y + spot.Rooms[0].H / 2f)) < 0f,
                    "it sweeps its own 45 degrees and looks into the room (" + cam.Pos + ")");
            }
            if (hDoor == null || cDoor == null || hw.Plates.Length != 1)
                return;
            V2 doorMid = hDoor.Hinge + V2.FromAngle(hDoor.DoorAng) * (hDoor.DoorLen / 2f);
            V2 away = hw.Plates[0].Mid + new V2(0f, hw.Plates[0].Max.Y - hw.Plates[0].Min.Y);
            cg.Me.Pos = away;
            Run(s, dt, 0.3f, null, calm);
            Check(hDoor.DoorOpen == 0f && cDoor.DoorOpen == 0f && cg.InShiftWall(doorMid, 4f) && g.InShiftWall(doorMid, 4f), "the door stands shut: a wall on both machines");
            var steerF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            Func<V2, bool> steerWall = at => ((LayoutDef)typeof(Game).GetProperty("SteerPlan", steerF).GetValue(g)).Solids.Any(o => o.Round ? o.Pos.CloserThan(at, o.R) : Math.Abs(o.Pos.X - at.X) <= o.HW && Math.Abs(o.Pos.Y - at.Y) <= o.HH);
            V2 openMid = hDoor.DoorPose(1f).Mid;
            Check(steerWall(doorMid) && !steerWall(openMid), "enemies route round the shut door: a wall across its doorway in their floor plan");

            cg.Me.Pos = hw.Plates[0].Mid;
            Run(s, dt, 0.8f, null, calm);
            Check(g.WirePowered(hDoor.DoorChannel) && cg.WirePowered(cDoor.DoorChannel), "a player on the plate powers its wire, on the client too");
            Check(hDoor.DoorOpen == 1f && cDoor.DoorOpen == 1f && !cg.InShiftWall(doorMid, 4f), "the door swings open on both machines (" + hDoor.DoorOpen + ", " + cDoor.DoorOpen + ")");
            Check(!steerWall(doorMid) && steerWall(openMid), "open, its doorway is clear in their plan and the swung leaf is a wall");

            cg.Me.Pos = doorMid;  // (stand where the shut door goes, off the plate)
            Run(s, dt, 2.5f, null, calm);
            Check(!g.WirePowered(hDoor.DoorChannel) && hDoor.DoorOpen > 0.5f, "off the plate, it won't close on someone in its way: it swings back open (" + hDoor.DoorOpen.ToString("0.00") + ")");

            cg.Me.Pos = away;
            Run(s, dt, 2f, null, calm);
            Check(hDoor.DoorOpen == 0f && cDoor.DoorOpen == 0f && cg.InShiftWall(doorMid, 4f), "with the way clear it swings shut again, on both machines");

            // A lever: the client flips it by Interact; on until flipped back, its door open meanwhile, on both machines.
            var hDoor2 = hw.Shifts.Where(x => x.IsDoor).Skip(1).FirstOrDefault(); var cDoor2 = cw.Shifts.Where(x => x.IsDoor).Skip(1).FirstOrDefault();
            Check(hw.Levers.Length == 1 && cw.Levers.Length == 1 && hDoor2 != null && cDoor2 != null && hw.Levers[0].Channel == hDoor2.DoorChannel, "the cell's lever is built on both machines, on its door's wire");
            if (hDoor2 == null || cDoor2 == null || hw.Levers.Length != 1)
                return;
            V2 lever = hw.Levers[0].Pos;
            cg.Me.Pos = lever + new V2(Wiring.LeverReach + 60f, 0f);
            Run(s, dt, 0.2f, null, calm);
            Check(cg.LeverNear(cg.Me.Pos) < 0, "out of reach, there's no lever to flip");
            cg.Me.Pos = lever + new V2(40f, 0f);
            Run(s, dt, 0.2f, null, calm);
            cg.PullLever();
            Run(s, dt, 0.8f, null, calm);
            Check(g.LeverOn(0) && cg.LeverOn(0) && g.WirePowered(hDoor2.DoorChannel) && cg.WirePowered(cDoor2.DoorChannel), "the client flips the lever on: on for everyone, its wire powered");
            Check(hDoor2.DoorOpen == 1f && cDoor2.DoorOpen == 1f, "its door swings open on both machines");
            cg.Me.Pos = away;
            Run(s, dt, 2f, null, calm);
            Check(g.LeverOn(0) && hDoor2.DoorOpen == 1f && cDoor2.DoorOpen == 1f, "it stays on with no one by it: the door stays open");
            cg.Me.Pos = lever + new V2(40f, 0f);
            Run(s, dt, 0.2f, null, calm);
            cg.PullLever();
            cg.PullLever();  // (a double press inside the lever's cooldown counts once)
            Run(s, dt, 0.3f, null, calm);
            cg.Me.Pos = away;
            Run(s, dt, 2f, null, calm);
            Check(!g.LeverOn(0) && !cg.LeverOn(0) && hDoor2.DoorOpen == 0f && cDoor2.DoorOpen == 0f, "flipped back off, its door swings shut again on both machines");

            // The world built again (a room added, an edit): a lever at the same place on the same wire keeps its state.
            cg.Me.Pos = lever + new V2(40f, 0f);
            Run(s, dt, 0.2f, null, calm);
            cg.PullLever();
            Run(s, dt, 0.5f, null, calm);
            cg.Me.Pos = away;
            Run(s, dt, 0.3f, null, calm);
            var expF = typeof(Game).GetField("expWorld", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            expF.SetValue(g, null); expF.SetValue(cg, null);
            Run(s, dt, 0.3f, null, calm);
            Check(g.CurrentWorld != hw && g.LeverOn(0) && cg.LeverOn(0), "a world built again keeps the lever on, on both machines");

            // The host decides each door's swing: a guest's door follows the host's even when its own view would say otherwise.
            var hd = g.CurrentWorld.Shifts.First(x => x.IsDoor); var cd = cg.CurrentWorld.Shifts.First(x => x.IsDoor);
            hd.DoorOpen = 1f; hd.DoorHeld = Wiring.HoldOpen;
            Run(s, dt, 0.15f, null, calm);
            Check(cd.DoorOpen > 0.2f, "a guest's door eases toward the host's swing (" + cd.DoorOpen.ToString("0.00") + ")");
        }
        finally
        {
            CellLayouts.ClearForced();
            while (CellLayouts.All.Length > before)
                CellLayouts.Remove(CellLayouts.All.Length - 1);
            CellLayouts.ForgetTurned();
            host.Leave(""); client.Leave("");
        }
    }
}
