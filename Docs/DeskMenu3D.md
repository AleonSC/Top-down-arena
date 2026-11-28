# 3D desk menu: Who's playing? and the main menu on a real 3D monitor (design)

Status: **steps 1-5 built in one go** (`Game/DeskScene.cs`), not yet seen in Unity. Changes from the plan: the whole menu, carousel included, is on the glass (it "hovers on the window"), so the 2D drive animation plays there and the 3D drive light follows it; the menu keys are **1-4** (F1 is the dev menu and F2 the log folder); not done yet: a glass sheen and replacing the 2D machine's own monitor on the glass.
Mockup (approximate, WebGL): https://claude.ai/artifact/MdSkqHVzGvfgc2mFHp7KBT.

## The idea

Who's playing? and the main menu stop being a flat drawing of the machine and become a **real Unity 3D scene**: a CRT
monitor on a desk with the floppy drive in its chin, and a keyboard in front of it. The monitor fills most of the view.
Its glass shows the same screens as today (Who's playing?, the disk read, VECTOR SECTOR: ARENA, the main menu, the bay's
Play / Join game / Wiki / Settings pages), drawn by the existing code into a texture on the curved glass.

## Owner's picks

| Question | Pick |
|---|---|
| Scope | Who's playing? + the main menu. Play, Join game, Wiki and Settings keep their current screens, shown on the 3D monitor. The lobby and runs are unchanged. |
| Keyboard | **Live keys**: lit menu keys you can click, and every key presses down when you type on your real keyboard |
| Profile disks | **The current carousel** (`DiskCarousel.cs`), floating over the scene in front of the monitor, not physical 3D disks |
| 2D menu | Kept. A **2D / 3D toggle at the top left of the main menu** switches between today's flat machine and the desk |

## How it works

- **Built in code, no scene assets.** The game has no scenes, prefabs or models: `ArenaApp` makes its own orthographic
  camera and draws everything in `OnGUI`. The desk follows suit: `DeskScene` builds its meshes in code (rounded-box bezel,
  curved screen grid, chin, drive plate, slot, keycaps, desk), with a second, **perspective camera** that renders only
  while the desk is up (its own layer, culling mask). `OnGUI` still draws on top, so the carousel, cursor and toasts are
  unchanged.
- **Built-in render pipeline.** `Packages/manifest.json` has no SRP, so the desk uses `Standard`, `Unlit/Texture` and the
  built-in lights (a spot lamp, the screen's blue point light, a dim fill). A build strips shaders nothing references,
  so `Resources/` gets one material per shader the desk uses.
- **The CRT glass is a `RenderTexture`** (1280 × 960). In `OnGUI`'s Repaint, the monitor's screen content (today's
  `DrawMonitor` glass, the Who's playing? title and READY lines, `MenuMachine`'s bay) is drawn with
  `RenderTexture.active` set to it and a pixel matrix of its size, and then put back. Scanlines, vignette and the
  power-off squash are drawn into the same texture, so no custom shader is needed.
- **No physics module** (not in the manifest), so clicking keys and the eject button uses ray-against-box maths of our
  own, not colliders.
- **The disk going in.** `ProfileTransition` carries the disk from the carousel to the drive. In 3D, the slot's screen
  spot comes from projecting the 3D slot (`WorldToScreenPoint`); the 2D disk flies there, shrinks to the slot's
  on-screen width and slides in under a 3D lip, then the drive's 3D light blinks amber (`DriveSlot` states) and turns
  green. Eject (`DiskEject.cs`) plays it backwards from the same spot.
- **Keys.** Keycap tops are small textures drawn once with the game's fonts (VT323, Rajdhani), lit ones with an emissive
  map. The lit keys map to the actions that already exist:

  | Key | Who's playing? | Main menu |
  |---|---|---|
  | ESC | Quit | Quit |
  | 1 / 2 / 3 / 4 | — | Play / Join game / Wiki / Settings |
  | ← → | Turn the carousel | — |
  | ↑ ↓ | — | Move between menu keys |
  | ENTER / SPACE | Load the middle disk | Open |
  | N | New profile | — |
  | DEL | — | Eject |

- **Toggle.** `Profile` (or the machine's settings file, wherever `Reduced effects` lives) gets a `DeskMenu` flag,
  default on, flipped by a `DkSwitch` at the main menu's top left (2D | 3D). Reduced effects keeps the desk but stills
  the camera sway and screen flicker.
- **Previews.** `Tools/Preview` has no 3D renderer, so it keeps drawing the 2D menu and can draw the CRT texture flat
  (`DESK=glass`) to check the glass content. The 3D scene itself can only be seen in Unity.

## Steps

1. **Desk scene and toggle**: `DeskScene.cs` (meshes, materials in `Resources/`, lights, perspective camera, slow sway with
   the mouse), shown on Who's playing? and the main menu when the toggle is on; the 2D / 3D switch at the main menu's
   top left, saved. The glass is plain dark for now. Stubs for the new Unity members in `Tools/Preview/Stubs.cs`.
2. **The CRT glass**: the screen content drawn into the `RenderTexture` on the curved glass (scanlines, vignette, power
   on and off); the 2D machine's own monitor isn't drawn while the desk is up. Preview `DESK=glass`.
3. **Carousel and drive**: the carousel floats over the desk; the disk boot sequence and eject aim at the projected
   3D slot; the drive light, lip and eject button in 3D (eject button clickable).
4. **Live keyboard**: keycaps with labels, press animation from real key presses and clicks, the key map above, hover
   glow, key click sounds from `MenuSoundBank`.
5. **Polish**: the load-in (`WhoBoot`) as a camera move in from the dark with the screen powering on, screen light
   flicker on the desk, glass sheen, the case drop replaced by the menu booting on the glass, README and CODEMAP.

## Open questions

- Monitor model: graphite CRT like today's `PcMonitor` (as in the mockup), or another look?
- Should the camera sway with the mouse, and how much?
