#!/usr/bin/env python3
"""Bakes the UI Editor's edits (F1 > LABS > UI EDITOR, saved to UiEdits.txt) into Core/UiEdits.Generated.cs, so every build
ships them, then deletes the file. The file always holds the whole set, so the generated lines are replaced, not merged.

Usage: python3 Tools/UiEdits/fold.py [--dry-run] [--check] [repo root]
  --check: fail when the generated file isn't one the script writes (CI).
"""
import os
import sys

dry = '--dry-run' in sys.argv
check = '--check' in sys.argv
args = [a for a in sys.argv[1:] if not a.startswith('--')]
root = args[0] if args else os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
edits = os.path.join(root, 'UiEdits.txt')
code = os.path.join(root, 'Assets', 'Scripts', 'Core', 'Dev', 'UiEdits.Generated.cs')

HEAD = '''namespace Arena
{
    /// The UI Editor's edits baked into the game by Tools/UiEdits/fold.py from UiEdits.txt (one file line each; UiEdits.cs reads them).
    public static class UiEditsGenerated
    {
        public static readonly string[] Lines =
        {
'''
TAIL = '''        };
    }
}
'''


def lit(s):
    out = []
    for c in s:  # (UiEdits.Escape: control and line-separator characters as \uXXXX, or the literal breaks the build)
        if c == '\\': out.append('\\\\')
        elif c == '"': out.append('\\"')
        elif c == '\t': out.append('\\t')
        elif ord(c) < 32 or 0x7f <= ord(c) <= 0x9f or c in '\u2028\u2029': out.append('\\u%04x' % ord(c))
        else: out.append(c)
    return '"' + ''.join(out) + '"'


def render(lines):
    return HEAD + ''.join('            %s,\n' % lit(l) for l in lines) + TAIL


def parse(text):
    """The lines a generated file holds (the reverse of render)."""
    out = []
    for raw in text.split('\n'):
        t = raw.strip()
        if not (t.startswith('"') and t.endswith('",')):
            continue
        body, i, s = t[1:-2], 0, ''
        while i < len(body):
            c = body[i]
            if c == '\\' and i + 1 < len(body):
                n = body[i + 1]
                s += '\t' if n == 't' else n
                i += 2
            else:
                s += c
                i += 1
        out.append(s)
    return out


cur = open(code, encoding='utf-8').read()
if check:
    if render(parse(cur)) != cur:
        sys.exit('UiEdits.Generated.cs is not as fold.py writes it: run python3 Tools/UiEdits/fold.py')
    print('UiEdits.Generated.cs ok (%d lines)' % len(parse(cur)))
    sys.exit(0)
if not os.path.exists(edits):
    print('No UiEdits.txt: nothing to fold.')
    sys.exit(0)
lines = [l.rstrip('\r') for l in open(edits, encoding='utf-8').read().split('\n')]
lines = [l for l in lines if l and not l.startswith('#')]
out = render(lines)
if dry:
    print(out)
    sys.exit(0)
open(code, 'w', encoding='utf-8', newline='\n').write(out)
os.remove(edits)
print('Folded %d lines into %s and removed UiEdits.txt.' % (len(lines), os.path.relpath(code, root)))
