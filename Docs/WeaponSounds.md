# Weapon sounds: unique audio for every weapon

Status: **all 6 steps built** (November 2026): every weapon listed below has its own cues, in four banks: `Game/MeleeWeaponSoundBank.cs`,
`ThrowWeaponSoundBank.cs`, `SpellWeaponSoundBank.cs`, `GunWeaponSoundBank.cs` (render with `Tools/SoundCheck/render.sh <prefix>`).
The Flamethrower, Water Gun and Gale Gun got their own stream sounds in main's stream rework (FlameStreamSoundBank.cs). Companions (golems, skeletons, imps, sprites, ...) each get an arrival sound as they (re)appear (`Game/CompanionSoundBank.cs`). Still shared on purpose: impact feedback (`Hit`, `Clang`, `Explode`), a few Alt fires, and the keepers named in step 6.
Each step: a `Game/<Weapon>SoundBank.cs` per weapon (new `Sfx` ids, `python3 Tools/Ids/ids.py --fix`), cues raised where
the weapon fires or lands, `Tools/SoundCheck/render.sh <prefix>` to listen, a CODEMAP line. New `Sfx` ids need no
protocol bump (`Session.IdsHash`).

## Audit (what each weapon plays now)

Already unique (own sound bank): Arc Knuckles, Arc Lightning, Blood Blast, Bo Staff, Censer, Fireball, Frost Lance, Greatsword,
Katana, Lance, Lightbringer, Nodachi, Nunchaku, Stonespear, Treant Rod, Twin Blades, Twin Tessen, Twin Rifle (Blowback), Double Barrel (snap, dragon's breath, Both Barrels), Riot Repeater,
Dragon Fang Kunai (Ninja DPS set).

## Steps

1. **Silent**: Nano Sprayer (`Sound = Sfx.None`, nothing else raised). (Spirit Chalk was too; now `ChalkSoundBank.cs`.)
2. **Generic melee**: Warhammer, Quarterstaff, Rapier, Kusarigama, Fuma Shuriken, Wind Clash,
   Iron Fist, Vector Blade, Heart Flail, Out of Ammo (default `Throw` or `SwingLight`/`SwingHeavy`).
3. **Generic throws and staffs**: Shuriken, Transfusion Darts, Embolus Spears (now their own, `EmbolusSoundBank.cs`), Blood Lash; the Summoner
   staffs Golem, Bone Guard, Bear Totem, Sprite, Wolf Whistle, Imp Caller, Honeybee (now its own, `ThrowWeaponSoundBank.cs`) (default `Throw`/`Summon`).
4. **Borrowed**: Halberd, Bulwark Barrier, Vowguard (Lance/Greatsword/Knuckle cues); Earthball (`StoneThrow`), Gale Gun
   (`GaleHum`), Waterball (`WwSplash`), Rocket Pod (`HeliShot`), Grenade Launcher (`TankMineLaunch`).
5. **Shared spells**: `SpellArcane` x9 (Gore Mortar (now its own, `GoreSoundBank.cs`), Vein Tether (now its own, `VeinSoundBank.cs`), Needle Swarm,
   Implosion, Blood Brawler, Orbit Shards, Glyph Stylus, Wisp Lantern, Ice Shards); `SpellZap` x6 (Defib Cannon, Storm
   Hammer, Chain Light, Nimbus, Static Shock); `SpellFire` (Wyvern Staff, Flamethrower), `SpellFrost` (Water Gun),
   Stasis Gun (the generic `Ability` cue).
6. **Shared guns**: `ShotPistol` (Revolver, Twin Pistols, Rivet Gun), `ShotShotgun` (Scattergun, Double Barrel, Slug
   Breacher), `ShotCannon` (Flak, Siege), `ShotSniper` (Railgun, Railspike), `ShotSmg` (Burst SMG, Bumble Remote; the Burst SMG's
   pop, grab and boot are its own: `SmgPop`, `SmgGrab`, `SmgBoot`).
   Training Pistol keeps `ShotPistol`; Twin Rifle and its Auto variant may share.
