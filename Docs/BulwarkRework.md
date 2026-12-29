# Bulwark Barrier rework

**Status: mockups, nothing built yet.** Waiting for the owner's picks: one Fire string, any Alts.
Pick page: https://claude.ai/artifact/BL7t7p9SyNTkfxMg5TduAE. The clips are the game's own 3D drawing, acted out by `Tools/Preview/ShotBulwark.cs` (`Tools/Preview/bulwark.sh 1 breaker discus vault plough repulse surf rampart`);
the game's code only has empty hooks for it (`BulwarkMock...`, partial methods), to go when the moves are built. All numbers are first guesses.

## Today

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
