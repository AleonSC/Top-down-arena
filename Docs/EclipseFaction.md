# The Eclipse's faction: the Penumbral Court

**Status: built** (protocol 338; step 4 needs none): all eight enemies, five squads, the Last Light set piece and the ten-wave cycle. Code: `Core/Penumbral.cs`, `Core/Approaches.cs`
(the Eclipse `FactionDef`), `Core/Defs.cs` (bullet kind `EmberSpark`), `Core/Variety.cs` (`CapBeams`: at most 3 Heliographs a wave), `Game/PenumbralLook.cs`;
mockup `Docs/Mockups/eclipse-faction.html`; test suite `penumbral`; previews `PENUMBRAL=0.4 Tools/Preview/shot.sh x hud 1` (step 1), `PENUMBRAL2=0.4 [GNOMON=1.6] ...` (step 2; GNOMON: seconds into its
swell, past 1.5 the flash), `PENUMBRAL3=0.4 [NOVAT=2] ...` (step 3; NOVAT: seconds into the lit Nova's fuse), `LASTLIGHT=9 ...` (the set piece, 9 s in). Replaces the Echoes plan in `Docs/Approaches.md`
(Echoes stays as one squad). In the 3D view all eight are modelled in Blender (Dec 24, `Docs/BlenderModels.md`).

Eight enemies, one per Warden slot, the same size as the Warden's and the Singularity's factions. Like the Infall, each has its own behaviour and
previews one thing the Eclipse's stages test, so its cycle (waves 91-99 of the Campaign) rehearses the final fight.

| Enemy | Warden's slot | Job | Previews | Step |
|---|---|---|---|---|
| Ember | Rioter | Hunter | Lunar wake: drops slow sparks that hang 1.5 s | 1 (built) |
| Corona Priest | Guard | Pressure | Corona rings: a ring of 13 with a gap beside you | 1 (built) |
| Heliograph | Security Guard | Zoner | Solar flares: 1 s line, then a 40 px lane of fire | 1 (built) |
| Moonward | Riot Shield | Anchor | Penumbra's moon: an orbiting moon soaks shots | 2 (built) |
| Gnomon | Thug | Hunter | Eclipse flash: safe only in its shadow, a step to your side | 2 (built) |
| Dusk Lobber | Gas Grenadier | Zoner | Umbra: a pool of dark that hides shots and drains | 2 (built) |
| Sickle | Taser Guard | Pressure | Crescents: a blade that goes out and comes back | 3 (built) |
| Nova | Shiv | Disruptor | Totality: a 3 s fuse, then a nova; +50% damage taken while lit | 3 (built) |

## Steps

1. **Ember, Corona Priest, Heliograph** (built): the faction (`Approaches.All`, boss `Eclipse`) with these three, squads **Dawn** (a Corona Priest and six
   Embers) and **Mirror pair** (two Heliographs). Ember sparks are a new bullet kind (`Defs.EmberSpark`, 66); the Heliograph's line is its Phase and Facing (no extra snapshot fields).
   The Campaign builds waves by reach until step 4.
2. **Moonward, Gnomon, Dusk Lobber** (built): the Moonward's moon soaks players' shots in Collide (`MoonwardStops`, like the Eclipse's
   `MoonStops`; its Facing is the moon's angle), the Gnomon's shadow wedge (`InGnomonShadow`: players outside it take the flash), and the
   Dusk Lobber plays like a Gas Grenadier (`HiveKin`) whose lob lands as `PatchKind.Dusk` (drain in `TickPenumbral`, the dark drawn
   over everything in `DrawDuskPools`). Squad **Night watch** (Dusk Lobber, Gnomon, three Embers).
3. **Sickle, Nova** (built): the Sickle's crescent (`SickleThrow`: the boss's `ThrowCrescent` loop, smaller and slower, the same
   `CrescentShot`); the Nova's fuse (`NovaStep`; `NovaLit` takes `NovaLitMult` in `HurtEnemy`) and burst. Squad **Moon court** (two Moonwards,
   two Sickles).
4. **The set piece and the cycle** (built): **Last Light** (`SquadForm.LastLight`: four Heliographs at the corners and eight Embers a third
   and two thirds along each side of a square round a player; it turns 0.18 rad/s and closes from 330 to 140 px, middle to side, at 16 px/s;
   a Heliograph stands still while it flares; it breaks up after 14 s or once half is down) on the last wave; squad **Echoes** (From 3: a
   Rioter, Worker, Wisp, Debris, Rubble, Dust Devil, Fencer, Shambler and Gnawling, one per earlier faction); lesson-only squads Ember pack
   and Priest pair; and ten lessons in the Warden's order: Embers; Corona Priests; Heliographs; Moonwards; a recap with Gnomons; Dusk
   Lobbers; Sickles; Novas; every squad and the Echoes; the exam (Last Light and a big Dawn). The Campaign's waves 91-100.

## Numbers (as built)

- Ember: 16 health, 135 px/s, contact 8. Weaves up to 0.55 rad off your line (straighter within 200 px); a spark every 0.2 s within 650 px
  (6 each, drifting back 25 px/s, 1.5 s).
- Corona Priest: 45 health, 85 px/s, keeps 260 px. Every 2.4 s, a 0.7 s halo wind-up, then 13 of 14 slots (130 px/s, 14 each): one at you, the
  slot beside it (its Strafe side) open.
- Heliograph: 70 health, 75 px/s, keeps 340 px; plants within 430. 1 s flickering line, then a 40 px lane of fire for 0.5 s (20), 2.5 s rest.
  At most 3 a wave (spare ones become Corona Priests).
- Moonward: 100 health, 70 px/s, contact 12. Moon 30 px out (9 px radius), one turn every 2.4 s, soaks every player shot it touches.
- Gnomon: 240 health, 55 px/s, radius 22, contact 20, Heavy. Within 360 px, every 6 s: plants with its slab 0.6 rad to one side of you,
  swells 1.5 s, then a flash (30) to every player within 520 px outside the shadow (a wedge in front: 24 px half-width, +0.32 per px out, 380 px
  long); 0.5 s recovery.
- Dusk Lobber: 50 health, 80 px/s, the Gas Grenadier's range and timing (a lob every 3.6 s, 1 s flight). Pool: 90 px, 4 s, drains 6/s, sight
  40 px round each player.
- Sickle: 60 health, 90 px/s, keeps 240 px. Every 2.4 s, a 0.6 s wind-up, then a crescent (300 px/s, 21) on a loop of radius
  max(150, d/2 + 30) through where you stand and back to it.
- Nova: 40 health, 230 px/s, contact 10. Within 140 px it lights a 3 s fuse (+50% damage taken; it hovers 60 px off you at 35% speed),
  then a nova 110 px (30) and it's gone, with no kill credit.
