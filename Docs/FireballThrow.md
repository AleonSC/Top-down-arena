# Fireball rework: new primary looks, and Alt as a throw

**Status: built. The owner picked orbit ("make the flames look better in general") and cursor.** For the Fireball, the Waterball and the Earthball alike.
Code: `Core/BallLob.cs`, `Game/BallOrbitLook.cs`, `Game/BallLobLook.cs`, `Game/Views/Models/EffectFlames.cs`; clips of the game: `Tools/Preview/ballclip.sh primary:Fireball lob:Fireball`.
The looks below that weren't picked stay as mockups: `Tools/Preview/ballmock.sh <look>:<element>` (`Tools/Preview/ShotBallMock.cs`, the game's own 3D draw code; elements 0 fire, 1 water, 2 earth).

## Primary (looks only; tap, charge and damage stay as they are)

- **comet**: strands of the element twine round the ball's tail; a full charge drops hoops behind it.
- **orbit** (picked): three balls circle you; a tap slings the next one, a hold winds all three into one.
- **beast**: the ball unfolds into a phoenix, a water serpent or a stone bull; small on a tap, big when charged.

In all three you swing left, then right, with each tap, and the hand leaves a sweep and a burst.

## Alt: the throw (replaced the Swirl and its Ring of Fire)

Hold Alt to charge the distance, let go to lob the ball; it bursts where it lands.

- **reach**: the spot runs out from you while you hold, 90 to 380 px in 1.2 s, then stays at the far end.
- **swing**: the spot runs out and back, 0.93 s each way, until you let go.
- **cursor** (picked): the spot is your cursor; how far it may go grows while you hold.

Numbers: 70 px blast, 0.55 s in the air, 3 s cooldown.
Fire 45 and burning; water 30, shoves 60 px and soaks for 3 s; earth 45 and stuns 0.6 s (half on heavies, a quarter on bosses).
