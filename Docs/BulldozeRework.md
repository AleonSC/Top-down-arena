# Bulldoze rework

**Status: mockups, waiting for the owner's pick.** Nothing is in the game. Pick page: https://claude.ai/artifact/9KVXHCpDzG7T2sDyxdjmpQ (picks in its `db`, collection `picks`)

Clips: `Tools/Preview/bullmock.sh 1 <id> ...` (`ShotBullMock.cs`; preview only).

## Today (`bull-today`)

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
