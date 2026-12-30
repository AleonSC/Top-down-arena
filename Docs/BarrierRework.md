# Barrier rework

**Status: Payback is built** (the owner's pick, Dec 30: "Payback only"; "i want this to work while the player is moving, so no animation for the payback part"). The other four options stay mockups. Pick page: https://claude.ai/artifact/2ykcZU7qf95SigR1QRmdS1 (picks in its `db`, collection `picks`)

Clips: `Tools/Preview/barriermock.sh 1 <id> ...` (`ShotBarrierMock.cs`; preview only).

## Built: Payback

- Rules (`Core/Barrier.cs`): every shot it stops adds its damage to the heat; full at 240 damage (about 20 ordinary shots). Ordinary shots still don't wear it down; a boss's do (360).
- Press again (0.35 s or more after the cast), out of time, or shattered: 40 damage cold to 160 at full heat, everyone within 200 px; all but heavies and bosses are thrown 110 px. Going down ends it without a blast.
- The press is no cast: no body animation, no stop, no cooldown of its own. The cooldown runs from the cast, as before.
- Bastion and mastery raise the blast and the heat it takes together, so the same share of soaked damage comes back.
- Walking at a shot no longer carries the ring past it (it used to slip through); the same goes for every shield that moves with you (`Enters`, Combat.cs).
- Look: `Game/Views/Models/BarrierPlates.cs`. Feel: `ClipFeel.cs`. Sound: `Sfx.BarrierBlast`. Tests: suite `payback`.
- Clip: `NJKIT=Soldier NJZOOM=2.2 NJFOLLOW=1 NJMOVE=75 NJSHOTS="24-190/4" NJKEYS="cast 12-16 130-134;move 96-160;fire 100-190" ninja.sh 1,0,190 pay=cast:Barrier`

## Before

- The Tank Soldier's ability: eight plates in a ring of 105 px for 4 s that soak 360; 12 s cooldown.
- Going up, it throws enemies inside out past the edge and bounces walkers back; heavies and bosses aren't moved.
- Mastery capstone: shots go back. Card Bastion: +40% size, +1.5 s, +50% soak.
- Press and forget: there's nothing to do while it's up, and it ends by fading out.

Kept in every option: the eight plates, and the throw outward when they go up (not Lockup, which goes up around enemies). Heavies and bosses take the damage but aren't moved. All numbers are first guesses.

## Options (one)

| Id | Name | What | Numbers |
|---|---|---|---|
| `payback` | Payback | today's ring; shots it stops heat the plates blue, gold, white; press again, or it runs out, and they blow outward | soaks 360, 4 s; blast 40 + half of what it soaked, to 160, in 200 px; 12 s cooldown; closest to today's |
| `toss` | Plate Toss | each press throws one plate flat at the cursor through enemies and shots; hold throws the rest in a fan; every throw leaves a gap | each plate stops 45; 40 a plate, 330 px; up for 6 s; 12 s cooldown |
| `ball` | Wrecking Ball | the plates shut into a ball around you; roll, faster than walking, and knock enemies about like pins | 3 s, stops every shot; 45 a bump, throws 120 px; no shooting; 12 s cooldown |
| `lockup` | Lockup | thrown over a crowd: they can't leave, their own shots bounce inside and hit them, then it slams shut (or press) | up to 300 px away, holds 3 s; 15 a bounced shot, 60 at the end; 14 s cooldown; doesn't cover you |
| `spread` | Spread Out | four plates stay, two fly to each ally (alone you keep all eight); press again and they fly home through enemies | each plate stops 60, 5 s; 30 on the way home; 12 s cooldown |
