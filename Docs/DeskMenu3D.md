# 3D desk menu: Who's playing? on a real 3D desk, then a digital main menu (design)

Status: **built** (`Game/DeskScene.cs`, `Game/DeskMenu.cs`), not yet seen in Unity. Version 2: the standby screen, the hard drive
unit, the floating disks, the zoom and the digital menu replaced version 1 (the whole 2D menu shown on the glass).
Mockup of version 1 (approximate, WebGL): https://claude.ai/artifact/MdSkqHVzGvfgc2mFHp7KBT.

## Cream computer, made in Blender (Dec 24)

Picked from three looks (graphite, cream, clear shell): the **cream** one, with **a real mouse on the right instead of the trackpad**.
Built (`DeskCream.cs`, `DeskMouse.cs`, `Shaders/Desk.shader`, `Shaders/DeskLights.shader`; made by `Tools/Blender/Desk/`):

- **Baked from the game's own camera.** That camera hardly moves (the sway, the zoom in), so each part (room, stand, computer, keyboard, keys, rack)
  keeps the picture Blender rendered of it from there, laid back onto its real shape; parts stay separate, so nothing is missing behind
  one when the view shifts. One file, `Resources/Desk/CreamDesk.bytes`: pictures and shapes. (Reading its pictures needs Unity's image conversion module, now in `Packages/manifest.json`.)
- **Two pictures a part**: the lamps' light, and the LEDs' in white, coloured live from the phone's hue; the bloom, haze and dark corners
  are in them. No real-time lights are needed for it.
- **Still live**: the glass, the disks, the phone's screen, the clicks, the zoom (their places are unchanged), keys that press and light under the
  pointer, the servers' blinking lights, the drive's read and ready lights, the rack's rim.
- **The mouse** slides as yours does (0.11 across and 0.09 along the desk each way, so it stays off the keyboard), its shadow and its lead with it; its left button dips as you click.
- **F1, World: Cream 3D desk (Blender)** goes back to the desk built in code (PlayerPrefs `desk_cream`), which also shows if the file or shader can't be used.

### Light, disk box and keyboard lead (Jan 2)

- **The overhead light shines down over the computer**: its beam showed only behind the monitor. It now comes down in front too (thin over the
  glass, so the screen stays readable), warm like its light, which is five times stronger on the monitor's top, the keyboard and the mat.
- **The disk rack is a box of the computer's own cream plastic** (`desk.py`'s `caddy`), not smoked acrylic: eight slots between leaning dividers.
  Each disk stands in a slot, leaning back (they leaned forward and hung loose), its corner cut, its face shaded as the room lights it
  (`DeskRack.cs`: `RackSlotZ`, `RackSlotOf`, `DrawRackShade`). The slots' places are in both `desk.py` (`SLOTS`) and `DeskRack.cs`: keep them equal.
- **The keyboard's coiled lead plugs in**: out of the keyboard's back into a KEYBOARD socket on the drive's front (`coiled_lead`, `PORT`).

## Shooting stars and a UFO (Nov 29)

The synthwave sky has visitors (`SynthSkyVisitors.cs`): a shooting star streaks across it every six seconds or so (some slots stay
quiet), and about every minute and a half a UFO glides across under the title, in front of the sun, bobbing, rim lights chasing, in
the LED hue. Off with effects off.

## Phone and LED colour; wider racks (Nov 29)

A phone lies diagonally on the desk's left front, a hue circle on its screen (`DeskPhone.cs`); hover lights it, click opens
a hue ring in a loadout window that recolours every LED live (the Server room's lights and strips, the underglow, the light bar,
the rack's and trackpad's rims and their glows), remembered in PlayerPrefs `desk_hue` (default the original cyan); RESET, DONE,
Esc. The Server room has seven wider cabinets (156 px) instead of nine.

## Overhead light cone (Nov 29)

A spot light out of view above the computer shines straight down on the desk in an 18° cone (shadows on), and the cone shows as
a soft beam of pale haze, bright at the top fading to the desk (`DeskLightCone.cs`; drawn on the UI under the menus, as the
built-in pipeline has no volumetric light).
## Server racks: glass doors, LEDs, solid bases (Nov 29)

The Server room's racks have glass doors (a faint teal tint, a sheen, a dark frame with a lit edge, a handle) over cyan LED
strips down both inner edges and along the top that wash the servers' faces; the doors are 128 px wide, and the racks share one
solid perforated base running the whole row, flush with the floor's seam (`DeskBgServer`).

## Trackpad (Nov 29; the old desk's only since Dec 24)

The keyboard has a trackpad module on its right end (`DeskTrackpad.cs`): a dark glass pad in a cyan rim and two buttons, a
small glowing dot on it following the mouse.

## Disk rack and light bar (Nov 29)

A smoked disk rack left of the PC holds a neat row of floppies on end, one a profile (up to 8) with its own disk art from
the carousel's atlas (`RackSlot`, `DrawDeskRackFaces`); the carousel stays put away in it until it's clicked
(hover lights the rack's rim, lifts the disks in a ripple and names it; Enter or an arrow key opens it too). Out, the carousel
rises from below, with glowing arrows floating beside the middle disk (the old ‹ › keys are gone) and a BACK key (Esc) that
puts it away; the far disks fade out harder (cubed, gone past 2.7). A tall cyan neon light bar right of the PC balances the
rack (`DeskRack.cs`).

## The idea

Who's playing? is a **real Unity 3D scene**: a CRT monitor on a **hard drive unit** with a floppy slot in its front, a keyboard,
and the profiles' **floppy disks floating in an arc** in front of the desk. The monitor shows a **standby screen** until a disk
is picked. The picked disk flies into the drive, the drive reads it, then the camera **zooms into the monitor** until the glass
fills the screen, and the **digital main menu** takes over, drawn flat. Eject plays it backwards.

## Owner's picks

| Question | Pick |
|---|---|
| Scope | Who's playing? and the main menu. The lobby and runs are unchanged. |
| Standby screen | Dim CRT with a slowly drifting VECTOR SECTOR logo, STANDBY and a blinking INSERT DISK line |
| Disks | Real 3D floppies floating in a curved row in front of the desk, gently bobbing, separate from the monitor (v3: flat cards up close, as the 2D carousel) |
| After the zoom | A new digital CRT menu: PLAY / JOIN GAME / WIKI / SETTINGS / QUIT keys down the left, the page each opens in the middle (the bay's own pages), the profile card and EJECT DISK on the right |
| Menu look (Nov 28) | **Synthwave Horizon in blue** (picked from three renders, https://claude.ai/artifact/Fx2ScDTvTH75Z3FAUWDZAc): striped sun (with a soft glow that swells on the beat) behind a chrome title, an equalizer of the music behind wireframe mountains, neon grid floor; slanted program keys on glass; the idle screen spins your disk; PLAYER ONE with an XP ring and records |
| Keyboard | Kept: keys press as you type, its lit keys work |
| 2D menu | Retired for now with the rest of the 2D game (Dec 29): the flat machine's code stays, and the **3D DESK** switch to it is hidden until `Flat2D` (`Game/Views/ViewMode.cs`) is true again |

## How it works

- **Built in code, no scene assets**, like the rest of the game: `DeskScene` builds its meshes (`DeskBox`, `DeskCurvedGlass`), with
  its own perspective camera on layer 31, drawn over the main camera. Built-in pipeline: `Standard` and `Unlit/Texture`, kept in
  builds by the two materials in `Resources/Desk/`. No physics module, so clicks use our own ray maths.
- **Textures drawn by the UI code**: the glass (standby, or the menu while zooming), the key faces and the disk faces are each a
  screen-sized `RenderTexture` the menu code draws into on Repaint (`DrawDeskTextures`). The disk faces are the carousel's own
  disk art (`DrawCarDisk`, easter eggs included).
- **The carousel** keeps its state and input (`whoCarPos`, arrows, wheel, drag, Manage, New profile); `PlaceDeskDisks` lays the
  disks on the arc from it, and `DrawDeskCarousel` (in place of `DrawCarousel`) takes clicks on their projected outlines.
- **The disk going in** (`StartDeskLoad`, from `StartProfTrIn`; 4.2 s): lift, fly and tip flat to the slot, slide in (1.6 s), the
  read light blinking amber with READING <name>… on the glass, READY (2.5 s), the zoom into the glass (2.9-4.2 s) with the menu
  on it. The glass's bulge flattens during the zoom and the zoom ends with the glass exactly where the UI canvas sits, so the
  cut to the flat menu is clean. **Eject** (`StartDeskEject`, from `StartProfEject`; 3.1 s) plays it backwards. Any key skips: the rest fast-forwards in 0.5 s, silently (`deskFf`), as the 2D move.
- **Its own moves**: the digital menu (`DrawDeskSynth`) is under the lobby's CRT glass (`DrawLobbyCrtGlassNow`). New run from it skips the runs box growing to the window (that move is the flat machine's way into the
  digital world): the camera tips down to the grid (`DrawDeskNewRunWipe` → `DrawDeskGridDive`, DeskGridLobby.cs), then the link log and
  power-on play as usual. Join and Continue (`LobbyEnter`) grow the card out of the digital menu instead of the machine.
- **Keys**: Enter / Space load the middle disk, ← → turn the carousel, N new profile, Delete ejects, Esc quits. No number-key
  shortcuts for the menu's programs (owner, Nov 28: they're often ability keys); the menu's keys slide out and shine on hover.
- **Previews**: `Tools/Preview/desk3d.sh <name> [open|hue|load,<s>|eject,<s>]` draws the 3D scene itself with the game's shaders; the digital menu (`shot.sh x menu`; `DESK=0` the old machine) and the standby
  screen (`DESK=standby[,load|eject,<s>] shot.sh x menu`) are plain UI and render.

## Version 3 (Nov 28): front-on, flat disks, backdrops

Built from the mockup (approximate, WebGL): https://claude.ai/artifact/63FpHZF3GixKARvqLkajLe

- The camera looks down at the desk from above and in front (`DeskDir` (0, 0.5, -1); front-on was tried, owner went back to this on Nov 29).
- The disks are flat cards up close in front of the camera, laid out as the 2D carousel (`DeskCarRect` from `CarRect`,
  `DeskCarPose` at `DeskCarDepth`), endless, dimmer toward the ends; the picked one flies from the middle into the drive,
  growing to its real size and tipping flat (`DeskDiskPath`). Their faces are unlit (the glass's material), so the label art isn't
  washed out by the lamp; the side disks' fade is drawn into the face (`DeskDisk.dim`).
- Who's playing?'s keys and windows are the lobby loadout's (`DeskWho.cs`): ‹ ›,
  MANAGE PROFILES / INSERT DISK / NEW PROFILE, RENAME / DELETE under the disk, the name box.
- Backdrops (`DeskBackdrops.cs`), a random one each game start: Synth horizon (the menu's scene, `DrawSynthScene`),
  Midnight study, Deep field, Rainy night, Server room; the desk top and lamp take its colours.

## Floor lower, racks on bases (Nov 29)

The floor is at y −5 (`DeskFloorY`), so the cabinet runs down out of the bottom of the view; the floor meets the Server room's
wall at the foot of the racks, which now stand on plinths with a lit lip, a vented kick plate and feet (`DeskBgServer`).

## Brighter, a floor (Nov 29)

The strip's lights are brighter (4.5, reaching 3.6). The cabinet now stands on a floor (`DeskFloorY` −2, a dark kick strip at
its foot): big dark glossy tiles with fine grout and a polished sheen (`DressDeskFloor`, `DeskFloorTexture`), running back to the
Server room's wall, the lights pooling on it.

## Underglow, real light (Nov 29)

The drawn glow (the lip's emission, the cabinet's gradient skins, the UI halo) was too much and didn't wrap round the ledge. The
strip is now real light: 7 spot lights under the front of the ledge and 4 under each side, in the gap between the ledge's edge
and the cabinet, pointing down and a little in, per-pixel (`LightRenderMode.ForcePixel`) so all of them light the cabinet.

## Underglow, seen (Nov 29)

The cabinet's front sits behind the menu's keys and its sides face away from the camera, so its glow didn't show. Now the lip's
front face glows from its foot (where the strip hides), and the light spilling out under the lip is drawn on the UI under the
menus (`DrawDeskUnderglowHalo`, as the neon sign's halo).

## Underglow, light only (Nov 29)

The strip itself is gone; only its light shows: the cabinet's front and sides glow cyan, brightest under the lip and fading
down, evenly along their whole length (`DeskGlowSkin` with the `DeskGlowRamp` emission map), plus the three point lights.

## Underglow, steady (Nov 29)

The underglow no longer follows the music: one LED strip all the way round under the top's lip, a steady, brighter cyan
(emission ×4, lights 3 and 2.4).

## Cabinet (Nov 29)

The legs became a solid graphite cabinet set back 0.3 under the top's layered apron (`BuildDeskLegs`): three doors with slim
handles, plain sides, running down out of view; the underglow's lights sit just outside it under the lip and wash down its face.

## Underglow (Nov 29)

Neon tubes along the foot of the stand's apron and three point lights under it (`DeskUnderglow.cs`), synced to the music: the
bass pulses their brightness, a beat flashes them toward white, the mids drift them from cyan to violet; at rest a soft cyan
breathing slowly.

## Legs, front cut (Nov 29)

The desk top now ends just in front of the mat (z −3.9 to −0.5) and stands on a dark metal frame (`BuildDeskLegs`): an apron
round the front and sides, four square legs running down out of view, a crossbar between the front pair.

## Narrower stand (Nov 29)

The desk is 6.8 wide (3.4 either side, was 18), a stand just wider than the mat; its texture tiles 1.15 × 2 to keep its size.

## Computer and keyboard forward (Nov 29)

The monitor, drive and keyboard move 1 unit toward you on the desk (`DeskMonFront` −1.3, `DeskDriveFront` −1.45, `DeskKb` z
−2.7); the mat reaches from z −3.85 to the desk's back edge. The camera is unchanged, so they sit a little lower and larger.

## Desk mat (Nov 29)

A dark placemat under the drive and the keyboard (`BuildDeskMat`): a near-black pad from just in front of the keyboard to the
desk's back edge, with a faint stitched rim.

## Desk forward (Nov 29)

The desk's back edge is at the drive's front (z −0.5), about the middle of the view (canvas y ~360); the backdrop quad reaches
further down (centre y 1.2, half height 6.3) to fill the space behind it.

## Keyboard back, fancy desk, server room (Nov 29)

The keyboard is back, just in front of the drive (`DeskKb` z −1.7, above the side disks in the view); the desk top is dark
gunmetal with a carbon weave, panel seams and glowing cyan circuit traces (`DressDeskTop`, `DeskTopTexture`, an emission map,
tiled 3 × 2); the backdrop is the Server room (`deskBg = 4`). The camera is back above and in front (`DeskDir` (0, 0.5, −1)).

## Desk back, closer, rainy window (Nov 29)

The owner's follow-up to D: the desk top is back (reaching toward the camera, under the disks), the camera closer (4.0 units
above and below the look point, looking down a little: canvas y ~20 to ~356 for the monitor and drive), the disks a little
smaller and lower (`DeskCarRect`: 0.84 of the 2D size, 88 px down). The backdrop is always Rainy night (`deskBg = 3`), its quad
sized so the window shows above the desk's back edge. Still no keyboard or neon sign.

## Floating layout (Nov 29)

Picked D of https://claude.ai/artifact/GWzchH2Vi6VvtAfRH6RWRy to declutter: no desk top, keyboard or neon sign (not built;
`BuildDeskKeyboard`, `BuildDeskNeonSign` kept unused for now). The monitor and drive float front-on in the top of the view
(`DeskLook`, `DeskDir`, a farther camera: canvas y ~20 to ~305), the disks under them (`DeskCarRect` 70 px below the 2D
carousel's place). The backdrop quad is larger so the farther camera never sees its edge. Delete and N still work from the real keyboard.

## Neon sign (Nov 28)

Picked B of the lamp mockups (https://claude.ai/artifact/63FpHZF3GixKARvqLkajLe): the hexagon and chevron as a standing neon sign
left of the monitor (`DeskNeonSign.cs`); the tubes are emissive with a point light, the halo is drawn on the UI (no bloom in the
built-in pipeline), and it flickers now and then.

## The lobby (Nov 28)

With the switch on, New run tips the menu's camera down to look straight at its grid (`DeskGridLobby.cs` `DrawDeskGridDive`, in
place of the scan wipe; the owner first had it zoom into the sun, then picked this), and the lobby sits over that grid seen from
above with a digital animation (`DrawGridLobby`). The lobby's boxes and the menu's panels are see-through (`LobbyBoxAlpha`,
`LobbyKit.WashAlpha`).

## Smoothness (Nov 28)

- Who's playing?'s keys and windows fade out as the disk lifts (`DrawDeskWhoLeaving`) and back in after an eject, instead of cutting.
- The menu is drawn once, out of sight, while the drive reads (`DeskMenuWarmAt`), so its first draw isn't a hitch as the zoom starts;
  the desk's clock steps at most 1/30 s, so a hitch pauses the move instead of jumping it.
- The grid dive: one CRT glass stays on throughout (it used to fade with the menu and cut back in at 1.2 s); the grid no longer pops
  rows and columns in as it tips (`DrawGridAt`); it is straight down by 1 s, so the lobby's grid fades in over the same grid.
- The lobby's first-frame costs moved out of the dive: the loadout preview (`ShowcaseHeldBack`, until 1.3 s), the lobby's first draw
  (`WarmLobbyDraw` at 1.6 s, during the log), and the network address lookup (on a worker thread, `LookUpAddresses`). The power-on's
  reveal cuts the grid's lines to the opening band.

## Open questions

- The disks' arc shows up to about 7 at once; with many profiles, should it fade more toward the ends?
- Should the menu's title glass and keys boot on one by one after the zoom?
