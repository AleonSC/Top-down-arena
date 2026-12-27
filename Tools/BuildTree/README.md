# Build tree

The [Arena build tree](https://claude.ai/artifact/9rhvcNzYUWRVHk4gzgb6JQ): a page with a node tree of every role, class, weapon, variant, ability,
Ultimate and Calling, with the upgrade cards tied to each. It is a snapshot, so rebuild it after changing any of them:

```bash
Tools/BuildTree/tree.sh   # out/site (the page), the counts, and what has no upgrade card of its own; out/tree.png and out/phone.png
```

Then republish `out/site`'s three files (`index.html`, `data.json`, `pics.json`) to the same artifact (slug
`47b9c646-6cdf-4700-af9f-ac905536eb45`), so its link stays the same.

- `Dump.cs` reads the game's own tables (`Defs.Weapons`, `Upgrades.All`, ...), so a new weapon, ability or card turns up by itself.
- `build.py` drops retired cards and packs the rest; `page/index.html` is the page, which puts the tree together (`build()`).
- `check.js` fails if a record has no place in the tree (a new kind of card, say): give it one in `build()`.
