# Healer Soldier abilities rework

**Status: built (Jan 1): Mend Pulse is Heart Monitor, Adrenaline Shot is Booster Shots, the Deployable Medkit is Pill Mortar (renamed to that in game, Jan 2) and the Decoy Dummy is Wobbler.** What was built: [the last section](#built). Pick page: https://claude.ai/artifact/Xcxhp3ZjSvZwM4UMU6dnjm (picks in its `db`, collection `picks`)

Clips: `Tools/Preview/healmock.sh 1 <id> ...` (`ShotHealMock.cs`; preview only). In the game a downed player is a disc; the clips lay the figure on the floor.

## Before

- **Mend Pulse** (10 s): one press heals everyone within 260 px for 60 and revives the downed at half health. Capstone: erases bullets.
- **Adrenaline Shot** (14 s): the player nearest the cursor gets 8 s of +30% speed, +40% fire rate, −30% damage taken.
- **Deployable Medkit** (14 s): thrown; bursts into 6 orbs of 15 health for 6 s, which also revive at 20%.
- **Decoy Dummy** (3 charges, 8 s each): thrown up to 280 px; enemies within 240 px shoot it (40 health + 4 a wave, 12 s); it pops in confetti: 90 px, 0.4 s stun, 60 px shove.
- All four are one press, and the Healer hardly moves.

Kept in every first-round option: what the ability is for, and its cooldown. Each also does something to enemies, works alone, and heavies and bosses take the damage but aren't thrown. All numbers are first guesses.

## Second round

The owner on the first: the Decoy Dummy should be "something you place and enemies flock to it. it can do some damage but overall what you mocked up is too much"; the Adrenaline Shot: "i just want it to boost players. make that visually enticing". (`ShotHealSimple.cs`)

### Adrenaline Shot: `boosters` picked

One press. You and every ally within 250 px get today's boost (+30% speed, +40% fire rate, −30% damage taken, 8 s). Nothing happens to enemies. The options differ only in how it looks. While it lasts: after-images when you run, and your shots in its colour.

| Id | Name | What | Numbers |
|---|---|---|---|
| `boosters` | Booster Shots | you flick an injector into each ally and one into yourself; everyone goes up in golden fire | 250 px, 8 s, 14 s cooldown |
| `heartbeat` | Heartbeat | a shot to your own heart: it pounds, the beat rolls out over the floor, and every player's heart beats in time with yours | the same |
| `mainline` | Mainline | you hold up a blood bag and squeeze: red lines run to everyone near, wind up round them and keep circling, steam coming off them | the same |

### Decoy Dummy: `wobbler` picked

One press: you put it down in front of you and hop back. Every enemy within 240 px (not heavies or bosses) drops what it's doing, runs to it and beats it up. Today's health and 3 charges.

| Id | Name | What | Numbers |
|---|---|---|---|
| `popup` | Pop-Up | the dummy as it is, mobbed until it bursts in confetti | 12 s; the pop: 30 damage, 90 px, a small shove |
| `siren` | Siren | a beacon and two horns on its helmet; each honk stings the crowd round it | 12 s; a honk every 2 s: 10 damage, 80 px; no blast |
| `wobbler` | Wobbler | a weighted foot: hit it and it tips over, swings back and bonks whoever hit it | 12 s; a bonk: 15 damage, 30 px shove, 0.4 s stun; no blast |

## First round

### Mend Pulse: `vitals` picked

| Id | Name | What | Numbers |
|---|---|---|---|
| `paddles` | Shock Paddles | rub the paddles, leap, slam: lightning runs to allies (heals) and enemies (stuns). Press again for a bigger shock that revives and throws | 1st: today's heal, 30 damage, 0.5 s stun, 240 px; 2nd within 1.5 s: revives at 50%, 50 damage, throws 110 px |
| `vitals` | Heart Monitor | two thumps on the chest, a fist in the floor: a heartbeat line races a loop round the fight. Every beat is a spike that heals or hits; the loop closes and flares | loop 220 px, 1.2 s; each beat 15 health or 25 damage and a pop up; the close revives at 50%, 40 damage inside |
| `wraps` | Field Dressing | two bandage rolls fly out and wind round your allies, then yank: the bandages clothesline every enemy between you, and a downed ally is pulled to their feet | reach 300 px; today's heal; 45 damage, 0.6 s down; revives at 50%; alone both rolls snap back round you |

### Adrenaline Shot: none picked

| Id | Name | What | Numbers |
|---|---|---|---|
| `needle` | Big Needle | ram a huge syringe into an enemy and draw out its speed, boot it into the others, then spray both allies and use the last of it yourself | 60 damage, the enemy slowed 40% for 4 s; boot 100 px, 30 damage; today's boost for everyone, 6 s; missing gives allies half |
| `highfive` | High Five | jab yourself, sprint through enemies and high-five each ally in the air; every clap is a thunderclap | sprint 0.35 s a leg, 300 px; 20 damage on the way; clap 40 damage, 120 px, 0.5 s stun; both boosted 8 s |
| `redline` | Redline | three presses, three doses: thigh, neck, heart. Each also flies to your allies, with a dash punch and a kick between; the last sets off three growing heartbeats | each dose a third of the boost (3 in 4 s); punch 30, kick 40; beats 20, 30, 50 damage to 90, 140, 200 px |

### Deployable Medkit: `pills` picked

| Id | Name | What | Numbers |
|---|---|---|---|
| `crab` | Doc Crab | the medkit grows legs: it runs to whoever is hurt, trips an enemy on the way, revives the downed, then leaps on the crowd and bursts into orbs | 8 s; 30 health a stop, one a second; revives at 30%; burst 50 damage, 110 px, 4 orbs |
| `pills` | Pill Mortar | the medkit opens into a mortar: pill in, duck, three times (an ally, a downed one, enemies), then a giant one that knocks you on your back | 3 pills: 35 health, a revive at 30% or 45 damage by what it lands on, 90 px; giant: 60 health and 70 damage, 160 px |
| `volley` | Kick-Off | volley the medkit: it bounces enemy, ally, enemy, ally; then a bicycle kick into the crowd, where it bursts into orbs | 5 bounces; 35 damage or 30 health each, revives at 20%; last kick 70 damage, throws 110 px, 6 orbs |

### Decoy Dummy: none picked

| Id | Name | What | Numbers |
|---|---|---|---|
| `tubeman` | Tube Man | a fan box and a flailing tube man: it draws fire and slaps whoever comes close. Press again: it goes stiff and slams down in a line | today's health and draw; slap 15 damage, 50 px shove; slam 70 damage, 220 px long, 1 s stun; 2 charges |
| `swell` | Overinflated | every hit pumps the dummy bigger and it draws from farther; then one shot pops it: a huge blast, and health orbs for you | grows to 2.2× by 120 damage taken; blast 40 to 120 damage, 90 to 200 px; up to 5 orbs; 2 charges |
| `surprise` | Surprise Party | the dummy puffs up round you and enemies mob it; press again, or let it burst, and you come out spinning with party poppers | soaks 150, 3 s, you can walk; 60 damage, throws 130 px, 0.6 s stun; 25 health to allies within 220 px |

## Built

Rules in `Core/` (`MendPulse.cs`, `Adrenaline.cs`, `PillMortar.cs`, `DecoyDummy.cs`), looks in `Game/Views/Models/` (`HealerSoldierMoves.cs` the shared part, `HeartMoves.cs`, `BoosterMoves.cs`, `MortarMoves.cs`, `WobblerMoves.cs`), sounds in `HealerSoldierSoundBank.cs` and `DecoyDummySoundBank.cs`. Tests: `run.sh 1 30 mendpulse`, `pillmortar`, `adrenaline`, `decoy`. Clips from the real game: `Tools/Preview/medic.sh`.

- The numbers are the tables' above. Added: Mend Pulse's close also heals 45, so that it still heals 60 in all; the giant pill reaches 360 px.
- Nothing holds the Healer in place. Each move goes on only while they stand still; walking off or shooting ends it once its work is done (the fist, the case down, the injectors gone, the dummy up). The line, the mortar and the dummy carry on by themselves.
- Mastered: Mend Pulse's close erases enemy bullets inside; the Adrenaline Shot reaches 400 px and lasts 2 s longer; the Pill Mortar fires 5 pills; the Decoy Dummy has 50% more health and bonks for 30.
- The Decoy Dummy has 80 health + 8 a wave, double the old one (owner, Jan 1).
