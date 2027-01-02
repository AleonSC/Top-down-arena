# Reference

What was worth keeping when `Docs/Mockups/` was deleted (Jan 1, 2027). Every other page there was built, replaced or turned down.

| File | Why it's kept |
|---|---|
| `ReadmeFull.md`, `CodemapFull.md`, `HandoffFull.md` | `README.md`, `CODEMAP.md` and `HANDOFF.md` before they were cut short (Jan 2, 2027); not maintained, grep them, never read them whole |
| `heart-flail-physics.js` | The physics `Docs/HeartFlail.md` was built from |
| `arena-layouts-digital.html` | Never built: the arena floor plans drawn as a screen or a circuit |
| `balance-test-run.html` | Never built: an F1 tool that plays waves 1 to 5 and reports the balance numbers |
| `blood-rite-covenant.html` | Never built: a Tank Hemomancer ultimate that binds every enemy in crystal (Vein Tithe was picked) |
| `blood-rite-marionette.html` | Never built: a Tank Hemomancer ultimate that strings enemies up as puppets (Vein Tithe was picked) |

Code comments and older docs still name `Docs/Mockups/<page>`: that says which design a look came from. To see one again:

```bash
git fetch origin 93301e42d560da964ed22935f76acb10a5808d7c
git show 93301e42d560da964ed22935f76acb10a5808d7c:Docs/Mockups/<page> > page.html
```

The preview mockups of finished reworks (`Tools/Preview/Shot<X>Mock.cs`, `<x>mock.sh`) went the same day, as did the Tank Soldier's and the digital characters'
unpicked looks. Their last commit:

```bash
git fetch origin db10cef98c7fe507aa0f8c9daf5f31f411458f4e
git ls-tree --name-only db10cef98c7fe507aa0f8c9daf5f31f411458f4e Tools/Preview/ | grep -i mock
```
