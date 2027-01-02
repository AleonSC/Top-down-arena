# Weapon damage audit

**Status: measured; the changes to make are being picked** (Jan 2 2027).

The question: should weapons that hit one enemy at a time hit harder than those that hit several? Yes: they don't today.

## How it's measured

`Tools/SimTest/run.sh 1 1 weaponaudit [kit=<0-7>] [only=<WeaponId>]` (`Tools/SimTest/Tests/WeaponAudit.cs`; the whole table takes about 30 s with four classes at a time). Damage a second, no upgrades, against enemies held still that never die:

- **One**: a single Brute. **Pack**: five within about 45 px. **Crowd**: six about 120 px apart, aimed at in turn.
- **+Alt**: the same with the Alt pressed as often as it comes back.
- Ranged weapons keep the best of three distances, charged ones the best of four holds.

What it can't see: missing, walking in to hit, damage wasted on a kill, enemies thrown out of reach, and healing. The Shuriken's Alt (a route you draw) and the Flamethrower's (a ball you steer) read low. Shoulder mounts are measured without your own gun.

## What it found

- **DPS, one enemy at a time** (Rivet Gun, Twin Rifle and Twin Rifle Auto, Wolf Whistle, Ice Shards, Honeybee Staff, Twin Pistols, Bumble Remote, Blood Brawler, Dragon Fang Kunai, Railspike): median **75** to one enemy, and 75 to a pack.
- **DPS, three or more at a time** (16 weapons): median **99** to one enemy, and about **410** to a pack. So they win both ways.
- Three single-target ones already hold their own: Railspike 140, Dragon Fang Kunai 125, Blood Brawler 114.
- **Nine Tank weapons out-damage most DPS ones** to one enemy (Scattergun, Orbit Shards, Blood Lash, Fuma Shuriken, Flamethrower, Bear Totem, Slug Breacher, Flak Cannon, Bone Guard): the Scattergun's 149 is the most of any weapon. The Tank median is 61.
- **Needle Swarm** does 1146 to a pack: every bleed burst hurts everyone near, so five enemies burst on each other. **Rift Orb**'s collapse grows with everyone caught, and hits them all.
- **Wyvern Staff** does 12 to one enemy, by far the least of any Tank weapon.
- **A bug, fixed:** a piercing shot only remembered the last two enemies it hit, so a big Fireball or Waterball inside three or more hit them again and again (1245 and 1193 to a pack; now 465 and 413). `Bullet.Within`.

## The table

| Role | Weapon | One | Pack | Crowd | One +Alt | Pack +Alt | Crowd +Alt |
|---|---|---|---|---|---|---|---|
| DPS | Railspike | 140 | 140 | 140 | 183 | 190 | 179 |
| DPS | NeedleSwarm | 130 | 1146 | 265 | 132 | 1060 | 260 |
| DPS | DragonFangKunai | 125 | 125 | 125 | 99 | 163 | 154 |
| DPS | Shuriken | 118 | 281 | 272 | 22 | 52 | 52 |
| DPS | DancingBlades | 117 | 585 | 117 | 116 | 580 | 116 |
| DPS | Railgun | 115 | 345 | 149 | 115 | 345 | 155 |
| DPS | BloodBrawler | 114 | 114 | 110 | 114 | 210 | 116 |
| DPS | Earthball | 112 | 380 | 213 | 94 | 341 | 158 |
| DPS | VectorBlade | 107 | 227 | 107 | 119 | 239 | 119 |
| DPS | EmbolusSpears | 107 | 344 | 203 | 131 | 398 | 265 |
| DPS | Implosion | 106 | 270 | 58 | 113 | 324 | 71 |
| DPS | BumbleRemote | 105 | 105 | 105 | 117 | 135 | 119 |
| DPS | Nunchaku | 100 | 469 | 202 | 68 | 300 | 125 |
| DPS | ImpCaller | 99 | 387 | 78 | 90 | 328 | 71 |
| DPS | Greatsword | 99 | 494 | 245 | 97 | 491 | 262 |
| DPS | TwinBlades | 98 | 439 | 114 | 101 | 478 | 116 |
| DPS | RiftOrb | 95 | 665 | 146 | 95 | 665 | 145 |
| DPS | Rapier | 93 | 164 | 70 | 77 | 235 | 99 |
| DPS | Fireball | 93 | 465 | 260 | 80 | 385 | 214 |
| DPS | Grimoire | 93 | 226 | 186 | 93 | 228 | 196 |
| DPS | ArcKnuckles | 92 | 404 | 113 | 97 | 432 | 123 |
| DPS | WispLantern | 89 | 201 | 152 | 81 | 219 | 143 |
| DPS | DoubleBarrel | 88 | 158 | 94 | 87 | 206 | 119 |
| DPS | TwinPistols | 87 | 87 | 85 | 71 | 71 | 75 |
| DPS | Waterball | 81 | 413 | 151 | 66 | 314 | 105 |
| DPS | HoneybeeStaff | 75 | 75 | 75 | 112 | 366 | 78 |
| DPS | TwinRifle | 74 | 74 | 74 | 74 | 74 | 72 |
| DPS | Stonespear | 72 | 147 | 88 | 97 | 140 | 107 |
| DPS | IceShards | 71 | 70 | 71 | 70 | 68 | 70 |
| DPS | ArcLightning | 70 | 223 | 211 | 87 | 238 | 229 |
| DPS | Katana | 67 | 267 | 127 | 70 | 288 | 143 |
| DPS | WolfWhistle | 65 | 65 | 65 | 68 | 68 | 68 |
| DPS | TwinRifleAuto | 60 | 60 | 59 | 75 | 75 | 68 |
| DPS | OutOfAmmo | 59 | 236 | 55 | 60 | 254 | 57 |
| DPS | RivetGun | 54 | 54 | 54 | 58 | 63 | 61 |
| DPS | RocketPod | 50 | 96 | 50 | 48 | 127 | 61 |
| DPS | ShoulderMinigun | 44 | 44 | 44 | 45 | 45 | 45 |
| Tank | Scattergun | 149 | 158 | 95 | 150 | 199 | 123 |
| Tank | OrbitShards | 122 | 167 | 166 | 121 | 166 | 166 |
| Tank | BloodLash | 115 | 520 | 244 | 117 | 531 | 277 |
| Tank | FumaShuriken | 112 | 521 | 282 | 91 | 200 | 232 |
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
| Tank | WyvernStaff | 12 | 51 | 30 | 14 | 79 | 47 |
| Tank | FlakMount | 0 | 0 | 0 | 10 | 50 | 34 |
| Healer | Revolver | 100 | 100 | 100 | 100 | 100 | 100 |
| Healer | HeartFlail | 84 | 236 | 68 | 73 | 230 | 77 |
| Healer | HiveCenser | 82 | 82 | 82 | 74 | 74 | 74 |
| Healer | VeinTether | 77 | 77 | 68 | 41 | 72 | 44 |
| Healer | Vowguard | 72 | 227 | 117 | 33 | 102 | 48 |
| Healer | BurstSmg | 64 | 64 | 64 | 68 | 68 | 68 |
| Healer | SanguineOrb | 62 | 264 | 197 | 61 | 271 | 157 |
| Healer | SpiritFan | 62 | 308 | 167 | 58 | 291 | 166 |
| Healer | ChainLight | 53 | 481 | 350 | 53 | 375 | 264 |
| Healer | TransfusionDarts | 51 | 51 | 51 | 58 | 90 | 63 |
| Healer | Lightbringer | 49 | 188 | 85 | 53 | 201 | 91 |
| Healer | RadiantOrb | 48 | 166 | 93 | 48 | 181 | 107 |
| Healer | TreantRod | 46 | 178 | 79 | 64 | 254 | 89 |
| Healer | SpiritChalk | 46 | 131 | 97 | 51 | 161 | 117 |
| Healer | AcupunctureNeedles | 46 | 53 | 53 | 48 | 108 | 90 |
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
| Healer | AirCannon | 14 | 68 | 52 | 10 | 50 | 39 |
| Healer | GlyphStylus | 7 | 13 | 13 | 4 | 6 | 6 |
| Healer | LifelineTether | 0 | 0 | 0 | 2 | 8 | 5 |
