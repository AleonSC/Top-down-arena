# Roar rework

**Status: mockup** (five options; nothing is in the game). Pick page: https://claude.ai/artifact/9X1bjR7iaCUfoHfsXcp3s9 (picks in its `db`, collection `picks`)

Clips: `Tools/Preview/roarmock.sh 1 <id> ...` (`ShotRoarMock.cs`; preview only).

## Today

- The Tank Soldier's second choice: every enemy goes for you for 5 s and you take 40% less damage; 14 s cooldown.
- Mastery capstone: knocks back and slows within 250 px. Card Bellow: +2 s, +15% less damage.
- Press and forget: it does nothing to them, and nothing tells you when it's over but the ring running out.

Kept in every option: every enemy goes for you for 5 s, 40% less damage, 14 s cooldown. All numbers are first guesses. Heavies and bosses take the damage but aren't moved.

## Options (one)

| Id | Name | What | Numbers |
|---|---|---|---|
| `lion` | Iron Lion | a lion's head of hot iron rises over you and roars at the cursor: shots in its breath burn up, enemies are blown back and burnt | cone 330 px, 1.1 s; 20 at once, 15 twice more; stuns 1.5 s |
| `chains` | Chain Gang | the roar throws out chains that hook the nearest eight: they can't walk off; press again and they're heaved in under your boot | 320 px, holds up to 5 s; 60 and a throw from the stomp |
| `drum` | War Drum | three beats on your chest, and the floor is the drum: the first turns them on you, the second drags them in, the third throws them out | 250 to 290 px; 15 on the second, 50 on the third; over in 1.7 s |
| `shout` | Shout Down | every enemy shot near you stops dead in the air; press again, or wait, and they fly back at whoever fired them | 235 px, holds 1.2 s; each shot hits for twice its damage |
| `echo` | Echo | every enemy that hears it roars too, on through the crowd; the echoes fly home and become armour | 92 px and 15 an echo; each of up to 8 plates: 5% less damage, for the 5 s |
