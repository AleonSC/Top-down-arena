# The Soldier's animations in the 3D view

**Status: mockups, waiting for the owner's picks (Dec 28).** Everything is behind the `sd...` switches in `Game/Views/Models/SoldierPose3D.cs`, 0 (today's look) in
the game and set only by `Tools/Preview/soldier.sh`. Drawing only: aiming, shots and the protocol don't change.

## What isn't soldier-like today

- One pose for everything: standing, running and shooting all hold the gun level at the chest.
- The stock never reaches the shoulder, the head never comes down to the sights.
- Standing, the feet are side by side and the body is nearly square to the aim (but for the Mender's Bow).
- Running, a full sprint stride under a rigid upper body, the same one while shooting.
- Recoil moves the gun and hands; the shoulders, chest and head stay still.
- The Revolver is held in one hand, the other hanging; the Twin Pistols' arms are locked straight; the Twin Rifle's own hands hang at the hips.
- In the 3D view the Grenade Launcher's and Double Barrel's reloads show nothing.
- Throws (Airstrike's and Supply Drop's flares, Deployable Medkit, Decoy Dummy, Deployable Cover) and calls (Attack Helicopter, Orbital Laser) have no move of the body.

## The options

| Moment | Switch | 1 | 2 |
|---|---|---|---|
| Standing by | `sdReady` | Low ready | Patrol carry |
| Shooting | `sdAim` | Rifleman | Combat crouch |
| Running, not shooting | `sdRun` | Port arms | Low sprint |
| Moving while shooting | `sdGait` | Glide (short, low, quick steps: `WalkMotion.Glide`) | |
| Recoil | `sdKick` | Firm | Heavy |
| Revolver, Twin Pistols | `sdSide` | Two hands, Tucked | Duelist, One-two |
| Twin Rifle's hands | `sdTwin` | Braced | On the straps |
| Reload | `sdLoad` | Eyes down | Eyes up |
| Gestures | `sdAct` | Overarm throw | On the radio |

From the play camera a carry across the body (Patrol, Port arms) reads clearly; a muzzle only pointed down (Low ready) hardly shows.

## To build once picked

- The picked poses always on, the switches and the other poses gone; `sdActAt` set by the real casts.
- The gun comes up when the trigger is pulled, not once the shot has left (the first shot after a carry leaves the aimed muzzle while the gun is still swinging down).
- The Revolver's reload after a fan and the Twin Rifle's get a move of the body too.
