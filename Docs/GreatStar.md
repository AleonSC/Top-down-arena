# Shuriken: Great Star stance (design)

Status: **built** (Nov 2026, protocol 348). The owner chose concept **B, Trace the Path**, with hits on the way back too.
Mockup: [`Docs/Mockups/shuriken-great-star.html`](Mockups/shuriken-great-star.html) (https://claude.ai/artifact/7jSAgH8LF3qpkRchxSm2nj).
Concepts A (Swipe & Bend) and C (Wind-up & Flick) are in the same mockup and were not picked.
Since Jan 1, 2027 you **ride** the star ([`ShurikenRework.md`](ShurikenRework.md), the owner's pick); what follows is how it is now.

## How it plays
- **Left Alt** (weapon-action key) switches the DPS Ninja's Shuriken between the skipping stars and the **Great Star**.
- In the Great Star stance, **hold Fire** to draw a route of ink from your Ninja through the cursor, up to **900 px** of ink.
- **Let go**: you jump on the huge star and it carries you along the route at **470 px/s**, then straight **home** to where you stood. A click
  without drawing rides **600 px** straight at the cursor.
- Everyone it touches is cut for **60** on the way out, **30** on the way home (x the weapon's damage upgrades; +15% per extra projectile), at most
  every 0.3 s, and thrown up and aside. Heavy enemies and bosses are cut but not moved; a shield takes the cut and wears.
- Ordinary enemies can't hurt you by touch while you ride (a boss can); shots can.
- **Alt or Dodge** hops off. So do a wall or a crate in the way, a stun and going down. The star is back in your hand at once; throw again after 0.25 s.

## How it's built
- `Core/GreatStar.cs`: the switch (`HostStarSwitch`), the route on your own game (`LocalGreatStar`), the throw (`Msg.StarThrow` guest -> host with the
  points, none to hop off; host -> all with bullet id, owner and points), your own ride (`LocalStarRide`: your game places you, as Vein Rush does), the
  star kept under its rider on every game (`TickGreatStars`, which also sets `Player.StarRiding`), the cuts on the host (`StarRideHits`).
- `Game/GreatStarLook.cs`: the ink route and ink bar. `Game/Views/Models/StarMoves.cs`: the body, the star under it, sparks, furrow.
- Sounds: `Sfx.GreatStarThrow`, `Sfx.GreatStarCatch` (`Game/NinjaSoundBank.cs`), `Sfx.ShurikenGrind` (`Game/ThrowWeaponSoundBank.cs`).
- Test: `Tools/SimTest/Tests/Shuriken.cs` (suite `shuriken`). Preview: `Tools/Preview/ninja.sh 1 x=ride:Shuriken`.

## Not done
- Bots never use the Great Star (they stay on the skipping stars).
