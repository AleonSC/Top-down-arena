# Bulldoze rework

**Status: built: `downs`, Three Downs.** Rules `Core/Bulldoze.cs`, look `Game/Views/Models/BulldozeMoves.cs`, suite `bulldoze`; the other options aren't in the game. Pick page: https://claude.ai/artifact/9KVXHCpDzG7T2sDyxdjmpQ (picks in its `db`, collection `picks`)

Clips: `Tools/Preview/bullmock.sh 1 <id> ...` (`ShotBullMock.cs`; preview only).

## As built

| Press | Move | How far, how long | Damage | Reach past the line | Throws them |
|---|---|---|---|---|---|
| 1 | Shoulder | 145 px, 0.24 s | 35 | 30 px | aside, about 70 px |
| 2 | Clothesline: the gun swung right round | 145 px, 0.26 s | 45 | 46 px | aside, about 75 px |
| 3 | Dropkick | 160 px, 0.4 s | 70; landing 35 within 95 px, on those not kicked | 34 px | ahead, 120 px; landing 66 px out; stunned 0.8 s |

- Each charge goes where you aim; it hits everyone as it gets to them, once. Heavies and bosses are hurt and dazed, not moved or stunned.
- 1.5 s after a charge to press again; pressed during one, the next goes off as it ends. Cooldown 10 s from the first press; the later presses cost nothing.
- You can't shoot while you charge. Invulnerable through each charge, 0.2 s after the first two and 0.35 s after the last.
- Juggernaut still doubles the damage; the mastery capstone erases enemy bullets along each charge.
- Lights over your head count the charges left, and blink as the time to press runs out.

## Before (`bull-today`)

- The Tank Soldier's ability: 262 px forward in 0.35 s, 60 damage and a 70 px shove sideways to everyone within 30 px of the line (heavies and bosses aren't moved); 9 s cooldown.
- Invulnerable for the charge and 0.35 s after. Mastery capstone: erases enemy bullets within 60 px of the line. Card Juggernaut: double damage.
- Over in a third of a second: nothing to steer, time or build up, and it scatters enemies instead of gathering them.

Kept in every option: a charge forward, and being invulnerable during it. All numbers are first guesses.

## Options

| Id | Name | What | Numbers |
|---|---|---|---|
| `blade` | Dozer Blade | a steel blade unfolds off the gun; enemies pile up on it and it stops shots from the front; at the end it heaves the heap away | 300 px in 1 s, 120 px wide; 20 scooped, 60 heaved, thrown about 120 px, stunned 1 s; 10 s cooldown; closest to the name |
| `runaway` | Runaway | hold to run, steer with the cursor; every enemy hit makes it faster and hotter, and from the fourth the floor burns behind; let go: a skid, and the heat bursts out ahead | up to 1.6 s; 30 a hit, +10 each; burst 40 to 120 by heat, 190 px; 11 s cooldown |
| `spear` | Spear | the first enemy hit is picked up, carried through the rest, then driven into the floor from a leap | 360 px; 60 on the grab, 25 to the rest, slam 90 in 130 px; a boss is slammed, not carried; 10 s cooldown |
| `furrow` | Furrow | the barrel ploughs a trench; slabs stand up on both sides and across the end, and stay as cover | 290 px, 45 damage, thrown out of the lane; slabs last 5 s and stop 60 each; 12 s cooldown |
| `downs` | Three Downs | three short charges, a press each, each a new way: shoulder, clothesline, dropkick | about 145 px each; 35, 45, 70; 1.5 s to press again; 10 s cooldown |
