# The Soldier's animations in the 3D view

Status: **built** (Dec 2026), as the owner picked on [Soldier animations](https://claude.ai/artifact/T3PvukvHyidKpkGakG7UmH).

| Moment | What it does |
|---|---|
| Standing by | Patrol carry: the gun slung low across the body, the head looking about |
| Running, not shooting | Port arms: the gun up across the chest, the shoulders swinging against the hips |
| Shooting | Rifleman: side on, the stock in the shoulder, the cheek on it. The Flak and Repulsion Cannons have no stock: on the hip |
| Moving while shooting | Glide: short, low, quick steps (`WalkMotion.Glide`), whatever the gun |
| Recoil | Heavy: the muzzle climbs, the shoulder goes back, the knees give, each gun by its own weight (`SdHard`) |
| Revolver | The duellist: side on, one straight arm, the other hand behind |
| Twin Pistols | As they were |
| Twin Rifle | Braced: a fist on each control grip, the knees bent |
| Reloads | Eyes down, the left hand from the gun to a pouch and back (Grenade Launcher: its drum swings out; Double Barrel: it breaks open; Revolver: after a fan). The Twin Rifle's fists haul back as its guns tip up |
| Throws | Overarm with the left hand: Airstrike, Supply Drop, Armor Drop, Deployable Medkit, Decoy Dummy, Deployable Cover |
| Calls | The left hand to the helmet's radio: Attack Helicopter, Orbital Laser, Rocket Drop |

## How it plays

- Drawing only: aiming, shots and messages are as they were. Rounds leave the barrel of the aimed pose, whatever the gun is doing.
- Every Soldier on every screen, from what each screen sees anyway: Fire held, a shot, a reload, an ability's callout.
- The gun comes up when Fire is pressed, and stays up while it's held and 0.7 s after the last shot.
- A throw or a call while shooting keeps the gun up in the right hand; else it hangs low.
- What is thrown leaves the moment it's cast, so the wind-up is short.
- The Twin Pistols, the Mender's Bow and Out of Ammo keep their own poses and only throw and call: the left pistol goes on the hip meanwhile, the bow
  stays in the left hand and the right one throws.
- `Game/Views/Models/SoldierPose3D.cs`; clips: `Tools/Preview/soldier.sh`.

## Not built

- The looks not picked are in commit `c14f107`: low ready, low sprint, combat crouch, firm recoil, the Revolver in both hands, the Twin Pistols tucked or
  punched out in turn, hands on the Twin Rifle's straps, loading with eyes up.

## Moves for the other abilities (mockups, waiting for the owner's picks)

Two ways each ([pick page](https://claude.ai/artifact/SBm3do43zoF9ChBXhNATAN)), in `Game/Views/Models/SoldierCasts.cs`; the game plays neither (`sdAlt` 0). `soldier.sh "<name>|<Role>/<WeaponId>|cast:<AbilityId>|alt=1"` films one.

| Ability | `alt=1` | `alt=2` |
|---|---|---|
| Barrier | A fist to the floor, on a knee | Braced behind the forearm |
| Roar | A war cry, arms wide | Beats its chest, points |
| Bulldoze | Shoulder charge | Gun ram |
| Fortress | Holds it up, a palm to the sky | Halt: the gun planted on its butt, a palm out |
| Juggernaut Suit | Suits up, a jolt a plate, a squat | Curled up, then bursts out |
| Mend Pulse | A hand to the heart, then out to the team | A palm up, pushed twice |
| Adrenaline Shot | A syringe in the thigh | In the neck |
| Lifeline | Rally: an arm up, the hand circling | A palm to the floor, then to the sky |
| Field Hospital | Points, then waves them in | On the radio |
| Hazard Foam | A solid sprayer from the hip | Held like a fire hose |
| Poison Dart | Flicked sidearm | From a wrist launcher |
| Claymore | Slid out from a knee | Tossed underarm |
| Tactical Vest | Rips a cord across the chest | Three slaps |
| Deployable Turret, A Literal Tank | Takes cover | Guides it down, then ducks |
