# Bulwark Barrier rework

**Status: built.** The owner picked `vault` with a throw on the end, and `repulse`. The mockups' code is gone (git history has it).

## Built

- **Fire:** Stab 14 · Stab 14 · Spike 20 (150 px line, stun) · Vault 26 (shoves 160 px) · Shield Throw 20 each on up to 4 enemies (`discus`'s throw), flies home; no guard while away. About 50 DPS on one enemy.
- **Alt:** hold to Brace, let go (or Fire) for Repulse: 200 px, 100°, 10-80 by Ram, up to 16 caught shots sent back for 10 each.
- **Look:** one solid kite shield in the hand, the guard a thin arc of light. Rim Cut, Backhand, Boss Slam, the Shield Bash and the curved wall are deleted.
- Code: `Core/BulwarkBarrier.cs`, `Game/BulwarkBarrierLook.cs`, `Game/Views/Models/BulwarkMoves.cs`, `KmBulwark` in `KnightClips.cs`; test suite `bulwark`.

The rest of this page is the options as offered.

## Before

- Fire: Rim Cut 12 · Backhand 14 · Boss Slam 26 · Shield Throw 18 out, 18 back. About 45 DPS. Alt held: Brace, shots fill Ram; Fire while braced: Shield Bash, 20-110 with Ram.
- The shield is a curved wall of panels sliding round the knight: it hides the body, and the body hardly takes part.

In every option the shield is one solid kite shield in the hand (the `BulwarkKite` part), the 180° guard shows as a thin arc of light, and Ram stays.

## Fire string (one)

| Id | Name | Presses | Total |
|---|---|---|---|
| `breaker` | Breaker | shield punch 12 · rim uppercut 14, tosses them up · leap and crater 40 (75 px, stun 0.6 s) | 66 in 1.4 s, 47 DPS |
| `discus` | Discus | rim cut 12 · full turn 16 (360°, 90 px) · thrown, 20 each on up to 4 enemies, flies home; no guard while away | 48 on one, about 45 DPS |
| `vault` | Vault | two stabs 14 + 14 · spiked into the floor 20 (150 px line) · over it with both boots 26 (shoves 160 px) | 74 in 1.6 s, 46 DPS |

## Alt (any)

| Id | Name | What | Numbers |
|---|---|---|---|
| `plough` | Snowplough | hold to brace and soak; Fire: a charge that carries everyone on the shield and throws them off its end | 300 px, 20-110 with Ram, untouchable |
| `repulse` | Repulse | the shots you stop hang in the light; let go and they all go back in one blast | cone, 200 px, damage by shots held, shove and stun |
| `surf` | Shield Surf | the shield thrown down and ridden through them, then kicked up into the last one | 300 px, no guard, 6 s cooldown |
| `rampart` | Rampart | the shield planted as a wall of light for the whole team; again: kicked out through them, flies home | 116 px wide, 230 px kick, stronger with Ram |
