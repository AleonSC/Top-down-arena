# The Soldier's animations in the 3D view

Status: **built** (Dec 2026), as the owner picked on [Soldier animations](https://claude.ai/artifact/T3PvukvHyidKpkGakG7UmH) and
[Soldier ability moves](https://claude.ai/artifact/SBm3do43zoF9ChBXhNATAN).

| Moment | What it does |
|---|---|
| Standing by | Patrol carry: the gun slung low across the body, the head looking about |
| Running, not shooting | Port arms: the gun up across the chest, the shoulders swinging against the hips |
| Shooting | Rifleman: side on, the stock in the shoulder, the cheek on it. The Air Cannon has no stock: on the hip, hauled back while it charges and thrown up by the kick (`AirCannonMoves.cs`). The Scattergun, Flak Cannon and Riot Repeater have moves of their own |
| Moving while shooting | Glide: short, low, quick steps (`WalkMotion.Glide`), whatever the gun |
| Recoil | Heavy: the muzzle climbs, the shoulder goes back, the knees give, each gun by its own weight (`SdHard`) |
| Revolver | The duellist: side on, one straight arm, the other hand behind |
| Twin Pistols | Standing by: low at the hips, now and then a twirl. Running: the arms pump. Shooting: Juggler, one arm shooting, the other throwing its gun up and catching it, feet and shoulders turning with it (`PistolMoves.cs`). Downpour: the whole body over and round, down on bent knees. After a fight: both twirled as they come down. Dodging: tucked to the chest |
| Twin Rifle | Its own moves, a fist on each control grip: One-Two and Blowback (`TwinRifleMoves.cs`, `Docs/TwinRifleRework.md`) |
| Riot Repeater | Its own moves: Lever Action, the gun spun round its lever, and Beanbag (`RiotMoves.cs`, `Docs/RiotRepeaterRework.md`) |
| Double Barrel | Its own moves: the kick, the reload flicked shut with one hand, Both Barrels (`DoubleBarrelMoves.cs`, `Docs/DoubleBarrelRework.md`) |
| Grenade Launcher | Its own moves: Skipping Stones, swung low from the hip, and Danger Close, leaning back to fire straight up (`NadeMoves.cs`, `Docs/GrenadeLauncherRework.md`) |
| Reloads | Eyes down, the left hand from the gun to a pouch and back (Grenade Launcher: its drum swings out; Revolver: after a fan). |
| Throws | Overarm with the left hand: Airstrike, Supply Drop, Armor Drop |
| Calls | The left hand to the helmet's radio: Attack Helicopter, Orbital Laser, Rocket Drop |

Every other ability has a move of its own, for the whole body:

| Ability | Its move |
|---|---|
| Barrier | Drops to a knee and drives a fist into the floor |
| Roar | Curls over a drawn breath, then roars it out, chest out and arms thrown back, as long as the lion does |
| Deployable Cover | Off the floor and the left fist down into it; each march, a palm shoved at the row (`RampartMoves.cs`). Without a gun to hold (the bow, bare hands): an overarm throw |
| Bulldoze | Three charges: shoulder first; the gun swung right round; a flying dropkick and a hard landing (`BulldozeMoves.cs`). Without a gun to swing (the bow, bare hands): rams |
| Fortress | Halt: the gun planted on its butt, the other palm out |
| Juggernaut Suit | Arms out, a jolt as each plate lands, then a heavy squat |
| Mend Pulse | Two thumps on the chest, a fist in the floor; if they stay, both arms thrown down as the loop closes (`HeartMoves.cs`) |
| Adrenaline Shot | An injector flicked from each hand, the last into their own chest, arms thrown wide (`BoosterMoves.cs`) |
| Deployable Medkit | The case slammed down, a pill dropped in and a duck for each, the giant one stuffed in with a boot; blown onto their back (`MortarMoves.cs`) |
| Decoy Dummy | Crouched, its canister pressed to the floor, then a hop back (`WobblerMoves.cs`) |
| Lifeline | Rally: an arm straight up, the hand circling |
| Field Hospital | Points at it, then waves the team in |
| Hazard Foam | A solid sprayer (canister, hose, wand) clamped under the arm like a fire hose, for as long as it lasts |
| Poison Dart | Flicked sidearm from across the chest |
| Claymore | Kneels and slides it out along the floor |
| Tactical Vest | Rips a cord across the chest |
| Deployable Turret, A Literal Tank | Waves it down, then ducks under an arm |

## How it plays

- Drawing only: aiming, shots and messages are as they were. Rounds leave the barrel of the aimed pose, whatever the gun is doing.
- Every Soldier on every screen, from what each screen sees anyway: Fire held, a shot, a reload, an ability's callout.
- The gun comes up when Fire is pressed, and stays up while it's held and 0.7 s after the last shot.
- A throw, a call or a move while shooting keeps the gun up in the right hand; else it hangs low. The Twin Rifle's and Out of Ammo's guns stay on their arms.
- A move begins as the ability is cast, so nothing gets slower. On the run the legs go on running: no kneeling, less of a bow.
- What is thrown leaves the moment it's cast, so the wind-up is short.
- The Twin Pistols (`TwinPistols3D.cs`; first left as they were, animated Dec 29) put the left one on the hip for a cast.
- The Mender's Bow and Out of Ammo keep their own poses but for a cast: the bow
  stays in the left hand and the right one does it, the move the other way round.
- `Game/Views/Models/SoldierPose3D.cs`, the moves in `SoldierCasts.cs`; clips: `Tools/Preview/soldier.sh`.

## Not built

- The looks not picked are in commit `c14f107`: low ready, low sprint, combat crouch, firm recoil, the Revolver in both hands, the Twin Pistols tucked,
  hands on the Twin Rifle's straps, loading with eyes up.
- The ability moves not picked are in commit `57b3d0e`: braced behind the forearm, a war cry, shoulder charge, the dome held up, bursting out of the plates,
  a palm up for the pulse, a shot in the neck, a palm to the floor, the radio for the hospital, the sprayer from the hip, a wrist launcher, an underarm toss,
  slapping the vest, only ducking.
