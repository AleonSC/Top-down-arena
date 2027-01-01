# Roar rework

**Status: Iron Lion is built** (the owner's pick, Jan 1 2027, with the note "i want it to aggro enemies on you still"). The other four options stay mockups. Pick page: https://claude.ai/artifact/9X1bjR7iaCUfoHfsXcp3s9 (picks in its `db`, collection `picks`)

The mockups' code is gone (git history has it).

## Built: Iron Lion

- Rules (`Core/Roar.cs`): every enemy goes for you from the press, for 5 s, and you take 40% less damage, as before; 14 s cooldown.
- 0.42 s of breath drawn in, then the lion roars for 1.1 s where you aim as its jaws open. You walk and shoot on; it goes with you and keeps to that way.
- Three waves run down a cone of 330 px (34 degrees either side) at 720 px/s: 20 damage, then 15 and 15. The first throws enemies back (150 px close up, 68 at the end) and up, and stuns them 1.5 s. Heavies and bosses are hurt and dazed, not moved: each wave rocks them back on their heels.
- Every enemy shot in the cone burns up while it roars. Downed before it comes out, there's no roar.
- Mastery capstone: as before, everyone within 250 px is knocked back and slowed for 2 s, as it roars. Card Bellow as before.
- Bots also roar with three or more enemies close and a target in reach.
- Look: `Game/Views/Models/IronLion.cs`. Feel: `ClipFeel.cs`. Sounds: `Sfx.RoarBreath`, `Sfx.RoarLion`. Tests: suite `roar`.
- Clip: `NJKIT=Soldier NJZOOM=2.45 NJFREE=1 NJSPOTS="118,-34;128,30;172,-4;188,62;182,-72;236,22;-142,10" NJSHOTS="0-50/3" NJAT="84,-16" CROP=1120x620 NJAIM=17 ninja.sh 1,0,150 roar=cast:Roar`

## Before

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
