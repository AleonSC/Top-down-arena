# Weapon damage audit

**Status: single-target DPS weapons raised, the outliers fixed** (Jan 2 2027). The Arcanist's and the Engineer's weapons wait for their reworks: see
"Balancing a reworked weapon".

The question: should weapons that hit one enemy at a time hit harder than those that hit several? Yes: they don't today.

## How it's measured

`Tools/SimTest/run.sh 1 1 weaponaudit [kit=<0-7>] [only=<WeaponId>]` (`Tools/SimTest/Tests/WeaponAudit.cs`; the whole table takes about 30 s with four classes at a time). Damage a second, no upgrades, against enemies held still that never die:

- **One**: a single Brute. **Pack**: five within about 45 px. **Crowd**: six about 120 px apart, aimed at in turn.
- **+Alt**: the same with the Alt pressed as often as it comes back.
- Ranged weapons keep the best of three distances, charged ones the best of four holds.

What it can't see: missing, walking in to hit, damage wasted on a kill, enemies thrown out of reach, and healing. The Shuriken's Alt (a route you draw) and the Flamethrower's (a ball you steer) read low. Shoulder mounts are measured without your own gun.

## What it found (before the raise)

- **DPS, one enemy at a time** (Rivet Gun, Twin Rifle and Twin Rifle Auto, Wolf Whistle, Ice Shards, Honeybee Staff, Twin Pistols, Bumble Remote, Blood Brawler, Dragon Fang Kunai, Railspike): median **75** to one enemy, and 75 to a pack.
- **DPS, three or more at a time** (16 weapons): median **99** to one enemy, and about **410** to a pack. So they win both ways.
- Three single-target ones already hold their own: Railspike 140, Dragon Fang Kunai 125, Blood Brawler 114.
- **Nine Tank weapons out-damage most DPS ones** to one enemy (Scattergun, Orbit Shards, Blood Lash, Fuma Shuriken, Flamethrower, Bear Totem, Slug Breacher, Flak Cannon, Bone Guard): the Scattergun's 149 is the most of any weapon. The Tank median is 61.
- **Needle Swarm** does 1146 to a pack: every bleed burst hurts everyone near, so five enemies burst on each other. **Rift Orb**'s collapse grows with everyone caught, and hits them all.
- **Wyvern Staff** does 12 to one enemy, by far the least of any Tank weapon.
- **A bug, fixed:** a piercing shot only remembered the last two enemies it hit, so a big Fireball or Waterball inside three or more hit them again and again (1245 and 1193 to a pack; now 465 and 413). `Bullet.Within`.

## Raised

| Weapon | Damage a hit | One | Pack |
|---|---|---|---|
| Twin Rifle | 6 → 10 | 74 → 123 | 74 → 123 |
| Twin Rifle Auto | 4 → 7 | 60 → 105 | 60 → 105 |
| Twin Pistols | 10 → 14 | 87 → 122 | 87 → 122 |
| Double Barrel | 7 → 10 | 88 → 126 | 158 → 226 |
| Rocket Pod | 14 → 25 | 50 → 90 | 96 → 171 |
| Wolf Whistle | 36 → 61 | 65 → 110 | 65 → 110 |
| Honeybee Staff | 15 → 21 | 75 → 105 | 75 → 105 |
| Ice Shards | 7 → 10.5 | 71 → 106 | 70 → 105 |
| Stonespear | 24 → 34 | 72 → 102 | 147 → 208 |

Alts built on the weapon's damage rose with it.

## The outliers, second pass

| Weapon | Change | One | Pack |
|---|---|---|---|
| Scattergun (Tank) | 6 → 4.5 | 149 → 111 | 158 → 118 |
| Needle Swarm (DPS) | its bleed burst does a third to others | 130 → 130 | 1146 → 816 |
| Wyvern Staff (Tank) | 22 → 78 a second | 12 → 32 | 51 → 139 |
| Burst SMG (Healer) | 6 → 8 | 64 → 85 | 64 → 85 |
| Transfusion Darts (Healer) | 5 → 9 | 51 → 72 | 51 → 72 |
| Acupuncture Needles (Healer) | 8 → 13 | 46 → 63 | 53 → 70 |

Still proposed, held back by the owner for now: the other strong Tank weapons (Blood Lash 115 → 88, Fuma Shuriken 112 → 86, Bear Totem 104 → 80,
Slug Breacher 102 → 78, Flak Cannon 101 → 78).

## Balancing a reworked weapon

**Every Arcanist and Engineer weapon rework includes this step** (owner, Jan 2 2027); nobody has to ask for it. Set the new weapon's damage so
`Tools/SimTest/run.sh 1 1 weaponaudit only=<WeaponId>` lands near these, then run `weapondps write` and `refdocwrite`, and give before and after in the report:

| Role | Hits one at a time: One | Hits several: One / Pack |
|---|---|---|
| DPS | 105-125 | about 100 / 400 |
| Tank | about 70-80 | about 60 / 270 |
| Healer | about 70 | about 45 / 180 |

Less when it heals, holds or shields a lot; for a DPS weapon whose reach is two at a time, in between. What they do today:

| Class | Role | Weapon | One | Pack | For its rework |
|---|---|---|---|---|---|
| Engineer | DPS | Rivet Gun | 54 | 54 | half what it should be if it stays one at a time; the several-target row if its rework hits several |
| Engineer | DPS | Bumble Remote | 105 | 105 | fine |
| Engineer | DPS | Vector Blade | 107 | 227 | fine |
| Engineer | Tank | Iron Fist | 53 | 81 | low |
| Engineer | Healer | Stasis Gun | 38 | 98 | a little low; it holds enemies |
| Arcanist | DPS | Dancing Blades | 117 | 585 | high to a pack |
| Arcanist | DPS | Rift Orb | 95 | 665 | high to a pack: the collapse grows with everyone caught and hits them all |
| Arcanist | DPS | Grimoire | 93 | 226 | a little low to a pack |
| Arcanist | Tank | Orbit Shards | 122 | 167 | high to one enemy for a Tank |
| Arcanist | Healer | Glyph Stylus | 7 | 13 | a support weapon: leave low |

## The table (after both passes)

| Role | Weapon | One | Pack | Crowd | One +Alt | Pack +Alt | Crowd +Alt |
|---|---|---|---|---|---|---|---|
| DPS | Railspike | 140 | 140 | 140 | 183 | 190 | 179 |
| DPS | NeedleSwarm | 130 | 816 | 265 | 132 | 771 | 260 |
| DPS | DoubleBarrel | 126 | 226 | 134 | 117 | 259 | 149 |
| DPS | DragonFangKunai | 125 | 125 | 125 | 99 | 163 | 154 |
| DPS | TwinRifle | 123 | 123 | 123 | 124 | 124 | 120 |
| DPS | TwinPistols | 122 | 122 | 119 | 99 | 99 | 103 |
| DPS | Shuriken | 118 | 281 | 272 | 22 | 52 | 52 |
| DPS | DancingBlades | 117 | 585 | 117 | 116 | 580 | 116 |
| DPS | Railgun | 115 | 345 | 149 | 115 | 345 | 155 |
| DPS | BloodBrawler | 114 | 114 | 110 | 114 | 210 | 116 |
| DPS | Earthball | 112 | 380 | 213 | 94 | 341 | 158 |
| DPS | WolfWhistle | 110 | 110 | 110 | 114 | 114 | 114 |
| DPS | VectorBlade | 107 | 227 | 107 | 119 | 239 | 119 |
| DPS | EmbolusSpears | 107 | 344 | 203 | 131 | 398 | 265 |
| DPS | Implosion | 106 | 270 | 58 | 113 | 324 | 71 |
| DPS | IceShards | 106 | 105 | 106 | 105 | 102 | 105 |
| DPS | BumbleRemote | 105 | 105 | 105 | 117 | 135 | 119 |
| DPS | HoneybeeStaff | 105 | 105 | 105 | 157 | 411 | 109 |
| DPS | TwinRifleAuto | 105 | 105 | 103 | 131 | 131 | 120 |
| DPS | Stonespear | 102 | 208 | 124 | 138 | 199 | 151 |
| DPS | Nunchaku | 100 | 469 | 202 | 68 | 300 | 125 |
| DPS | ImpCaller | 99 | 387 | 78 | 90 | 328 | 71 |
| DPS | Greatsword | 99 | 494 | 245 | 97 | 491 | 262 |
| DPS | TwinBlades | 98 | 439 | 114 | 101 | 478 | 116 |
| DPS | RiftOrb | 95 | 665 | 146 | 95 | 665 | 145 |
| DPS | Rapier | 93 | 164 | 70 | 77 | 235 | 99 |
| DPS | Fireball | 93 | 465 | 260 | 80 | 385 | 214 |
| DPS | Grimoire | 93 | 226 | 186 | 93 | 228 | 196 |
| DPS | ArcKnuckles | 92 | 404 | 113 | 97 | 432 | 123 |
| DPS | RocketPod | 90 | 171 | 90 | 81 | 190 | 94 |
| DPS | WispLantern | 89 | 201 | 152 | 81 | 219 | 143 |
| DPS | Waterball | 81 | 413 | 151 | 66 | 314 | 105 |
| DPS | ArcLightning | 70 | 223 | 211 | 87 | 238 | 229 |
| DPS | Katana | 67 | 267 | 127 | 70 | 288 | 143 |
| DPS | OutOfAmmo | 59 | 236 | 55 | 60 | 254 | 57 |
| DPS | RivetGun | 54 | 54 | 54 | 58 | 63 | 61 |
| DPS | ShoulderMinigun | 44 | 44 | 44 | 45 | 45 | 45 |
| Tank | OrbitShards | 122 | 167 | 166 | 121 | 166 | 166 |
| Tank | BloodLash | 115 | 520 | 244 | 117 | 531 | 277 |
| Tank | FumaShuriken | 112 | 521 | 282 | 91 | 200 | 232 |
| Tank | Scattergun | 111 | 118 | 71 | 115 | 161 | 101 |
| Tank | BearTotem | 104 | 368 | 116 | 105 | 383 | 139 |
| Tank | Flamethrower | 104 | 104 | 133 | 54 | 111 | 75 |
| Tank | SlugBreacher | 102 | 438 | 145 | 99 | 409 | 143 |
| Tank | FlakCannon | 101 | 333 | 108 | 105 | 373 | 118 |
| Tank | BoneGuard | 97 | 206 | 97 | 96 | 277 | 94 |
| Tank | GaleGun | 91 | 231 | 149 | 50 | 192 | 86 |
| Tank | GolemStaff | 79 | 337 | 131 | 80 | 390 | 146 |
| Tank | BloodBlast | 72 | 349 | 137 | 81 | 362 | 171 |
| Tank | WaterGun | 71 | 71 | 69 | 35 | 69 | 40 |
| Tank | Warhammer | 69 | 320 | 99 | 66 | 295 | 75 |
| Tank | GoreMortar | 61 | 306 | 131 | 68 | 318 | 125 |
| Tank | LeechTendrils | 61 | 274 | 190 | 55 | 249 | 161 |
| Tank | RiotRepeater | 61 | 136 | 134 | 72 | 138 | 136 |
| Tank | Lance | 57 | 280 | 55 | 50 | 213 | 56 |
| Tank | GrenadeLauncher | 57 | 207 | 64 | 74 | 254 | 87 |
| Tank | Nodachi | 55 | 273 | 118 | 45 | 209 | 95 |
| Tank | IronFist | 53 | 81 | 48 | 52 | 89 | 50 |
| Tank | StormHammer | 53 | 176 | 161 | 71 | 306 | 265 |
| Tank | BulwarkBarrier | 50 | 170 | 61 | 51 | 158 | 58 |
| Tank | WindClash | 50 | 219 | 57 | 34 | 152 | 81 |
| Tank | Halberd | 47 | 236 | 142 | 47 | 236 | 143 |
| Tank | BoStaff | 47 | 218 | 85 | 47 | 219 | 82 |
| Tank | SiegeCannon | 44 | 150 | 44 | 48 | 176 | 61 |
| Tank | FrostLance | 42 | 209 | 170 | 43 | 217 | 170 |
| Tank | Kusarigama | 41 | 189 | 49 | 42 | 195 | 54 |
| Tank | WyvernStaff | 32 | 139 | 64 | 35 | 205 | 87 |
| Tank | FlakMount | 0 | 0 | 0 | 10 | 50 | 34 |
| Healer | Revolver | 100 | 100 | 100 | 100 | 100 | 100 |
| Healer | BurstSmg | 85 | 85 | 84 | 87 | 87 | 86 |
| Healer | HeartFlail | 84 | 236 | 68 | 73 | 230 | 77 |
| Healer | HiveCenser | 82 | 82 | 82 | 74 | 74 | 74 |
| Healer | VeinTether | 77 | 77 | 68 | 41 | 72 | 44 |
| Healer | Vowguard | 72 | 227 | 117 | 33 | 102 | 48 |
| Healer | TransfusionDarts | 72 | 72 | 72 | 74 | 107 | 79 |
| Healer | AcupunctureNeedles | 63 | 70 | 70 | 63 | 122 | 105 |
| Healer | SanguineOrb | 62 | 264 | 197 | 61 | 271 | 157 |
| Healer | SpiritFan | 62 | 308 | 167 | 58 | 291 | 166 |
| Healer | ChainLight | 53 | 481 | 350 | 53 | 375 | 264 |
| Healer | Lightbringer | 49 | 188 | 85 | 53 | 201 | 91 |
| Healer | RadiantOrb | 48 | 166 | 93 | 48 | 181 | 107 |
| Healer | TreantRod | 46 | 178 | 79 | 64 | 254 | 89 |
| Healer | SpiritChalk | 46 | 131 | 97 | 51 | 161 | 117 |
| Healer | Ofuda | 44 | 220 | 118 | 52 | 259 | 139 |
| Healer | StasisGun | 38 | 98 | 42 | 38 | 98 | 42 |
| Healer | TwinTessen | 38 | 125 | 90 | 38 | 146 | 69 |
| Healer | Quarterstaff | 36 | 167 | 60 | 35 | 159 | 63 |
| Healer | Censer | 34 | 141 | 54 | 41 | 160 | 62 |
| Healer | MendersBow | 34 | 68 | 46 | 33 | 71 | 48 |
| Healer | DefibCannon | 34 | 78 | 44 | 33 | 75 | 51 |
| Healer | Nimbus | 33 | 382 | 131 | 41 | 373 | 201 |
| Healer | StaticShock | 23 | 115 | 36 | 30 | 145 | 67 |
| Healer | NanoSprayer | 16 | 82 | 57 | 20 | 102 | 67 |
| Healer | SpriteStaff | 14 | 21 | 22 | 15 | 28 | 27 |
| Healer | AirCannon | 18 | 90 | 71 | 11 | 57 | 49 |
| Healer | GlyphStylus | 7 | 13 | 13 | 4 | 6 | 6 |
| Healer | LifelineTether | 0 | 0 | 0 | 2 | 8 | 5 |
