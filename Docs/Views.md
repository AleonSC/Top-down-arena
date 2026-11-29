# Views: top-down, 3D and first person (design)

Status: **planned** (Nov 29). Nothing built yet; the first-person view (`Game/FirstPerson*.cs`, F8) already exists and is
step 1's starting point.

## Goal

- Play the **whole game** in three views and switch between them at any time, to decide which one to keep:
  **Top-down** (today), **3D** (the same game seen from a tilted camera, with height), **First person** (fully playable).
- First person can also be **asked for by an ability** for a while (e.g. an ult seen through your eyes), decided later.
- Each view is **cleanly separate**: retiring one means deleting its folder and its lines at the seam, nothing else.

## Owner's decisions

| Question | Decision |
|---|---|
| How 3D is built | **Hybrid**: re-project the existing drawing (like first person) so everything works on day one, then swap in real 3D models one thing at a time (like the 3D Engineer) |
| 3D camera | **Tilted overhead**: today's framing with the camera tipped ~45–55°, same controls and aim |
| First person as a mechanic | **Local hook**: an ability can ask for a view for N seconds on your screen only; no rules, network or protocol change |
| Separation | **Folder + one seam**; the view code's `Fp` prefix (clashes with Forbidden Path's `Game.Fp*` in Core) becomes `Pv` (shared projection) and `Fpv` (first person only) |

## Shape

Views are drawing and input only: Core, the network and snapshots never know which view you're in (no protocol bump, ever).

```
Assets/Scripts/Game/Views/
  ViewMode.cs          the seam: ViewMode { TopDown, ThreeD, FirstPerson }, the chosen view (PlayerPrefs "view_mode"),
                       F8 cycles, Settings row; RequestView(mode, seconds) for abilities; CurrentView this frame
  Projection/          shared by 3D and first person (Pv*): a camera (eye, forward, fov), Px/Vtx collected and drawn far
                       to near, near-plane cut, bodies stood up as cards (PvStand/PvFloor/PvStandShot/...), walls and props
                       raised, ToUi and MouseArena through the camera
  Models/              real 3D models drawn through the projection (shaded boxes/beams/cylinders: today's M3*), one
                       registry keyed by thing (class, enemy type, weapon); a thing with a model skips its card
  ThreeD/              the tilted camera: follows today's camera and zoom, tilt setting, aim = mouse ray to the floor
  FirstPerson/         today's FirstPerson*.cs: mouse look, W walks where you look, view-model weapon, threat chevrons, figures
Assets/Resources/Views/<View>/   any textures/materials a view needs (none yet)
```

- **The seam**: the ~30 hook lines in `WorldRenderer.cs`, `Juice.cs`, `PropsLook.cs`, `LightingLook.cs`, `CameraLean.cs`,
  `ArenaApp.cs`, `LaunchBlur.cs`, `WardenLook.cs`, `MenuDrawer.cs` call only `Pv*` (projection) or `ViewMode` members,
  each a no-op in Top-down. CODEMAP gets a "Views" group listing them.
- **Retiring**: drop `FirstPerson/` → remove its `ViewMode` value. Drop `ThreeD/` → same. Drop both → delete `Views/` and
  the hook lines (a `Tools/Views/hooks.sh` lists them).
- **Checks**: Top-down must stay pixel-identical (`Tools/RenderCheck/check.sh` IDENTICAL after each step);
  previews `VIEW=3d[,<tilt>]` and today's `FPV=` render each view with `shot.sh`.

## Steps

1. **Seam and move** (no visible change): `Views/` folders, `ViewMode` (F8 cycles Top-down → First person for now),
   split `FirstPerson.cs` into `Projection/` (shared) and `FirstPerson/`, rename `Fp*` → `Pv*`/`Fpv*`, move `Engineer3D`'s
   `M3*` into `Models/`, `RequestView` with no caller yet. RenderCheck IDENTICAL; FPV previews unchanged.
2. **3D camera**: `ThreeD/` camera over today's follow and zoom, tilt 50° (setting 35–70°), cards leaning back with the
   camera, walls `PvWallH` high, mouse ray aim, ToUi labels, culling by the camera's floor footprint. F8 cycles all three.
   Before/after previews.
3. **3D polish**: shadows under raised bodies, wall tops and edges, lights on the walls, shots at chest height, readable
   telegraphs (floor zones stay flat), the HUD's off-screen arrows.
4. **First models**: the `Models/` registry, the 3D Engineer as its first entry in both views, then the owner picks
   which things get models next (a sheet of previews per batch).
5. **First person, fully playable**: audit and fix what doesn't work yet (ground-targeted abilities and their reticles,
   dashes and leaps, melee reach, interact prompts, map and minimap, downed/spectating, teammates' markers, menus and the
   cursor lock); a test per fix where it touches input.
6. **First person as a mechanic**: the owner picks abilities or ults that call `RequestView(FirstPerson, s)`, with a
   short camera swoop in and out.

## Open questions (for later steps)

- 3D: does the tilt follow your aim (slight lean) or stay fixed? (step 2 previews both)
- First person: keep the top-down minimap in a corner? (step 5)
