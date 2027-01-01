# Imp Caller rework

**Status: built** (protocol 662, unchanged): the owner picked **Clingers** (`cling`) and **Ring Dance** (`ring`) on the [pick page](https://claude.ai/artifact/AkBqFvKrp52W1wSgDsYWoV). Rules `Core/ImpCaller.cs`, look `Game/ImpCallerLook.cs`, body `SummonerMoves.cs`, tests `run.sh 1 1 impcaller`. The seven mockups: `Tools/Preview/impmock.sh` (`ShotImpMock.cs`).

## Built

- Tap: an imp flies (640 px/s) at the enemy nearest the cursor and lands on its back: 10, then 12 a second for up to 4 s, and it runs home. Its enemy dies: it jumps on another within 160 px. Light enemies stagger about and aim at nothing meanwhile.
- Hold 0.45 s: the finger snap. Every clinging imp goes off, 45 each in 55 px, +25% for each other one on the same enemy (and 6 px wider), one enemy after the other. None clinging: it throws one.
- Ring Dance (held, 3 s at most, 8 s from the end): imps that come meanwhile join in. Shots are batted out as your own, 20 a second to what touches the ring. Let go: one imp each at the nearest enemies within 420 px (round again when there are more imps), 45 in 55 px; nobody near: they stay with you.
- Measured on one boss-sized target: 99 a second (77 before).
- No new message or field: what an imp does travels in `Minion.Stacks` and `LinkTo`.

## Before

- Imp Caller (DPS Summoner): an imp every second, up to 5, waits by you. Tap sends one at the cursor (300 px/s, 70 in 70 px); hold 0.9 s merges them all into one (125% of theirs together, and wider).
- Alt, Sacrifice (5 s): every waiting imp blows up round you, 35 each in 120 px, 80 px shove.
- The imps are only bullets with wings: they wait, fly and pop. Enemies don't react to them, and the blast is a flat pink puff.

## In every option

- Imps still arrive one a second, up to 5, and +1 Imp stays.
- A new blast: rolling fire with a pair of smoking horns standing up out of it, in place of the pink puff.
- Light enemies are thrown, dragged or staggered. Heavies and bosses take the damage but aren't moved.
- All numbers are first guesses.

## Fire (one)

| Id | Name | What | Numbers |
|---|---|---|---|
| `kick` | Kick-Off | three presses: punt a curled-up imp that bounces on, swing one by its tail and sling it, ball up the last three and spike them | 30 to the first, 45 in 50 px on the bounce; 50 in 50 px; 110 in 110 px |
| `cling` | Clingers | tap throws an imp on an enemy's back: it bites, the enemy staggers about and can't aim; hold snaps your fingers and they all go off | 10 on landing, 12 a second for up to 4 s; 45 each, +25% per extra imp on the same enemy |
| `tower` | Timber! | hold: they climb on each other's shoulders; let go and the tower falls along your aim, each imp going off where it lands | 50 in 55 px an imp; 66 px longer an imp, 330 px with five |

## Alt (one, in place of Sacrifice)

| Id | Name | What | Numbers |
|---|---|---|---|
| `pit` | Drag to Hell | a hole opens at the cursor, each imp chains an enemy and drags it in, and it slams shut | reaches 200 px; 30 an imp in 118 px; 9 s |
| `swap` | Trick Switch | you swap places with an imp; the others are left where you stood and blow up | up to 350 px; 80 + 25 an imp in 110 px, 0.6 s stun; 6 s |
| `ring` | Ring Dance | held: they dance round you hand in hand and bat shots away; let go and each flies at the nearest enemy | up to 3 s, 20 a second to whoever touches it; 45 in 55 px an imp; 8 s |
| `brute` | Big Brother | they heap up into one brute: a leap slam and two claw rakes, then it's the five of them again | 90 in 100 px, 50 + 50; 12 s |
