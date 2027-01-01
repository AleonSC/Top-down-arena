# Hive Censer rework

**Status: built** (2027-01-01): `gold`, the Golden Swarm (the owner's pick), in `Game/HiveCenserLook.cs` and `SummonerMoves.cs`. The owner likes how the weapon works (2027-01-01), so every rule and number stays (`Core/HiveCenser.cs`); only the look and the body's moves change. The owner then asked for an enhanced version of today's style (2027-01-01): `gold`, first on the page. The other four looks are mockups only.

Pick page: <https://claude.ai/artifact/8MiV9rrBYpL4CRCYXbjEsq> (db collection `picks`).

Clips: `Tools/Preview/hivemock.sh 1 today` is the game as it is now; `gold wax scarab silk plague` are the mockups (looks: `ShotHiveLooks.cs`, scene: `ShotHiveMock.cs`). The real game runs under them: the insects follow the host's own swarms.

## Today

- Pour, swarm, shell and call are thin gold specks circling flat on the floor; in 3D they hardly read.
- Nothing links the censer to the cursor, and the body holds one pose.
- Hive Call is a faint ring: nothing shows that the swarms were sent.

## The looks (one)

| Look | Fire (the pour) | On an enemy | Shell on a teammate | Hive Call (Alt) |
|---|---|---|---|---|
| `gold` Golden Swarm (today's style, enhanced) | swung in wide eights; a stream of glowing specks and gold dust | a whirl of gold light from the feet to over the head, its glow circling on the floor | today's twelve plates standing up as a gold wall, light running round it | the specks spiral in, climb into one small sun, which drops and bursts in a ring of gold |
| `wax` Honeyguard | lasso the censer overhead; two ropes of honey and bees | bees build a wax comb up round it, honey pools under it | amber comb plates lock on one by one | a giant queen bee dives, sting first: a crown of honey, the floor lights up as comb |
| `scarab` Scarab Tomb | tip and shake it out like a sack; sand and jewelled scarabs | buried in a seething mound of sand | a gold and lapis sarcophagus closes from the feet, a sun over it | they tunnel under the floor, the ground heaves, a giant scarab bursts out |
| `silk` Silk Moths | a slow dance, the censer drawn in an eight; moths and silk threads | wound into a cocoon in the middle of a web | a moon moth's eyed wings fold round them | a giant moon moth beats its wings down: rings of moon dust |
| `plague` Plague Shade | staff planted, the free hand a claw working a long arm of locusts | a clawed hand comes out of the floor and squeezes it | a hooded shade holds them in its arms | a great skull of locusts rises, gapes and bites |

- The shell's plates and bar show how much is left in every look; the comb, mound, cocoon and hand grow with the swarm's size.
- Hive Call: the swarms still rush to the cursor as they do now; the giant lands 0.82 s after the press and is only for show (no damage of its own).
- One drawn insect stands for 2 to 6 of the real ones, so they can be big enough to read.
