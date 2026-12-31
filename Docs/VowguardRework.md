# Vowguard rework (design)

Status: **mocked up** (Dec 31), waiting for the owner's pick. What's in the game is `Docs/Vowguard.md`.

## Mockups
Pick one Fire and one Alt (`Tools/Preview/vowmock.sh`, clips on the pick page: <https://claude.ai/artifact/7QwoWfqM37Xpt9WAmrFBhr>). Together they replace the two stances, the player-built chains and
the chain editor: a new Alt takes the stance switch's key. Numbers are first guesses.

| Id | Fire | What | Numbers |
|---|---|---|---|
| `rebound` | Rebound | cut, backhand, then the shield is thrown: it ricochets through enemies to a hurt ally and flies home; two-handed cut while it's away | 16 / 16, shield 14 on 3 foes, heal 10 + short ward, ~60 DPS |
| `thorn` | Shield and Thorn | shield stays up and blocks the front, blade thrusts over the rim; 5 stopped shots load the Vow Lance | thrust 14 (~3/s), lance 60 over 340 px, heals 14 on allies it crosses |
| `seal` | Threefold Vow | each of three cuts draws a side of a triangle of light; the third closes it | cuts 14, seal 34 inside, stun 0.6 s, launch, allies inside heal 14 + regen |

| Id | Alt (in place of the stance switch) | What | Numbers |
|---|---|---|---|
| `oathbond` | Oathbond | vow to an ally: your hits heal them, part of the shots on them go to your shield; press again to leap to them | ~12 s, lasts 8 s, the landing ring knocks foes away |
| `intercede` | Intercede | swap places with an ally; you arrive shield raised, then shove; they get a ward and speed; a downed ally is pulled to you, half revived | ~12 s, guard 1 s |
| `rampart` | Rampart | the shield slammed down as a crescent wall of light; sword two-handed; press again to burst it forward and call the shield back | ~8 s, 170 px, stops shots, regen 3/s behind, burst 20 + knockback |
