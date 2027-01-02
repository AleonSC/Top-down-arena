# Needle Swarm: the DPS Hemomancer's 1st weapon

**Status: built** (protocol 512; its Fire and Alt reworked in protocol 674, picked from `Docs/NeedleSwarmRework.md`). Rules in `Assets/Scripts/Core/Weapons/Hemomancer/NeedleSwarm.cs`, look in
`Assets/Scripts/Game/Views/Models/SwarmMoves.cs`, body moves in `HemoClips.cs` (`HmHold.Swarm`, `HmMove.IronMaiden`), sounds in `SpellWeaponSoundBank.cs`. Test
`Tools/SimTest/run.sh 1 30 needleswarm`; clips of the real game `Tools/Preview/swarmclip.sh <every> [fire] [alt]`.

## Owner's decisions

- A LOT of blood needles in a thick swarm that circles you fluidly.
- Lost needles are siphoned back out of you, and that costs health.
- Needles block enemy bullets and break doing it.
- Fire is **Murmuration**, the Alt is **Iron Maiden** (picked on the page, Jan 1). They replaced the tendrils that wrapped enemies and the fan of needles.

## How it's built

- The host keeps only numbers: the needle count (`Player.NsCount`), how long the flock is out and where its head is (`FlockT`, `NsFlock`), the cage's cooldown (`MaidenCool`). Every screen
  flies the needles itself from those, so 160+ needles cost nothing on the wire. A broken needle, a cut enemy, the cage and its two blows are `FxKind.NeedleSwarm` (`Game.NsFxBreak` ... `NsFxBack`).
- Blocking: an enemy shot coming in through the ring (72 px) stops; under 35% of a full swarm round you only some do (`NsBlocks`). With the flock out a quarter of the swarm stays; in the cage none does.
- The flock follows your cursor at 820 px/s and flies a slowly turning figure of eight over it (`FlockLoop`), crossing it twice a lap. It cuts `FlockBehind` s behind its head, where the needles are.
- The look: each move only says where each needle should be (`NsSpot`), and springs take it there, so the ring, the flock and the cage pour into each other.
- Each cut adds the Hemomancer's bleed, whose fifth stack bursts (the Hemophilia card); extra projectiles make both hit harder, a thin swarm weaker.

## Numbers

160 needles (+20 per extra projectile, and 15% harder), siphoned at 32/s for 0.14% max health each, none under the blood floor. Fire: 30 a pass, 36 px either side, 0.7 s a lap (two passes), 420 px reach.
Alt: 104 px, holds at 0.5 s, 80 at 1 s, 80 at 1.38 s, Fire back at 1.75 s, 10 s cooldown. Under half a swarm both hit for less, down to nothing. Area upgrades widen the flock and the cage.
