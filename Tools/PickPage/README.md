# Pick pages

Turns rendered clips (or stills) into the owner's comment-and-pick artifact page, so no session writes that page by hand.

```bash
python3 Tools/PickPage/build.py <spec.json>   # page and media in Tools/PickPage/out/<name>/, file list beside it
node Tools/PickPage/check.js                  # browser check of the builder and the page
```

## The spec

```json
{ "title": "Axe rework", "intro": "What to do on the page.", "note": "Nothing is in the game yet.", "clips": "../Preview/out",
  "sections": [ { "id": "fire", "title": "Fire: pick one", "short": "Fire", "pick": "one",
                  "cards": [ { "id": "cleave", "name": "Cleave", "what": "One line.", "chips": ["30", "120 px"], "file": "axe-cleave.mp4" } ] } ],
  "chains": [ { "id": "valor", "title": "Valor chain", "short": "Valor", "max": 10, "today": ["cut", "bash"],
                "moves": [ { "id": "cut", "name": "Cut", "file": "axe-cut.mp4" },
                           { "id": "bash", "name": "Bash", "file": "axe-bash.mp4" },
                           { "id": "rise", "name": "Rising Cut", "file": "axe-rise.mp4", "replaces": "bash" } ] } ] }
```

- `pick`: `one`, `any`, or `none` (cards to compare with, no controls). `about` adds a line under a section or chain title.
- `file`: under `clips` (from the spec's folder): `.mp4`, `.webm`, `.png` or `.jpg`. `trim: [from, to]` cuts a clip
  (seconds); `still` sets the poster's time (default: 45% in). `replaces` on a section's card is free text.
- A card's clip plays when it's pressed, one at a time. Keep clips at 30 frames a second.
- **Chains** are for weapons with combo chains: `today` is the chain as it is in the game, `moves` every move the chain
  can use. The page plays the chain move after move while the owner adds, replaces and reorders moves. A move with
  `replaces` (another move's id) takes that move's place everywhere, so give every step its own clip.
- A chain plays as one video (the clips joined in the browser), so nothing loads between moves. Keep a chain's clips
  alike: one camera and size, all `.mp4` (H.264) or all `.webm`.
- `order`: the ids of all sections and chains, in the order the page shows them (default: sections, then chains).
  A chain's `reset` names its reset button when `today` holds a proposed chain (default "Today's chain").
- Card ids are the db keys: keep them when republishing and the picks stay.

## Publish

1. `publish_files` with the list in `out/<name>.files.json` (more than 64 MiB: in two calls), then
   `declare_capabilities` with `{"db": {}, "comments": {"composer_only": true}}`.
2. Send the owner the link.
3. Read what they chose with `db_list`, collection `picks`: a card's doc is `<id>` (`pick`, `note`), a chain's is
   `chain-<id>` (`chain`: move ids in order, `note`).
