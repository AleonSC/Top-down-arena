# In-game wiki

Status: built (Nov 24 2026): steps 1-4; Nov 29 2026: the index rework, entry pages and the co-op dock (steps 5-7): the registry and references, more kinds, the WIKI screen on the main menu and everywhere
else (Wiki key, pause and lobby rows), and the eyedropper.

## What it is

Type anything you see in game and find out what it is, with every reference to it. Built from the game's own tables, so new
content joins with no extra work.

## How it works (step 1)

- **Entries** (`Core/Wiki.cs`): one per class, role, weapon, ability, Ultimate, upgrade card, perk, enemy and boss (about 500),
  gathered from `Classes.All`, `Defs.Roles`, `Defs.Weapons`, `Upgrades.Abilities`, `Upgrades.All`, `Perks.All` and `Defs.Enemies`.
  The text is the game's own (`Desc`, `Blurb`, `Line`, a Capstone as "Mastery 5"). Cards that grant an ability fold into the ability;
  unoffered cards and a boss's decoys are left out.
- **References**, shown from both sides:
  - data links: a weapon's or ability's class and role; a card's class, role, weapons, ability and boss; a perk's boss; a faction
    enemy's boss (`Approaches.Of`);
  - mentions: an entry's text naming another entry as a whole word (4+ letters, the longest name wins).
- **Search**: every word must match; whole name, then name start, word start, anywhere in the name, then the text.
- **Screen** (`Game/BayWiki.cs`): the WIKI key on the main menu's case rolls the shutter up onto WIKI_ (search box, results, a page
  with text and reference links, ‹ BACK, Esc). Preview: `WIKI=<query> [WIKIPAGE=<name>] Tools/Preview/shot.sh x menu`.
- **Enforcement**: suite `wiki` fails when an entry has no text (so a new enemy needs a `Blurb`), when a weapon, class, ability, perk
  or boss has no reference, or when an entry appears twice.

## Adding content

- Weapons, abilities, cards, perks, enemies, bosses: nothing extra; give it its description (the suite says if it's missing).
- To link things the text doesn't name, use the data fields (`UpgradeDef.Weapons`, `Boss`, `RequiresAbility`, a faction's members).
- A new kind of thing (statuses, props, game modes...): add a `WikiKind` at the end and a loop in `Wiki.Build`.

## Steps

2. **Built: more kinds** (about 650 entries): minions (text from their numbers in `Kits.Minions`, linked to the weapon that keeps
   them), gadgets (`Game.GadgetDesc`, linked to the gadget chest), relics (a faction relic links to its boss), Black Market
   buildables, run modifiers, paths, game modes, difficulty presets, challenge rooms, arena layouts, and mechanics
   (`Core/WikiTopics.cs`, the Glossary's words; mentioned in any case, so "a wound" in any text links to Wound). The eyedropper
   also picks minions.
   Then: **status effects** (`WikiTopics.Statuses`: Slowed, Burning, Bleeding, Chilled, Frozen, Wet, Stunned, Dazed, Caged, Marked,
   Poisoned, Venom, Suppressed; mentioned in any case, so they link to what causes them) and **props and chests**
   (`WikiTopics.Things`, by PropKind and ChestKind; `Wiki.Of(PropKind, ChestKind)`).
   Then: **player status effects** (`WikiTopics.PlayerStatuses`: Swallowed, Grabbed, Taunting, linked to their causes; Slowed,
   Bleeding and Stunned say what they do on you) and **boss phases** (`Core/WikiPhases.cs`: every boss's phases with their health
   range, linked to the boss, plus one shared Last stand). Then **boss attacks** (`Core/WikiAttacks.cs`: about 80, the Lich's from its turns in `Lich.cs`, each linked to its
   phase and boss; an attack that is an enemy already, like Ball Lightning or Hive Egg, stays an enemy). About 785 entries.
3. **Built: the Wiki key everywhere** (`Game/WikiPick.cs`): `KeyAction.Wiki` (I). A tap opens the wiki on the main menu's bay, or
   anywhere else as a modal screen (`screenWiki`: dimmed room, a CRT panel with the same screen; Esc or a click outside closes it).
   Solo runs pause while it's open (`wikiPaused`, resumed on close); co-op doesn't pause and nothing is sent (no protocol change).
   The pause and lobby menus have a WIKI row.
4. **Built: the eyedropper**: hold the Wiki key. Text uses the dev text editor's picking (`Ui.PickText`: every label goes through
   `Ui.Shown`, the smallest one under the pointer is outlined in gold); `Wiki.FindIn` turns it into an entry (the whole text as a name,
   else the longest entry name in it). In a run, the enemy (`Wiki.Of(EnemyType)`, a decoy shows its boss) or player (their class)
   under the pointer counts too. A tag by the pointer names what a click opens; the click is used up, so it never presses a button
   or fires. In a run it also picks minions, shots (a player's opens their weapon; an enemy's its shooter, on the host) and props
   and chests (the pointer inside the box), and the tag lists the status effects on the enemy under it (its replicated flags:
   `WikiStatusesOn`), or on the player under it (stunned, swallowed, taunting, downed, wounded); a right click opens the first.
   A phase or attack name on a boss bar opens that boss's phase or attack (`Wiki.PhaseIn`: "LAST STAND" under the Warden is the boss phase, not the
   Knight's Ultimate).
   The wiki's **PICK** key (top right of its screen) starts the same eyedropper without holding anything (`StartWikiPick`): the wiki
   steps aside (the bay's shutter rolls down, or the screen closes, a solo run it paused staying paused with no pause menu over it),
   the next click on anything opens its page, and Esc cancels (`WikiPickEsc`), resuming the run.
5. **Built: the index rework** (design A of the Nov 29 mockups): categories (`WikiShelves` in `Game/BayWiki.cs`: All, Builds, Foes, Rules,
   Runs & items, Recent) with match counts; the wiki screen over a run is wide (up to 1100 x 632) with them as a rail, the list and a
   preview of the selected row (name, text cut to fit, first six links, OPEN PAGE); the bay keeps one column with a ‹ › category strip.
   ↑↓ select, Tab / Shift+Tab change category, Enter opens the selection. Preview: `WIKISCREEN=<query> WIKISHELF=<n> WIKISEL=<row>`.
6. **Built: entry pages** (design B, `Game/WikiDossier.cs`): on the wide screen a page has a trail, ‹ BACK and PIN, the art and text on the left (`DrawWikiArt`: an enemy's, boss's or minion's live model,
   a phase's or attack's boss; a weapon held by its class's figure; a class, role, ability, card or perk icon (Basalt Golem and Clot
   Crystal need their owner and walls, so they show the book); else the wiki's book in the kind's colour)
   and its sections as tabs on the right: a boss's PHASES (`WikiPhasesOf`; the bar from each phase's range in its line, `WikiPhaseRange`;
   the phases fold open onto their attack cards), a phase's ATTACKS, LINKED (links and names in its text) and MENTIONED BY, as cards
   grouped by category. Tab steps through them. The bay and the dock keep the one-column page (with PIN).
7. **Built: the co-op dock** (design C, `Game/WikiDock.cs`): in a co-op run the Wiki key opens a 340 px dock on the right (non-modal,
   the F1 dock's mouse rules); its search box takes the keyboard only once clicked. Home: THIS FIGHT (the biggest boss alive, the phase
   its health is in, that phase's attacks), PINNED, YOUR BUILD. EXPAND: the full screen. Pins: PIN on a page, saved in PlayerPrefs
   (`wikiPins`), a Pinned category. The eyedropper's tag adds one line of the entry's text. Solo runs keep the full, pausing screen.
   Preview: `WIKISCREEN= WIKIBOSS=Warden,0.5 Tools/Preview/shot.sh x hud 6 3 2`.
   Next ideas: not-met-yet entries (needs what each profile has met), entry art on the page, pins per profile.
