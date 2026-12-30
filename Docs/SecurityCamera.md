# Security camera

**Status: built** (Nov 30, 2026; all three steps; no protocol change: its state rides the enemy sync's phase and facing). Since Dec 5 cameras are placed by hand in the Cell Editor (CAMERA tool, Docs/Wiring.md); the random corner roll is deleted. Mockup: `Docs/Mockups/security-camera.html` (approximate HTML; the owner picked design A, Dome).

A room hazard: a camera in a room's inner corner sweeps a search light. If it catches a player it calls enemies in near itself. Shooting it down still calls some, but fewer.

## The owner's picks

1. **Look: Dome.** A black dome on a triangular corner plate, a glowing lens that points along the light, and a soft amber light cone (gold idle, red on alarm).
2. **Rules as proposed:**
   - Spawns in an inner room corner in about 1 in 3 rooms, from wave 4.
   - **Lock-on:** when the light touches a player it stops sweeping and follows them; 0.7 s in the light raises the alarm. Stepping out drains the lock (gold ring round the camera).
   - **Alarm:** 4 of the faction's basic enemy come in through red spawn rings near the camera (0.9 s telegraph), then a 3 s cooldown before it sweeps again.
   - **Shot down** (6 hits): it calls 2, then stays a smoking wreck. Coins on kill.
   - It never blocks bullets, and enemies ignore it.

## Steps

1. **Core:** a new `EnemyType` at the end (before `None`); corner placement; sweep, lock, alarm, cooldown and wreck state; the spawn rings (reusing the spawn portal's "loading" ring); snapshot sync and a protocol bump; test suite.
2. **Look:** `Game/SecurityCameraLook.cs`: the dome, cone, lock ring, alarm pulse and wreck; a preview switch; README section.
3. **Bots and tuning:** bots step out of the light or shoot the camera; session report counters.

## As built (Nov 30)

- Core `Core/SecurityCamera.cs`: `EnemyType.SecurityCamera` (planted, not a trap: it has a health bar and is shot down;
  `IsPlanted` keeps it out of the wave count and contact damage), its brain (`CameraSpecial`), `PlantSetCameras` from
  `GridPieces.cs` as a piece is built. Numbers: reach 320 px, a 0.3 rad half cone, a 0.75 rad sweep either side of the
  corner's middle at 0.55 rad/s, the lock follows at 2.4 rad/s, 0.7 s to the alarm, the lock drains at 1/s.
- Six hits: `Combat.cs` `HurtEnemy` counts each hit as 1 (its health is pinned to 6, no wave scaling).
- Look `Game/SecurityCameraLook.cs`: a guest times the lock ring from when it saw the lock begin (the host's T2 isn't
  sent), so its ring can lag a little behind a drain.
- Bots: its light is danger in `BotBosses.cs` (they step out); they shoot it like any enemy.
- Suite `camera`; preview `CAMERA=1` (mode hud).

